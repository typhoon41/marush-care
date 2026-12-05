namespace Gmf.Marush.Care.Domain.Models;

/// <summary>
/// The salon works on Belgrade time, whatever zone the server runs in. Every appointment time is stored as the UTC
/// instant of its Belgrade wall-clock time and read back through the same zone.
/// </summary>
public static class SalonTimeZone
{
    private static readonly TimeZoneInfo Belgrade = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public static DateTimeOffset Instant(DateOnly day, TimeOnly time) =>
        new(TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time, DateTimeKind.Unspecified), Belgrade));

    public static DateTime WallClock(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Belgrade).DateTime;

    public static DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(WallClock(instant));
}
