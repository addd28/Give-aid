using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using GiveAid.Api.Data;
using GiveAid.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.WebUtilities;

namespace GiveAid.Api.Services;

public sealed record GuestCheckoutResponse(string CheckoutToken, DateTime ExpiresAtUtc);
public sealed class GuestDonationAccess(GiveAidDbContext db, IConfiguration config, TimeProvider clock)
{
    public const string CheckoutHeader = "X-Guest-Checkout";
    public const string AccessHeader = "X-Donation-Access";
    private byte[] Key()
    {
        var key = config["Jwt:SigningKey"] ?? "";
        if (Encoding.UTF8.GetByteCount(key) < 32) throw new ApiProblemException(503, "Checkout is currently unavailable. Please try again later.");
        return Encoding.UTF8.GetBytes(key);
    }
    private string Sign(string text) => WebEncoders.Base64UrlEncode(HMACSHA256.HashData(Key(), Encoding.UTF8.GetBytes("GIVE-AID:GUEST:v1:" + text)));
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public GuestCheckoutResponse IssueCheckout()
    {
        var now = clock.GetUtcNow();
        var payload = now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) + "." + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return new(payload + "." + Sign("checkout:" + payload), now.AddHours(24).UtcDateTime);
    }
    public string RequireCheckout(string? token)
    {
        if (token is null || token.Length > 200) throw Denied();
        var parts = token.Split('.');
        if (parts.Length != 3 || parts[1].Length != 43 || !long.TryParse(parts[0], out var issued)) throw Denied();
        var age = clock.GetUtcNow().ToUnixTimeSeconds() - issued;
        if (age < 0 || age >= 86400 || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(parts[2]), Encoding.UTF8.GetBytes(Sign("checkout:" + parts[0] + "." + parts[1])))) throw Denied();
        return token;
    }
    // Deterministic recovery for a repeated create within the same signed checkout.
    // Only its SHA-256 is stored; this secret is different for every donation.
    public string DonationToken(string checkout, long id) => Sign("donation:" + checkout + ":" + id.ToString(CultureInfo.InvariantCulture));
    public async Task<Donation> RequireDonation(long id, string? token, CancellationToken ct)
    {
        if (token is null || token.Length != 43) throw Denied();
        var row = await db.Donations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == null, ct);
        if (row?.GuestAccessTokenHash is null || row.GuestAccessExpiresAtUtc <= DonationService.UtcNow(clock) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(row.GuestAccessTokenHash), Encoding.ASCII.GetBytes(Hash(token)))) throw Denied();
        return row;
    }
    private static ApiProblemException Denied() => new(404, "The donation was not found or your private access link has expired.");
}
