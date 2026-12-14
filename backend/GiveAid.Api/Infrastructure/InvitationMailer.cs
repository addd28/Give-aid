using System.Net;
using System.Net.Mail;
using System.Text;

namespace GiveAid.Api.Infrastructure;

public sealed class LocalEmailOptions
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public bool AllowExternalDelivery { get; set; }
    public string FromAddress { get; set; } = "giveaid@example.invalid";
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string PublicBaseUrl { get; set; } = "http://localhost:5173";

    // Return only safe configuration guidance, never host names, credentials or provider errors.
    public string? InvitationConfigurationIssue()
    {
        if (!Enabled) return "Email delivery is disabled. Your invitation is saved in the queue and has not been emailed.";
        var local = Host is "127.0.0.1" or "localhost" or "::1";
        if (string.IsNullOrWhiteSpace(Host) || Uri.CheckHostName(Host) == UriHostNameType.Unknown || Port is < 1 or > 65535 ||
            !local && (!AllowExternalDelivery || !UseSsl))
            return "SMTP is not configured. An administrator must check the server, port, and STARTTLS settings before sending email.";
        if (!MailAddress.TryCreate(FromAddress, out var from) || from.Address != FromAddress || FromAddress.IndexOfAny(['\r', '\n']) >= 0)
            return "Give-AID does not have a valid sender email address configured.";
        if (!Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var website) || website.Scheme is not ("http" or "https") ||
            website.UserInfo.Length > 0 || website.AbsolutePath != "/" || website.Query.Length > 0 || website.Fragment.Length > 0 ||
            !local && website.Scheme != "https")
            return "A valid public website URL has not been configured.";
        return null;
    }
}
public sealed record InvitationMail(string RecipientEmail, string SenderName, string? ProgrammeTitle, string? ProgrammeSlug, string? Message);
public interface IInvitationMailer { Task Send(InvitationMail message, CancellationToken ct); }

public sealed class SmtpInvitationMailer(IConfiguration configuration) : IInvitationMailer
{
    public async Task Send(InvitationMail message, CancellationToken ct)
    {
        var options = configuration.GetSection("Email").Get<LocalEmailOptions>() ?? new();
        if (options.InvitationConfigurationIssue() is {} issue) throw new InvalidOperationException(issue);
        var baseUri = new Uri(options.PublicBaseUrl);
        var path = message.ProgrammeSlug is null ? "/" : "/programmes/" + Uri.EscapeDataString(message.ProgrammeSlug);
        var link = new Uri(baseUri, path).AbsoluteUri;
        var purpose = message.ProgrammeTitle ?? "Get involved with Give-AID";
        static string Encode(string? value) => WebUtility.HtmlEncode(value ?? "");
        using var mail = new MailMessage(new MailAddress(options.FromAddress, "GIVE-AID"), new MailAddress(message.RecipientEmail))
        {
            Subject = "You are invited to explore Give-AID", SubjectEncoding = Encoding.UTF8, BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
            Body = $"{message.SenderName} invites you to explore Give-AID.\n{purpose}\n{link}\n\n{message.Message}\n\nYou can read public campaign information without signing in."
        };
        mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString($"""
            <!doctype html><html lang="en-US"><body style="font-family:Arial,sans-serif;color:#171714;line-height:1.6">
            <h1>GIVE-AID</h1><p><strong>{Encode(message.SenderName)}</strong> invites you to get involved.</p>
            <h2>{Encode(purpose)}</h2><p style="white-space:pre-wrap">{Encode(message.Message)}</p>
            <p><a href="{Encode(link)}" style="display:inline-block;padding:12px 20px;background:#e2f31b;color:#171714">View Campaign / Website</a></p>
            <p>Or open this link: <a href="{Encode(link)}">{Encode(link)}</a></p>
            <p>You can read public campaign information without signing in.</p></body></html>
            """, Encoding.UTF8, "text/html"));
        using var smtp = new SmtpClient(options.Host, options.Port) { EnableSsl = options.UseSsl, UseDefaultCredentials = false };
        if (!string.IsNullOrEmpty(options.UserName)) smtp.Credentials = new NetworkCredential(options.UserName, options.Password);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct); timeout.CancelAfter(TimeSpan.FromSeconds(10));
        await smtp.SendMailAsync(mail, timeout.Token); // Sent is recorded only after SMTP accepts DATA.
    }
}
