using GMForce.NDDD.Persistance;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;

public record CalendarEntryDto : EntityDto
{
    public Guid AppointmentId { get; set; }
    public AppointmentDto Appointment { get; set; } = new();
}
