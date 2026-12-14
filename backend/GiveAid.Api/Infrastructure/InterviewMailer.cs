using System.Net;
using System.Net.Mail;
using System.Text;
using GiveAid.Api.Entities;

namespace GiveAid.Api.Infrastructure;

public sealed record InterviewMail(string Recipient, string Position, DateTime StartsAtUtc, string Mode, string Location, string Contact, string Instructions,
    int ApplicationId, int Revision, string? Candidate = null, string? Campaign = null, int? DurationMinutes = null, string? NotificationKind = null);
public interface IInterviewMailer
{
    Task Send(InterviewMail input, CancellationToken ct);
    async Task<string?> SendWithId(InterviewMail input, CancellationToken ct) { await Send(input, ct); return null; }
}
public sealed class InterviewMailer(IConfiguration configuration) : IInterviewMailer
{
    public static (string Subject, string Body) Compose(InterviewMail i, string baseUrl)
    {
        var cancelled = i.NotificationKind == "Cancellation";
        var updated = i.NotificationKind == "Reschedule" || i.NotificationKind == null && i.Revision > 1;
        var subject = (cancelled ? "Interview canceled – " : updated ? "Updated interview invitation – " : "Interview invitation – ") + i.Position;
        var time = new DateTimeOffset(DateTime.SpecifyKind(i.StartsAtUtc, DateTimeKind.Utc)).ToOffset(TimeSpan.FromHours(7)).ToString("MMM d, yyyy 'at' h:mm tt", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        var body = (i.Candidate is null ? "" : $"Hello {i.Candidate},\n\n") +
            (cancelled ? $"Your interview for {i.Position} at Give-AID has been canceled. The details below identify the canceled appointment.\n\n" : $"You are invited to interview for {i.Position} at Give-AID.\n\n") +
            (updated ? "Your interview has been rescheduled. This invitation replaces the previous schedule.\n" : "") +
            (i.Campaign is null ? "" : $"Project: {i.Campaign}\n") + (i.DurationMinutes is null ? "" : $"Duration: {i.DurationMinutes} minutes\n") +
            $"Time: {time} (Vietnam time, UTC+07:00, Asia/Ho_Chi_Minh)\nFormat: {i.Mode}\nLocation / meeting link: {i.Location}\nContact: {i.Contact}\nPreparation: {i.Instructions}\n\n" +
            $"View your current schedule: {baseUrl.TrimEnd('/')}/user/applications/{i.ApplicationId}\nSign in with the account used to apply.";
        return (subject, body);
    }
    public async Task Send(InterviewMail input, CancellationToken ct)
    {
        var options = configuration.GetSection("Email").Get<LocalEmailOptions>() ?? new();
        if (options.InvitationConfigurationIssue() is {} issue) throw new InvalidOperationException(issue);
        var content = Compose(input, options.PublicBaseUrl);
        using var mail = new MailMessage(new MailAddress(options.FromAddress, "Give-AID"), new MailAddress(input.Recipient))
        { Subject = content.Subject.Replace('\r',' ').Replace('\n',' '), Body = content.Body, SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8, IsBodyHtml = false };
        using var smtp = new SmtpClient(options.Host, options.Port) { EnableSsl = options.UseSsl, UseDefaultCredentials = false };
        if (!string.IsNullOrEmpty(options.UserName)) smtp.Credentials = new NetworkCredential(options.UserName, options.Password);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(10));
        await smtp.SendMailAsync(mail, timeout.Token);
    }
}
