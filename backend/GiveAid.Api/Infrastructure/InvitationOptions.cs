using System.ComponentModel.DataAnnotations;

namespace GiveAid.Api.Infrastructure;

public sealed class InvitationOptions
{
    [Range(1, 1000)] public int MaxPerHour { get; set; } = 5;
    [Range(1, 1440)] public int ResendCooldownMinutes { get; set; } = 10;
}
