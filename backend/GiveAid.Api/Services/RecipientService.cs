using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class RecipientService(GiveAidDbContext db, IConfiguration configuration, TimeProvider clock, IPayPalGateway gateway, IWebHostEnvironment environment)
{
    internal const string DirectoryLock = "GiveAid:PayPalRecipients";
    internal bool AllowsCampaignSandboxTestPayments => environment.IsDevelopment();

    private (PayPalAccount? Account, string? Issue) ReadAccount(string key, string merchantId)
    {
        var account = configuration.GetSection("PayPal:Accounts:" + key).Get<PayPalAccount>();
        if (account is null || string.IsNullOrWhiteSpace(account.ClientId) || string.IsNullOrWhiteSpace(account.ClientSecret) || string.IsNullOrWhiteSpace(account.MerchantId))
            return (null, "Configure the Sandbox Client ID, Client Secret, and Merchant ID in backend settings.");
        if (!string.Equals(account.MerchantId, merchantId, StringComparison.Ordinal))
            return (null, "The recipient Merchant ID does not match its backend configuration.");
        return (account, null);
    }

    public PayPalAccount? Account(string key, string merchantId) => ReadAccount(key, merchantId).Account;

    internal async Task<(PaymentRecipient Recipient, PayPalAccount Account)?> CampaignSandboxTestRecipient(CancellationToken ct)
    {
        if (!AllowsCampaignSandboxTestPayments ||
            !int.TryParse(configuration["Payments:CampaignSandboxTestRecipientId"], out var id) || id <= 0) return null;
        var recipient = await db.PaymentRecipients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsApproved && x.IsGiveAid, ct);
        return recipient is not null && Account(recipient.ConfigurationKey, recipient.MerchantId) is {} account
            ? (recipient, account) : null;
    }
    public PayPalAccount? WebhookAccount(string key)
    {
        var account = configuration.GetSection("PayPal:Accounts:" + key).Get<PayPalAccount>();
        return account?.WebhookId is { Length: > 0 } ? Account(key, account.MerchantId) : null;
    }

    public async Task CheckConnection(int id, CancellationToken ct)
    {
        var row = await db.PaymentRecipients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new ApiProblemException(404, "Payment recipient not found.");
        var (account, issue) = ReadAccount(row.ConfigurationKey, row.MerchantId);
        if (account is null) throw new ApiProblemException(409, issue!);
        try { await gateway.CheckConnection(account, ct); }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is ApiProblemException or HttpRequestException or TaskCanceledException or JsonException)
        {
            throw new ApiProblemException(503, "PayPal Sandbox authentication failed. Check the Client ID, Client Secret, and network connection.");
        }
    }

    public async Task<PaymentRecipient> Resolve(bool support, int? campaign, CancellationToken ct)
    {
        if (!support && (campaign is null || !await db.Programmes.AsNoTracking().AnyAsync(x => x.Id == campaign, ct)))
            throw new ApiProblemException(404, "Campaign not found.");
        var recipient = await db.PaymentRecipients.AsNoTracking().SingleOrDefaultAsync(x => x.IsGiveAid && x.IsApproved, ct);
        if (recipient is null || Account(recipient.ConfigurationKey, recipient.MerchantId) is null)
            throw new ApiProblemException(503, "PayPal Sandbox is not configured for Give-AID. An administrator must approve the Give-AID recipient and configure its Business Sandbox REST app.");
        if (support && !await db.ContentPages.AnyAsync(x => x.Slug == "support-giveaid" && x.IsPublished && x.PublishedAtUtc <= clock.GetUtcNow().UtcDateTime, ct))
            throw new ApiProblemException(409, "The purpose of Donate to Give-AID is awaiting administrator confirmation.");
        return recipient;
    }
    public async Task<CheckoutInfo> Info(int? campaignId, CancellationToken ct)
    {
        var title = "Donate to Give-AID"; var name = "Give-AID"; string? purpose = null;
        string? organization = null, issue = null;
        var support = campaignId is null;
        if (support)
        {
            purpose = await db.ContentPages.Where(x => x.Slug == "support-giveaid" && x.IsPublished && x.PublishedAtUtc <= clock.GetUtcNow().UtcDateTime).Select(x => x.Body).SingleOrDefaultAsync(ct);
            name = await db.PaymentRecipients.Where(x => x.IsGiveAid).Select(x => x.Name).SingleOrDefaultAsync(ct) ?? name;
        }
        else
        {
            var p = await ProgrammeService.Visible(db.Programmes).Include(x => x.Ngo).AsNoTracking().SingleOrDefaultAsync(x => x.Id == campaignId, ct)
                ?? throw new ApiProblemException(404, "Campaign not found.");
            title = p.Title;
            organization = p.Ngo.Name;
            name = await db.PaymentRecipients.Where(x => x.IsGiveAid).Select(x => x.Name).SingleOrDefaultAsync(ct) ?? name;
            var now = clock.GetUtcNow().UtcDateTime;
            if (p.Currency != "USD" || !DonationService.FundraisingIsOpen(p, now))
                issue = "This campaign is not open for USD Sandbox donations.";
        }
        if (issue is null)
        {
            try
            {
                var r = await Resolve(support, campaignId, ct);
                var account = Account(r.ConfigurationKey, r.MerchantId);
                if (account is not null)
                    return new(title, r.Name, purpose, true, null, account.ClientId, r.MerchantId,
                        CardFieldsEnabled: account.CardFieldsEnabled, OrganizationName: organization, CollectOnBehalf: !support && r.IsGiveAid);
                issue = "PayPal Sandbox is not configured for this recipient.";
            }
            catch (ApiProblemException ex) { issue = ex.Message; }
        }
        if (!support && await CampaignSandboxTestRecipient(ct) is {} test)
            return new(title, test.Recipient.Name, null, true, null, test.Account.ClientId, test.Recipient.MerchantId,
                CardFieldsEnabled: test.Account.CardFieldsEnabled, OrganizationName: organization, IsCampaignSandboxTest: true);
        return new(title, name, purpose, false, issue, null, null, OrganizationName: organization);
    }
    public async Task<IReadOnlyList<RecipientResponse>> List(CancellationToken ct, int? programmeId = null)
    {
        var rows = await db.PaymentRecipients.AsNoTracking().Where(x => x.IsGiveAid).OrderBy(x => x.Id).ToListAsync(ct);
        return rows.Select(row =>
        {
            var (account, issue) = ReadAccount(row.ConfigurationKey, row.MerchantId);
            return new RecipientResponse(row.Id, row.Name, row.ConfigurationKey, row.MerchantId, row.NgoId, row.IsGiveAid,
                row.IsApproved, account != null, Convert.ToBase64String(row.RowVersion), account?.CardFieldsEnabled == true, issue);
        }).ToList();
    }
    public async Task Save(int? id, RecipientRequest input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, DirectoryLock, ct);
        if (!input.IsGiveAid || input.NgoId != null)
            throw new ApiProblemException(400, "All donations use the single Give-AID PayPal account. Separate organization accounts are not supported.");
        if (await db.PaymentRecipients.AnyAsync(x => x.Id != id && (x.ConfigurationKey == input.ConfigurationKey || x.IsGiveAid), ct))
            throw new ApiProblemException(409, "This configuration key or Give-AID recipient already exists.");
        var row = id is null ? new PaymentRecipient() : await db.PaymentRecipients.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Payment recipient not found.");
        var identityChanged = id is null || row.MerchantId != input.MerchantId || row.NgoId != input.NgoId || row.IsGiveAid != input.IsGiveAid;
        if (id != null)
        {
            ConcurrencyVersion.Apply(db, row, input.RowVersion);
            // Credentials behind a used key must remain bound to the same merchant.
            if ((identityChanged || row.ConfigurationKey != input.ConfigurationKey) &&
                (await db.Donations.AnyAsync(x => x.RecipientConfigurationKey == row.ConfigurationKey, ct) || await db.Programmes.AnyAsync(x => x.PaymentRecipientId == id, ct)))
                throw new ApiProblemException(409, "This recipient is already in use. Create a new configuration to preserve reconciliation of existing payments.");
        }
        row.Name = input.Name.Trim(); row.ConfigurationKey = input.ConfigurationKey; row.MerchantId = input.MerchantId;
        row.NgoId = null; row.IsGiveAid = true; row.IsApproved = input.IsApproved;
        if (id is null) db.Add(row); await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
    public async Task Assign(int id, RecipientAssignment input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var p = await db.Programmes.FromSqlInterpolated($"SELECT * FROM dbo.Programmes WITH (UPDLOCK,HOLDLOCK) WHERE Id={id}").SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Campaign not found.");
        await FinancialLock.Acquire(db, DirectoryLock, ct, shared: true);
        ConcurrencyVersion.Apply(db, p, input.RowVersion);
        if (p.Currency != "USD") throw new ApiProblemException(400, "PayPal Sandbox requires a USD campaign.");
        var recipient = await db.PaymentRecipients.AsNoTracking().SingleOrDefaultAsync(x => x.Id == input.RecipientId && x.IsApproved && x.IsGiveAid, ct);
        if (recipient is null)
            throw new ApiProblemException(400, "Select the approved Give-AID PayPal account.");
        if (Account(recipient.ConfigurationKey, recipient.MerchantId) is null)
            throw new ApiProblemException(409, "This recipient's PayPal Sandbox configuration is not ready.");
        p.PaymentRecipientId = input.RecipientId; p.CollectOnBehalf = true; p.UpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
}
public sealed class PayPalAccount
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string MerchantId { get; set; } = "";
    public bool CardFieldsEnabled { get; set; }
    public string? WebhookId { get; set; }
}
