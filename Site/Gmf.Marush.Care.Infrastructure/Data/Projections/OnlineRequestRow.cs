using System.Linq.Expressions;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Infrastructure.Data.Projections;

/// <summary>The stored columns the calendar draws an online request without an entry from.</summary>
internal sealed record OnlineRequestRow(Guid Id, DateTimeOffset ScheduledFor, DateTimeOffset? ExpectedEndTime, string Name, string Surname,
    string Phone, string? Email, string Status, string Description, decimal? Money, List<string> Treatments)
{
    public static Expression<Func<AppointmentDto, OnlineRequestRow>> Projection { get; } = appointment => new OnlineRequestRow(
        appointment.Id, appointment.ScheduledFor, appointment.ExpectedEndTime, appointment.Customer.Name, appointment.Customer.Surname,
        appointment.Phone, appointment.Email, appointment.Status.Name, appointment.Description, appointment.Money,
        appointment.Treatments.Select(treatment => treatment.Name).ToList());

    public CalendarAppointment ToDomain()
    {
        var period = AppointmentDto.PeriodOf(ScheduledFor, ExpectedEndTime);
        return new(Id, period.Date, period.StartTime, period.EndTime, $"{Name} {Surname}".Trim(), Phone, Email ?? string.Empty,
            Status, Description, Money, Treatments);
    }
}
