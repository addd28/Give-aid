using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using GiveAid.Api.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Services;

public sealed class GmailDelivery(GiveAidDbContext db, IConfiguration config, IDataProtectionProvider protection, IHttpClientFactory clients, TimeProvider clock)
{
    private const string Scope = "openid email https://www.googleapis.com/auth/gmail.send";
    private string? ClientId => config["Gmail:ClientId"];
    private string? Secret => config["Gmail:ClientSecret"];
    private string? Redirect => config["Gmail:RedirectUri"];
    private string? ExpectedMailbox => config["Gmail:SenderEmail"];
    private IDataProtector Protector => protection.CreateProtector("GiveAid.Gmail.RefreshToken.v1");
    public string Website => config["Website:PublicBaseUrl"]?.TrimEnd('/') ?? "http://localhost:5173";
    public bool Configured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(Secret) &&
        Uri.TryCreate(Redirect, UriKind.Absolute, out var callback) && (callback.Scheme == "https" || callback.Scheme == "http" && callback.IsLoopback) &&
        MailAddress.TryCreate(ExpectedMailbox, out _);

    public async Task<object> Status(CancellationToken ct)
    {
        var saved = await db.GmailConnections.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct);
        return new { configured = Configured, connected = Configured && saved != null && saved.ProtectedRefreshToken.Length > 0 &&
            string.Equals(saved.Mailbox, ExpectedMailbox, StringComparison.OrdinalIgnoreCase), mailbox = saved?.Mailbox, expectedMailbox = ExpectedMailbox };
    }

    public async Task<string> Start(CancellationToken ct)
    {
        EnsureConfigured();
        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await FinancialLock.Acquire(db, "GiveAid:GmailConnection", ct);
        var saved = await db.GmailConnections.FindAsync([1], ct);
        if (saved == null) { saved = new GmailConnection { Id = 1 }; db.GmailConnections.Add(saved); }
        saved.PendingStateHash = Hash(state);
        saved.PendingStateExpiresAtUtc = clock.GetUtcNow().UtcDateTime.AddMinutes(10);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", new Dictionary<string, string?>
        {
            ["client_id"] = ClientId, ["redirect_uri"] = Redirect, ["response_type"] = "code", ["scope"] = Scope,
            ["state"] = state, ["access_type"] = "offline", ["prompt"] = "consent", ["login_hint"] = ExpectedMailbox,
        });
    }

    public async Task Connect(string state, string code, CancellationToken ct)
    {
        EnsureConfigured();
        var hash = Hash(state);
        var now = clock.GetUtcNow().UtcDateTime;
        var used = await db.GmailConnections.Where(x => x.Id == 1 && x.PendingStateHash == hash && x.PendingStateExpiresAtUtc > now)
            .ExecuteUpdateAsync(q => q.SetProperty(x => x.PendingStateHash, (string?)null).SetProperty(x => x.PendingStateExpiresAtUtc, (DateTime?)null), ct);
        if (used != 1) throw new ApiProblemException(400, "Start Gmail connection again from Settings.");

        using var token = await Token(new() { ["code"] = code, ["redirect_uri"] = Redirect!, ["grant_type"] = "authorization_code" }, ct);
        if (Text(token.RootElement, "refresh_token") is not { Length: > 0 } refresh)
            throw new ApiProblemException(409, "Google did not grant offline access. Reconnect and approve sending access.");
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Text(token.RootElement, "access_token"));
        using var reply = await clients.CreateClient("Gmail").SendAsync(request, ct);
        reply.EnsureSuccessStatusCode();
        using var identity = JsonDocument.Parse(await reply.Content.ReadAsStringAsync(ct));
        if (!string.Equals(Text(identity.RootElement, "email"), ExpectedMailbox, StringComparison.OrdinalIgnoreCase) ||
            !identity.RootElement.TryGetProperty("email_verified", out var verified) || verified.ValueKind != JsonValueKind.True)
            throw new ApiProblemException(409, "Reconnect using the designated Give-AID Gmail mailbox.");
        await db.GmailConnections.Where(x => x.Id == 1).ExecuteUpdateAsync(q => q
            .SetProperty(x => x.Mailbox, ExpectedMailbox!).SetProperty(x => x.ProtectedRefreshToken, Protector.Protect(refresh))
            .SetProperty(x => x.ConnectedAtUtc, now), ct);
    }

    public async Task<string> Send(string recipient, string subject, string body, CancellationToken ct)
    {
        EnsureConfigured();
        var saved = await db.GmailConnections.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (saved is null || saved.ProtectedRefreshToken.Length == 0 || !string.Equals(saved.Mailbox, ExpectedMailbox, StringComparison.OrdinalIgnoreCase))
            throw new ApiProblemException(409, "Connect the designated mailbox in Gmail Settings before sending.");
        using var token = await Token(new() { ["refresh_token"] = Protector.Unprotect(saved.ProtectedRefreshToken), ["grant_type"] = "refresh_token" }, ct);
        var to = new MailAddress(recipient).Address;
        var encodedSubject = Convert.ToBase64String(Encoding.UTF8.GetBytes(subject.Replace('\r', ' ').Replace('\n', ' ')));
        var encodedBody = Convert.ToBase64String(Encoding.UTF8.GetBytes(body), Base64FormattingOptions.InsertLineBreaks);
        var message = $"From: Give-AID <{saved.Mailbox}>\r\nTo: {to}\r\nSubject: =?UTF-8?B?{encodedSubject}?=\r\nMIME-Version: 1.0\r\nContent-Type: text/plain; charset=UTF-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{encodedBody}";
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://gmail.googleapis.com/gmail/v1/users/me/messages/send");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Text(token.RootElement, "access_token"));
        req.Content = JsonContent.Create(new { raw = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(message)) });
        try
        {
            using var response = await clients.CreateClient("Gmail").SendAsync(req, ct);
            if ((int)response.StatusCode >= 500) throw new UncertainEmailException();
            response.EnsureSuccessStatusCode();
            using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return Text(result.RootElement, "id") ?? throw new UncertainEmailException();
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null or HttpStatusCode.RequestTimeout) { throw new UncertainEmailException(); }
        catch (OperationCanceledException) { throw new UncertainEmailException(); }
        catch (JsonException) { throw new UncertainEmailException(); }
    }

    private async Task<JsonDocument> Token(Dictionary<string, string> values, CancellationToken ct)
    {
        values["client_id"] = ClientId!;
        values["client_secret"] = Secret!;
        using var response = await clients.CreateClient("Gmail").PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(values), ct);
        if (!response.IsSuccessStatusCode) throw new ApiProblemException(503, "Google could not authorize the sending mailbox. Check Gmail Settings and reconnect if needed.");
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }

    private void EnsureConfigured() { if (!Configured) throw new ApiProblemException(503, "Gmail OAuth and the designated sender are not configured."); }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static string? Text(JsonElement body, string property) => body.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

public sealed class UncertainEmailException : Exception;

public sealed class ConfiguredInterviewMailer(GmailDelivery gmail, IConfiguration configuration, InterviewMailer smtp) : IInterviewMailer
{
    public async Task Send(InterviewMail input, CancellationToken ct) => await SendWithId(input, ct);
    public async Task<string?> SendWithId(InterviewMail input, CancellationToken ct)
    {
        if (!gmail.Configured && configuration.GetValue<bool>("Gmail:UseLocalSmtp"))
        {
            await smtp.Send(input, ct);
            return null;
        }
        var (subject, body) = InterviewMailer.Compose(input, gmail.Website);
        return await gmail.Send(input.Recipient, subject, body, ct);
    }
}
