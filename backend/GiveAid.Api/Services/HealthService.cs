using GiveAid.Api.DTOs;

namespace GiveAid.Api.Services;

public sealed class HealthService(TimeProvider timeProvider)
{
    // Liveness does not contact SQL Server or disclose deployment configuration.
    public HealthResponse GetHealth() => new("ok", "GIVE-AID API", timeProvider.GetUtcNow());
}
