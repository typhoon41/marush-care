using System.Linq.Expressions;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Calendar;

namespace Gmf.Marush.Care.Infrastructure.Data.Projections;

/// <summary>The stored columns the calendar draws an entry from.</summary>
internal sealed record CalendarEntryRow(Guid Id, Guid AppointmentId, Guid CustomerId, DateTimeOffset ScheduledFor, DateTimeOffset? ExpectedEndTime,
    string Description, decimal? Money, List<string> Treatments, string Name, string Surname, bool BookedOnline, string? Email)
{
    public static Expression<Func<CalendarEntryDto, CalendarEntryRow>> Projection { get; } = entry => new CalendarEntryRow(
        entry.Id, entry.AppointmentId, entry.Appointment.CustomerId, entry.Appointment.ScheduledFor, entry.Appointment.ExpectedEndTime,
        entry.Appointment.Description, entry.Appointment.Money, entry.Appointment.Treatments.Select(treatment => treatment.Name).ToList(),
        entry.Appointment.Customer.Name, entry.Appointment.Customer.Surname, entry.Appointment.BookedOnline, entry.Appointment.Email);

    public CalendarEntry ToDomain()
    {
        var period = AppointmentDto.PeriodOf(ScheduledFor, ExpectedEndTime);
        return new(Id, AppointmentId, CustomerId, period.Date, period.StartTime, period.EndTime,
            string.IsNullOrWhiteSpace(Description) ? null : Description, Money, Treatments, $"{Name} {Surname}".Trim(),
            BookedOnline, !string.IsNullOrWhiteSpace(Email));
    }
}
