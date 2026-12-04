using System.Globalization;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Customers;

/// <summary>One stored appointment of a client, as the client card treats it: status, description, round-trip times and language.</summary>
public sealed record StoredVisit(Guid Status, string? Description, string Start, string? End, string? Language)
{
    public static StoredVisit From(AppointmentDto appointment)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        return new(appointment.Status.Id, appointment.Description, appointment.ScheduledFor.ToString("O", CultureInfo.InvariantCulture),
            appointment.ExpectedEndTime?.ToString("O", CultureInfo.InvariantCulture), appointment.Language);
    }

    /// <summary>History visits added on the card span the whole day at a zero offset, in Serbian.</summary>
    public static StoredVisit WholeDay(Guid status, string description, DateOnly day) =>
        new(status, description, Round(day, TimeOnly.MinValue), Round(day, TimeOnly.MaxValue), "sr");

    public static StoredVisit OnCalendar(Guid status, string description, DateOnly day, TimeOnly start, TimeOnly end) =>
        new(status, description, Round(day, start), Round(day, end), "sr");

    private static string Round(DateOnly day, TimeOnly time) => new DateTimeOffset(day, time, TimeSpan.Zero).ToString("O", CultureInfo.InvariantCulture);
}
