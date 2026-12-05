namespace Gmf.Marush.Care.Domain.Models;
public record CalendarPeriod(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime)
{
    /// <summary>The salon never works on Sundays.</summary>
    public bool FallsOnSunday => Date.DayOfWeek == DayOfWeek.Sunday;

    public string Format(IFormatProvider culture) =>
        $"{Date.ToString("d", culture)} {StartTime.ToString("t", culture)}–{EndTime.ToString("t", culture)}";
}
