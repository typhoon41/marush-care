using GMForce.NDDD.Abstractions;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Configurations.Calendar;

namespace Gmf.Marush.Care.Infrastructure.Data.Repositories;

public record CalendarWeekRange(DateOnly FirstDay, DateOnly LastDay) : Period(SalonTimeZone.WholeDays(FirstDay, LastDay))
{
    public static CalendarWeekRange For(DateOnly weekStart) =>
        new(weekStart, weekStart.AddDays(CalendarEntryConfiguration.WorkingDaysInWeek - 1));
}
