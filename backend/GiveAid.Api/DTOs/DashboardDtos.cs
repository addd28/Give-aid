using System.Text.Json.Serialization;

namespace GiveAid.Api.DTOs;

public sealed record DashboardCount(string Status, int Count);
public sealed record DashboardDay(string Date, int Count,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount);
public sealed record DashboardDonation(
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long Id,
    string DonationCode, string DonorName, string TargetName, string Status, DateTime CreatedAtUtc,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] decimal Amount,
    string Currency = "USD");
public sealed record DashboardQuery(int Id, string Subject, string UserName, string Status, DateTime CreatedAtUtc);
public sealed record DashboardActivity(int Id, string ProgrammeTitle, string ProgrammeSlug, string Status,
    DateTime StartsAtUtc, DateTime EndsAtUtc, string? Location);
public sealed record AdminDashboardResponse(DateTime GeneratedAtUtc, DonationStatisticsResponse Donations,
    int UserCount, int ActiveUserCount, int ActiveNgoCount, int ActivePartnerCount, int DraftPageCount,
    int PendingRegistrationCount, int OpenQueryCount, int ProcessingPaymentCount,
    IReadOnlyList<DashboardCount> Programmes, IReadOnlyList<DashboardDay> GivingTrend,
    IReadOnlyList<DashboardDonation> RecentDonations, IReadOnlyList<DashboardQuery> RecentQueries);
public sealed record MemberDashboardResponse(DateTime GeneratedAtUtc, DonationStatisticsResponse Donations,
    int RegistrationCount, int PendingRegistrationCount, int OpenQueryCount,
    IReadOnlyList<DashboardDonation> RecentDonations, IReadOnlyList<DashboardActivity> UpcomingActivities,
    IReadOnlyList<DashboardQuery> RecentQueries);
