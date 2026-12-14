using System.Net;
using System.Net.Mail;
using System.Text;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class GuestDonationReceipt(GiveAidDbContext db, IConfiguration config, TimeProvider clock)
{
    public async Task Send(long id, string accessToken, CancellationToken ct)
    {
        var options = config.GetSection("Email").Get<LocalEmailOptions>() ?? new();
        // Opt in to local capture only; never send to a configured external host.
        if (!options.Enabled || options.Host is not ("127.0.0.1" or "localhost" or "::1")) return;
        var now = DonationService.UtcNow(clock);
        Donation? row;
        db.ChangeTracker.Clear();
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            row = await db.Donations.FromSqlInterpolated($"SELECT * FROM dbo.Donations WITH (UPDLOCK, HOLDLOCK) WHERE Id={id}").SingleAsync(ct);
            if (row.IsCampaignSandboxTest || row.UserId != null || row.Status != DonationStatus.Paid || row.ReceiptEmailStatus == "Sent" ||
                row.ReceiptEmailLeaseUntilUtc > now || row.GuestAccessTokenHash != GuestDonationAccess.Hash(accessToken)) return;
            row.ReceiptEmailStatus = "Sending"; row.ReceiptEmailLeaseUntilUtc = now.AddMinutes(2);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
        var sent = false;
        try
        {
            if (!Uri.TryCreate(options.PublicBaseUrl, UriKind.Absolute, out var website) || website.Scheme is not ("http" or "https") || website.UserInfo.Length > 0)
                throw new InvalidOperationException("Invalid website URL.");
            var link = new Uri(website, $"/donations/{id}#access={accessToken}");
            using var mail = new MailMessage(new MailAddress(options.FromAddress, "GIVE-AID"), new MailAddress(row.DonorEmail))
            { Subject = row.Currency == "USD" ? "Give-AID PayPal Sandbox donation confirmation" : "Give-AID simulated donation confirmation", SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8,
              Body = Compose(row, link.AbsoluteUri) };
            using var smtp = new SmtpClient(options.Host, options.Port) { EnableSsl = options.UseSsl, UseDefaultCredentials = false };
            if (!string.IsNullOrEmpty(options.UserName)) smtp.Credentials = new NetworkCredential(options.UserName, options.Password);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(10));
            await smtp.SendMailAsync(mail, timeout.Token); sent = true;
        }
        catch (Exception) { /* Never log an exception that might contain the capability link. Paid is already committed. */ }
        // Record SMTP acceptance separately. A crash between SMTP and this update can
        // require a manual retry; do not claim exactly-once email delivery.
        db.ChangeTracker.Clear();
        await db.Donations.Where(x => x.Id == id).ExecuteUpdateAsync(updates => updates
            .SetProperty(x => x.ReceiptEmailStatus, sent ? "Sent" : "Failed")
            .SetProperty(x => x.ReceiptEmailSentAtUtc, sent ? DonationService.UtcNow(clock) : (DateTime?)null)
            .SetProperty(x => x.ReceiptEmailLeaseUntilUtc, (DateTime?)null), CancellationToken.None);
    }

    public static string Compose(Donation donation, string link) =>
        $"{donation.DonorName}, your payment for donation {donation.DonationCode} was confirmed by the server.\n" +
        "This is a test payment. No real money was charged.\n" +
        $"Donation Amount: {MoneyDisplay.Format(donation.Amount, donation.Currency)} ({donation.Currency}).\n" +
        $"Payment Recipient: {donation.RecipientName ?? "Historical recipient not recorded"}.\n" +
        $"Private donation link (keep this confidential; valid for 30 days from creation): {link}";
}
