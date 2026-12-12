using System.Globalization;
using GMForce.Bricks.Initialization.Exceptions;

namespace Gmf.Marush.Care.Domain.Exceptions;

public class CalendarDayClosedException(DateOnly date)
    : DomainConflictException($"The salon is closed on {date.ToString("d", CultureInfo.InvariantCulture)}.")
{
    public DateOnly Date { get; } = date;
}
