using System.Globalization;
using GiveAid.Api.Data;
using GiveAid.Api.DTOs;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class CampaignAccountabilityService(GiveAidDbContext db, TimeProvider clock, PrivateDocuments documents)
{
    public async Task<IReadOnlyList<SponsorResponse>> Sponsors(int campaign, bool admin, CancellationToken ct)
    {
        if (!await (admin ? db.Programmes : ProgrammeService.Visible(db.Programmes)).AnyAsync(x => x.Id == campaign, ct)) throw new ApiProblemException(404, "Campaign not found.");
        return await db.CampaignPartners.AsNoTracking().Where(x => x.ProgrammeId == campaign && (admin || x.IsConfirmed && x.Partner.IsActive))
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.PartnerId).Select(x => new SponsorResponse(x.PartnerId, x.Partner.Name,
                x.LogoUseApproved ? x.Partner.LogoUrl : null, x.Partner.WebsiteUrl, x.Role, x.Description, x.DisplayOrder, x.IsConfirmed, x.LogoUseApproved, admin ? x.Evidence : null, x.Partner.ContactEmail)).ToListAsync(ct);
    }
    public async Task SaveSponsor(int campaign, SponsorRequest input, CancellationToken ct)
    {
        if (!await db.Programmes.AnyAsync(x => x.Id == campaign, ct) || !await db.Partners.AnyAsync(x => x.Id == input.PartnerId, ct)) throw new ApiProblemException(404, "Campaign or partner not found.");
        if (input.IsConfirmed && string.IsNullOrWhiteSpace(input.Evidence)) throw new ApiProblemException(400, "Record the evidence confirming this sponsorship before publishing it.");
        var row = await db.CampaignPartners.FindAsync([campaign, input.PartnerId], ct);
        if (row == null) { row = new CampaignPartner { ProgrammeId = campaign, PartnerId = input.PartnerId }; db.Add(row); }
        row.Role = input.Role.Trim(); row.Description = input.Description?.Trim(); row.DisplayOrder = input.DisplayOrder;
        row.IsConfirmed = input.IsConfirmed; row.LogoUseApproved = input.LogoUseApproved; row.Evidence = input.Evidence.Trim(); await db.SaveChangesAsync(ct);
    }
    public async Task RemoveSponsor(int campaign, int partner, CancellationToken ct)
    { var row = await db.CampaignPartners.FindAsync([campaign, partner], ct); if (row != null) { db.Remove(row); await db.SaveChangesAsync(ct); } }
    private IQueryable<FundEntryResponse> Project(IQueryable<FundEntry> q, bool admin) => q.Select(x => new FundEntryResponse(x.Id, x.ProgrammeId, x.Kind, x.OccurredAtUtc,
        x.Title, x.Description, x.Amount, x.Currency, x.ReportedBy, x.IsReconciled, x.IsPublished, admin ? x.DocumentKey != null : x.DocumentPublicApproved && x.PublicDocumentKey != null,
        x.DocumentPublicApproved, admin ? x.UpdatedByUserId : null, x.UpdatedAtUtc, admin ? Convert.ToBase64String(x.RowVersion) : null,
        x.Outcome, admin ? x.ReviewStage ?? (x.IsPublished ? "Published" : x.IsReconciled ? "Reconciled" : "Draft") : null,
        admin ? x.CorrectionReason : null, admin ? x.ReconciledByUserId : null, admin ? x.ReconciledAtUtc : null,
        admin ? x.PublishedByUserId : null, x.PublishedAtUtc, admin && x.PublicDocumentKey != null));
    public async Task<FundEntryResponse> Entry(int id, CancellationToken ct) =>
        await Project(db.FundEntries.AsNoTracking().Where(x => x.Id == id), true).SingleOrDefaultAsync(ct)
        ?? throw new ApiProblemException(404, "Fund entry not found.");
    public async Task<PagedResponse<FundEntryResponse>> Entries(int? campaign, PageQuery query, bool? published, CancellationToken ct,
        string? stage = null, bool allProjects = false, int[]? permittedProjects = null)
    {
        var rows = db.FundEntries.AsNoTracking();
        rows = allProjects
            ? rows.Where(x => x.ProgrammeId.HasValue && (permittedProjects == null || permittedProjects.Contains(x.ProgrammeId.Value)))
            : rows.Where(x => x.ProgrammeId == campaign);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(x => x.Title.Contains(term) || x.Description.Contains(term) || x.ReportedBy.Contains(term));
        }
        if (published != null) rows = rows.Where(x => x.IsPublished == published);
        if (!string.IsNullOrWhiteSpace(stage)) rows = rows.Where(x => (x.ReviewStage ?? (x.IsPublished ? "Published" : x.IsReconciled ? "Reconciled" : "Draft")) == stage);
        return new(await Project(rows.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize), true).ToListAsync(ct), await rows.CountAsync(ct), query.Page, query.PageSize);
    }
    public async Task<FundEntryResponse> Save(int? id, FundEntryRequest input, int author, CancellationToken ct)
    {
        if (id == null && input.Currency != "USD") throw new ApiProblemException(400, "New fund entries use USD.");
        if (input.Kind == "Transfer" && (input.ProgrammeId is null || !await db.Programmes.AnyAsync(x => x.Id == input.ProgrammeId, ct)))
            throw new ApiProblemException(400, "Transfers apply to campaigns where Give-AID collects donations on behalf of the organization.");
        if (input.ProgrammeId is {} campaign && !await db.Programmes.AnyAsync(x => x.Id == campaign && x.Currency == input.Currency, ct) || input.ProgrammeId == null && input.Currency != "USD")
            throw new ApiProblemException(400, "Currency must match the campaign. The Give-AID Sandbox ledger uses USD.");
        var row = id == null ? new FundEntry() : await db.FundEntries.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Fund entry not found.");
        if (id != null) { ConcurrencyVersion.Apply(db, row, input.RowVersion); if (row.ProgrammeId != input.ProgrammeId || row.Currency != input.Currency) throw new ApiProblemException(409, "An existing entry cannot be moved to another ledger or currency."); }
        if (input.DocumentPublicApproved && row.PublicDocumentKey == null) throw new ApiProblemException(400, "Upload a redacted document before approving it for public access.");
        if (input.Kind != "CampaignUpdate" && (input.IsPublished || input.IsReconciled))
            throw new ApiProblemException(409, "Use the ledger review actions to reconcile and publish this entry.");
        if (row.IsPublished || row.IsReconciled)
        {
            if (string.IsNullOrWhiteSpace(input.CorrectionReason)) throw new ApiProblemException(400, "Enter a reason before changing a reconciled or published entry.");
            RecordRevision(row, author, input.CorrectionReason);
        }
        row.ProgrammeId = input.ProgrammeId; row.Kind = input.Kind; row.OccurredAtUtc = input.OccurredAtUtc; row.Title = input.Title.Trim(); row.Description = input.Description.Trim();
        row.Amount = input.Amount; row.Currency = input.Currency; row.ReportedBy = input.ReportedBy.Trim(); row.IsReconciled = input.IsPublished && input.Kind == "CampaignUpdate";
        row.Outcome = input.Outcome?.Trim(); row.CorrectionReason = input.CorrectionReason?.Trim();
        row.IsPublished = row.IsReconciled; row.DocumentPublicApproved = input.DocumentPublicApproved; row.UpdatedByUserId = author;
        row.UpdatedAtUtc = DonationService.UtcNow(clock);
        row.ReviewStage = row.IsPublished ? "Published" : "Draft";
        row.ReconciledAtUtc = row.PublishedAtUtc = row.IsPublished ? row.UpdatedAtUtc : null;
        row.ReconciledByUserId = row.PublishedByUserId = row.IsPublished ? author : null;
        if (id == null) db.Add(row); await db.SaveChangesAsync(ct); return await Project(db.FundEntries.Where(x => x.Id == row.Id), true).SingleAsync(ct);
    }

    public async Task<FundEntryResponse> Transition(int id, FundTransitionRequest input, int author, CancellationToken ct)
    {
        var row = await db.FundEntries.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Fund entry not found.");
        ConcurrencyVersion.Apply(db, row, input.RowVersion);
        var stage = row.ReviewStage ?? (row.IsPublished ? "Published" : row.IsReconciled ? "Reconciled" : "Draft");
        var now = DonationService.UtcNow(clock);
        switch (input.Action, stage)
        {
            case ("ApproveEvidence", _):
                if (row.PublicDocumentKey == null) throw new ApiProblemException(400, "Upload the redacted public copy first.");
                row.DocumentPublicApproved = true;
                break;
            case ("Submit", "Draft" or "Returned"):
                if (row.Kind != "CampaignUpdate" && (row.DocumentKey == null || string.IsNullOrWhiteSpace(row.Outcome)))
                    throw new ApiProblemException(400, "Add an original supporting document and describe the outcome before submitting.");
                row.ReviewStage = "AwaitingReconciliation";
                break;
            case ("Reconcile", "AwaitingReconciliation"):
                row.ReviewStage = "Reconciled";
                row.IsReconciled = true;
                row.ReconciledByUserId = author;
                row.ReconciledAtUtc = now;
                break;
            case ("Publish", "Reconciled"):
                row.ReviewStage = "Published";
                row.IsPublished = true;
                row.PublishedByUserId = author;
                row.PublishedAtUtc = now;
                break;
            case ("Return", "AwaitingReconciliation" or "Reconciled" or "Published"):
                if (string.IsNullOrWhiteSpace(input.Reason)) throw new ApiProblemException(400, "Enter a reason for returning this entry.");
                RecordRevision(row, author, input.Reason);
                row.ReviewStage = "Returned";
                row.CorrectionReason = input.Reason.Trim();
                row.IsPublished = row.IsReconciled = false;
                row.PublishedAtUtc = row.ReconciledAtUtc = null;
                row.PublishedByUserId = row.ReconciledByUserId = null;
                break;
            default:
                throw new ApiProblemException(409, "This action is unavailable for the current review stage.");
        }
        row.UpdatedByUserId = author;
        row.UpdatedAtUtc = now;
        await db.SaveChangesAsync(ct);
        return await Project(db.FundEntries.Where(x => x.Id == id), true).SingleAsync(ct);
    }

    private void RecordRevision(FundEntry row, int author, string reason) => db.FundEntryRevisions.Add(new FundEntryRevision
    {
        FundEntryId = row.Id, UpdatedByUserId = author, CreatedAtUtc = DonationService.UtcNow(clock), Reason = reason.Trim(),
        PreviousJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            row.Title, row.Description, row.Outcome, row.Amount, row.OccurredAtUtc, row.ReportedBy,
            row.ReviewStage, row.IsReconciled, row.IsPublished, row.ReconciledAtUtc, row.ReconciledByUserId,
            row.PublishedAtUtc, row.PublishedByUserId,
        }),
    });
    public async Task Upload(int id, IFormFile file, bool publicCopy, string version, int author, CancellationToken ct)
    {
        var row = await db.FundEntries.FindAsync([id], ct) ?? throw new ApiProblemException(404, "Fund entry not found.");
        if (!publicCopy && row.IsReconciled) throw new ApiProblemException(409, "Return this entry for correction before replacing original evidence.");
        ConcurrencyVersion.Apply(db, row, version); var key = await documents.Save(file, false, ct);
        try {
            if (publicCopy) { row.PublicDocumentKey = key; row.DocumentPublicApproved = false; }
            else row.DocumentKey = key;
            row.UpdatedByUserId = author; row.UpdatedAtUtc = DonationService.UtcNow(clock); await db.SaveChangesAsync(ct);
        }
        catch
        {
            try { if (!await db.FundEntries.AsNoTracking().AnyAsync(x => x.DocumentKey == key || x.PublicDocumentKey == key, CancellationToken.None)) documents.Delete(key); }
            catch { /* Ambiguous write: retain the private file until a storage audit. */ }
            throw;
        }
    }
    public async Task<(byte[] Bytes, string Type)> Document(int id, bool admin, bool original, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var row = await db.FundEntries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && (admin || x.IsPublished && x.IsReconciled && x.DocumentPublicApproved &&
            (x.PublishedAtUtc == null || x.PublishedAtUtc <= now) &&
            (x.ProgrammeId == null || ProgrammeService.Visible(db.Programmes).Any(p => p.Id == x.ProgrammeId))), ct);
        var key = admin && original ? row?.DocumentKey : row?.PublicDocumentKey;
        if (key == null) throw new ApiProblemException(404, "Document not found."); return await documents.Read(key, ct);
    }
    public async Task<FundReport> Report(int? campaign, CancellationToken ct, bool internalLedger = false)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var programmes = internalLedger ? db.Programmes : ProgrammeService.Visible(db.Programmes);
        var currency = campaign == null ? "USD" : await programmes.Where(x => x.Id == campaign).Select(x => x.Currency).SingleOrDefaultAsync(ct) ?? throw new ApiProblemException(404, "Campaign not found.");
        var paid = db.Donations.Where(x => x.ProgrammeId == campaign && (campaign != null || x.IsGiveAidSupport) &&
            x.Currency == currency && x.Status == DonationStatus.Paid && !x.IsCampaignSandboxTest);
        var received = await paid.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var payments = db.PaymentTransactions.Where(x => paid.Any(d => d.Id == x.DonationId) && x.Status == PaymentStatus.Succeeded);
        var paymentsWithFees = payments.Where(x => x.ProviderFee != null);
        var fees = await paymentsWithFees.GroupBy(_ => 1).Select(group => group.Sum(x => x.ProviderFee)).SingleOrDefaultAsync(ct);
        var feesIncomplete = await paid.AnyAsync(donation => !paymentsWithFees.Any(payment => payment.DonationId == donation.Id), ct);
        var containsSandboxPayments = await payments.AnyAsync(x => x.Provider == "PayPalSandbox", ct);
        var adjustments = db.PaymentAdjustments.Where(x => payments.Any(p => p.Id == x.PaymentTransactionId) && x.Currency == currency);
        var refunds = await adjustments.SumAsync(x => x.Amount, ct);
        var timeline = await Project(db.FundEntries.Where(x => x.ProgrammeId == campaign && x.Currency == currency &&
            x.IsReconciled && (internalLedger || x.IsPublished && (x.PublishedAtUtc == null || x.PublishedAtUtc <= now))), internalLedger).ToListAsync(ct);
        var spent = timeline.Where(x => x.Kind == "Expense").Sum(x => x.Amount);
        var transfers = timeline.Where(x => x.Kind == "Transfer").Sum(x => x.Amount);
        var lastLedgerUpdate = timeline.Max(x => (DateTime?)x.UpdatedAtUtc);
        // Transfers remain in the financial breakdown, not the public activity feed.
        if (!internalLedger) timeline.RemoveAll(x => x.Kind is not ("Expense" or "CampaignUpdate"));
        var lastDonation = await paid.MaxAsync(x => x.PaidAtUtc, ct);
        var lastAdjustment = await adjustments.MaxAsync(x => (DateTime?)x.OccurredAtUtc, ct);
        FundAllocationPlan? budgetPlan = null;
        if (campaign is {} id)
        {
            var updates = await db.ProgrammeUpdates.Where(x => x.ProgrammeId == id && x.IsPublished && x.PublishedAtUtc <= now &&
                (internalLedger || x.UpdateType == ProgrammeUpdateType.Result))
                .Select(x => new { x.Id, x.Title, x.Content, x.PublishedAtUtc, x.UpdatedAtUtc }).ToListAsync(ct);
            var updateIds = updates.Select(x => x.Id).ToArray();
            var photos = await db.GalleryImages.AsNoTracking().Where(x => x.ProgrammeUpdateId != null && updateIds.Contains(x.ProgrammeUpdateId.Value))
                .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
                .Select(x => new { UpdateId = x.ProgrammeUpdateId!.Value, x.ImageUrl, x.Caption }).ToListAsync(ct);
            var programme = await db.Programmes.Where(x => x.Id == id).Select(x => new { Reporter = x.Ngo.Name, x.Slug, x.BudgetPlanJson }).SingleAsync(ct);
            budgetPlan = BudgetPlanCodec.TryDeserialize(programme.BudgetPlanJson);
            if (budgetPlan is null)
            {
                var postJsons = await db.EditorialPosts.AsNoTracking()
                    .Where(x => x.ProgrammeId == id && x.PublishedJson != null)
                    .OrderByDescending(x => x.PublishedAtUtc).ThenByDescending(x => x.Id)
                    .Select(x => x.PublishedJson!)
                    .Take(10)
                    .ToListAsync(ct);
                foreach (var json in postJsons)
                {
                    try
                    {
                        var postContent = System.Text.Json.JsonSerializer.Deserialize<PostContent>(json);
                        if (postContent?.BudgetPlan is { Items.Count: > 0 } postPlan)
                        {
                            budgetPlan = postPlan;
                            break;
                        }
                    }
                    catch { /* ignore malformed legacy post json */ }
                }
            }
            timeline.AddRange(updates.Select(x => new FundEntryResponse(-x.Id, id, "CampaignUpdate", x.PublishedAtUtc!.Value, x.Title, x.Content, 0, currency, programme.Reporter, true, true, false, false, null, x.UpdatedAtUtc ?? x.PublishedAtUtc.Value, null,
                Photos: photos.Where(photo => photo.UpdateId == x.Id).Select(photo => new FundActivityPhoto(photo.ImageUrl, photo.Caption)).ToList(),
                DetailsUrl: $"/programmes/{Uri.EscapeDataString(programme.Slug)}/updates/{x.Id}")));
        }
        var updated = new[] { lastDonation, lastAdjustment, lastLedgerUpdate, timeline.Max(x => (DateTime?)x.UpdatedAtUtc) }.Max();
        static string Money(decimal n) => n.ToString("F2", CultureInfo.InvariantCulture);
        var report = new FundReport(currency, Money(received), fees is {} knownFees ? Money(knownFees) : null, Money(spent),
            Money(received - (fees ?? 0m) - refunds - spent), DonationService.UtcNow(clock),
            "The reported balance subtracts refunds, recorded fees, and reported expenses from donations received. Transfers move funds between organizations within the campaign balance.",
            timeline.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.Id).ToList(), feesIncomplete, containsSandboxPayments,
            Money(refunds), Money(transfers), updated, budgetPlan);
        await tx.CommitAsync(ct); return report;
    }
}
