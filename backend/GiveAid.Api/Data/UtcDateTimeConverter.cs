using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GiveAid.Api.Data;

public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public static UtcDateTimeConverter Instance { get; } = new();

    private UtcDateTimeConverter()
        : base(value => RequireUtc(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }

    private static DateTime RequireUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc
            ? value
            : throw new ArgumentException("Thời điểm lưu vào GIVE-AID phải có DateTimeKind.Utc.");
}
