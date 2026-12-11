using GMForce.NDDD.Abstractions;

namespace Gmf.Marush.Care.Domain.Models;

/// <summary>
/// The salon works on Belgrade time, whatever zone the server runs in. Every appointment time is stored as the UTC
/// instant of its Belgrade wall-clock time and read back through the same zone.
/// </summary>
public static class SalonTimeZone
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public static DateTimeOffset Instant(DateOnly day, TimeOnly time) => Period.Within(day, time, time, Zone).StartDate;

    public static Period WholeDays(DateOnly first, DateOnly last) => Period.Days(first, last, Zone);

    public static DateTime WallClock(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone).DateTime;

    public static DateOnly DayOf(DateTimeOffset instant) => DateOnly.FromDateTime(WallClock(instant));

    public static DateOnly Today(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return DayOf(clock.GetUtcNow());
    }
}
