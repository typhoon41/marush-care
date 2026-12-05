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

    /// <summary>History visits added on the card span the whole Belgrade day, in Serbian.</summary>
    public static StoredVisit WholeDay(Guid status, string description, DateOnly day) =>
        new(status, description, BelgradeTime.Instant(day, TimeOnly.MinValue), BelgradeTime.Instant(day, TimeOnly.MaxValue), "sr");

    public static StoredVisit OnCalendar(Guid status, string description, DateOnly day, TimeOnly start, TimeOnly end) =>
        new(status, description, BelgradeTime.Instant(day, start), BelgradeTime.Instant(day, end), "sr");
}
