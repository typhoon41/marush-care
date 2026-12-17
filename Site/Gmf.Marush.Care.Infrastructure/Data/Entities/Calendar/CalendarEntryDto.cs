using GMForce.NDDD.Persistance;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;
public record CalendarEntryDto : EntityDto
{
    public Guid AppointmentId { get; set; }
    public AppointmentDto Appointment { get; set; } = new();

    public CalendarEntry ToDomain()
    {
        var period = CalendarPeriod.Of(Appointment.ScheduledFor, Appointment.End());
        return new(Id, AppointmentId, Appointment.CustomerId, period.Date, period.StartTime, period.EndTime,
            string.IsNullOrWhiteSpace(Appointment.Description) ? null : Appointment.Description,
        Appointment.Money,
        Appointment.TreatmentNames(),
        $"{Appointment.Customer.Name} {Appointment.Customer.Surname}".Trim(),
            Appointment.BookedOnline,
            !string.IsNullOrWhiteSpace(Appointment.Email));
    }
}
