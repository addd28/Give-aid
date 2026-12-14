using System.Text.Json;
using GiveAid.Api.Data;
using GiveAid.Api.Infrastructure;
using GiveAid.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

// Explicit local-only fixture transport. This never uses Gmail or an external SMTP host.
internal static class CompletionDemoMail
{
    public static async Task Run(GiveAidDbContext db, string root, bool apply)
    {
        var directory = Path.Combine(root, "artifacts", "project-ready-20261130");
        using var state = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "demo-state.json")));
        var records = state.RootElement.GetProperty("records");
        int[] ids = [records.GetProperty("application-2").GetInt32(), records.GetProperty("application-3").GetInt32()];
        var applications = await db.VolunteerApplications.Where(x => ids.Contains(x.Id)).ToListAsync();
        if (applications.Count != ids.Length || applications.Any(x => !x.Email.EndsWith("@demo.example.invalid", StringComparison.OrdinalIgnoreCase) ||
            !x.Motivation.StartsWith("[Completion demo]", StringComparison.Ordinal)))
            throw new InvalidOperationException("Only the explicit fictional completion-demo applications may be used.");
        var now = DateTime.UtcNow;
        var pending = await db.InterviewNotifications.Where(x => x.Status == "Pending" || x.Status == "Sending" && x.LeaseUntilUtc <= now)
            .Select(x => x.ApplicationId).ToListAsync();
        if (pending.Except(ids).Any())
            throw new InvalidOperationException("Unrelated pending notifications exist. They were not dispatched.");
        if (!apply)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { Mode = "Preview", Pending = pending.Count, ApplicationIds = ids, SmtpHost = "127.0.0.1", Port = 10825 }));
            return;
        }
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["Email:Enabled"] = "true", ["Email:Host"] = "127.0.0.1", ["Email:Port"] = "10825",
            ["Email:UseSsl"] = "false", ["Email:FromAddress"] = "giveaid@example.invalid", ["Email:PublicBaseUrl"] = "http://localhost:5173"
        }).Build();
        var notifications = new InterviewNotifications(db, new InterviewMailer(configuration), TimeProvider.System);
        for (var i = 0; i < pending.Count; i++)
            if (!await notifications.DispatchOne(CancellationToken.None)) throw new InvalidOperationException("Expected a queued demo notification.");
        var result = await db.InterviewSchedules.AsNoTracking().Where(x => ids.Contains(x.ApplicationId))
            .Select(x => new { x.ApplicationId, x.EmailStatus, x.SentAtUtc, x.Revision }).ToListAsync();
        if (result.Count != ids.Length || result.Any(x => x.EmailStatus != "Sent"))
            throw new InvalidOperationException("A demo message was not accepted by the local SMTP catcher.");
        var evidence = JsonSerializer.Serialize(new { Transport = "SMTP loopback only", ExternalDelivery = false, Result = result }, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(directory, "local-email-verification.json"), evidence);
        Console.WriteLine(evidence);
    }
}
