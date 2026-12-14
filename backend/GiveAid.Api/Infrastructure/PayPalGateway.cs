using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GiveAid.Api.Entities;
using GiveAid.Api.Services;

namespace GiveAid.Api.Infrastructure;

public interface IPayPalGateway
{
    Task CheckConnection(PayPalAccount account, CancellationToken ct);
    Task<JsonDocument> Create(PayPalAccount account, Donation donation, PaymentTransaction payment, CancellationToken ct);
    Task<JsonDocument> CreateWallet(PayPalAccount account, Donation donation, PaymentTransaction payment, Uri returnBase, CancellationToken ct)
        => Create(account, donation, payment, ct);
    Task<JsonDocument> Capture(PayPalAccount account, string orderId, string requestId, CancellationToken ct);
    Task<JsonDocument> Get(PayPalAccount account, string orderId, CancellationToken ct);
    Task<bool> VerifyWebhook(PayPalAccount account, IReadOnlyDictionary<string, string> headers, JsonElement payload, CancellationToken ct)
        => Task.FromResult(false);
    Task<JsonDocument> GetRefund(PayPalAccount account, string refundId, CancellationToken ct)
        => throw new NotSupportedException();
}
public sealed class PayPalGateway(HttpClient http) : IPayPalGateway
{
    // Fixed sandbox origin: credentials can never be sent to an admin-supplied URL.
    private const string Origin = "https://api-m.sandbox.paypal.com";
    public async Task CheckConnection(PayPalAccount account, CancellationToken ct) => await Token(account, ct);
    private async Task<string> Token(PayPalAccount account, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, Origin + "/v1/oauth2/token");
        req.Headers.Authorization = new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(account.ClientId + ":" + account.ClientSecret)));
        req.Content = new FormUrlEncodedContent(new Dictionary<string,string> { ["grant_type"] = "client_credentials" });
        using var response = await http.SendAsync(req, ct);
        if (!response.IsSuccessStatusCode) throw new ApiProblemException(503, "PayPal Sandbox authentication is unavailable. Ask an administrator to check the recipient REST app.");
        using var data = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (data.RootElement.TryGetProperty("access_token", out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } token)
            return token;
        throw new ApiProblemException(503, "PayPal Sandbox did not return a valid access token.");
    }
    private async Task<JsonDocument> Send(PayPalAccount account, HttpMethod method, string path, object? body, string? requestId, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, Origin + path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Token(account, ct));
        req.Headers.TryAddWithoutValidation("Prefer", "return=representation");
        if (requestId != null) req.Headers.TryAddWithoutValidation("PayPal-Request-Id", requestId);
        if (body != null) req.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(req, ct);
        // Deliberately return only structured fields to the service; never log raw provider payloads.
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }
    public Task<JsonDocument> Create(PayPalAccount account, Donation d, PaymentTransaction p, CancellationToken ct) =>
        CreateOrder(account, d, p, new { shipping_preference = "NO_SHIPPING" }, ct);

    public Task<JsonDocument> CreateWallet(PayPalAccount account, Donation d, PaymentTransaction p, Uri returnBase, CancellationToken ct) =>
        CreateOrder(account, d, p, new {
            shipping_preference = "NO_SHIPPING", user_action = "PAY_NOW",
            return_url = new Uri(returnBase, "/api/mobile/paypal/return").AbsoluteUri,
            cancel_url = new Uri(returnBase, "/api/mobile/paypal/cancel").AbsoluteUri
        }, ct);

    private Task<JsonDocument> CreateOrder(PayPalAccount account, Donation d, PaymentTransaction p, object context, CancellationToken ct)
    {
        if (d.Currency != "USD" || p.Currency != "USD" || d.Amount != p.Amount || !GiveAid.Api.DTOs.CreateDonationRequest.ValidAmount(d.Amount))
            throw new ApiProblemException(400, "PayPal Sandbox requires an exact USD donation amount matching the saved payment.");
        return Send(account, HttpMethod.Post, "/v2/checkout/orders", new {
        intent = "CAPTURE", application_context = context, purchase_units = new[] { new {
            reference_id = d.DonationCode, custom_id = d.DonationCode, invoice_id = p.TransactionCode,
            payee = new { merchant_id = d.RecipientMerchantId },
            amount = new { currency_code = "USD", value = d.Amount.ToString("F2", CultureInfo.InvariantCulture) }
        } }
        }, "create-" + p.TransactionCode, ct);
    }
    public Task<JsonDocument> Capture(PayPalAccount a, string id, string key, CancellationToken ct) => Send(a, HttpMethod.Post, "/v2/checkout/orders/" + Uri.EscapeDataString(id) + "/capture", new {}, key, ct);
    public Task<JsonDocument> Get(PayPalAccount a, string id, CancellationToken ct) => Send(a, HttpMethod.Get, "/v2/checkout/orders/" + Uri.EscapeDataString(id), null, null, ct);
    public Task<JsonDocument> GetRefund(PayPalAccount a, string id, CancellationToken ct) => Send(a, HttpMethod.Get, "/v2/payments/refunds/" + Uri.EscapeDataString(id), null, null, ct);

    public async Task<bool> VerifyWebhook(PayPalAccount a, IReadOnlyDictionary<string, string> headers, JsonElement payload, CancellationToken ct)
    {
        using var result = await Send(a, HttpMethod.Post, "/v1/notifications/verify-webhook-signature", new
        {
            auth_algo = headers["PAYPAL-AUTH-ALGO"], cert_url = headers["PAYPAL-CERT-URL"],
            transmission_id = headers["PAYPAL-TRANSMISSION-ID"], transmission_sig = headers["PAYPAL-TRANSMISSION-SIG"],
            transmission_time = headers["PAYPAL-TRANSMISSION-TIME"], webhook_id = a.WebhookId, webhook_event = payload,
        }, null, ct);
        return result.RootElement.TryGetProperty("verification_status", out var status) && status.GetString() == "SUCCESS";
    }
}
