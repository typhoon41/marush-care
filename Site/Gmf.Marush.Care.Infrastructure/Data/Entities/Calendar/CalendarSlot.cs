using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;

/// <summary>A stretch of calendar time as the UTC instants its Belgrade wall-clock times are stored as.</summary>
public record CalendarSlot(DateTimeOffset Start, DateTimeOffset End)
{
    public static CalendarSlot Of(CalendarPeriod period) =>
        new(SalonTimeZone.Instant(period.Date, period.StartTime), SalonTimeZone.Instant(period.Date, period.EndTime));

    public static CalendarSlot Spanning(DateOnly firstDay, DateOnly lastDay) =>
        new(SalonTimeZone.Instant(firstDay, TimeOnly.MinValue), SalonTimeZone.Instant(lastDay, TimeOnly.MaxValue));
}
