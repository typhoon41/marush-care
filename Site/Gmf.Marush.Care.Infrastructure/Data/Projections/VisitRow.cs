using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Infrastructure.Data.Projections;

/// <summary>The stored columns of one visit on a client card.</summary>
internal sealed record VisitRow(DateTimeOffset ScheduledFor, string Description)
{
    public CustomerAppointment ToDomain() => new(SalonTimeZone.DayOf(ScheduledFor), Description);
}
