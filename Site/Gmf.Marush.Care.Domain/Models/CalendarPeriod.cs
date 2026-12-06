using GMForce.NDDD.Abstractions;

namespace Gmf.Marush.Care.Domain.Models;

/// <summary>A wall-clock stretch of one salon day, and the UTC instants it is stored as.</summary>
public record CalendarPeriod(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime)
    : Period(Within(Date, StartTime, EndTime, SalonTimeZone.Zone))
{
    /// <summary>The salon never works on Sundays.</summary>
    public bool FallsOnSunday => Date.DayOfWeek == DayOfWeek.Sunday;

    public static CalendarPeriod Of(DateTimeOffset start, DateTimeOffset end)
    {
        var stored = new Period(start, end);
        var wallClockStart = stored.StartIn(SalonTimeZone.Zone);
        return new(DateOnly.FromDateTime(wallClockStart), TimeOnly.FromDateTime(wallClockStart),
            TimeOnly.FromDateTime(stored.EndIn(SalonTimeZone.Zone)));
    }

    public string Format(IFormatProvider culture) =>
        $"{Date.ToString("d", culture)} {StartTime.ToString("t", culture)}–{EndTime.ToString("t", culture)}";
}
