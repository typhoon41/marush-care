using System.Net;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>
/// What placing a calendar entry left behind: the answer, the appointment it created or moved, and how many calendar
/// entries point at it. Times are round-trip text, so the stored offset is compared too.
/// </summary>
public sealed record PlacedAppointment(
    HttpStatusCode Status,
    Guid? AppointmentStatus,
    Guid? CustomerId,
    string? Language,
    bool? BookedOnline,
    string? Phone,
    string? Start,
    string? End,
    int Entries)
{
    public static PlacedAppointment From(HttpStatusCode status, AppointmentDto? appointment, int entries) =>
        new(status, appointment?.Status.Id, appointment?.CustomerId, appointment?.Language, appointment?.BookedOnline, appointment?.Phone,
            OptionalText(appointment?.ScheduledFor), OptionalText(appointment?.ExpectedEndTime), entries);

    public static PlacedAppointment Nothing(HttpStatusCode status) => new(status, null, null, null, null, null, null, null, 0);

    /// <summary>An entry stores the UTC instant of the salon's wall-clock time.</summary>
    public static PlacedAppointment OnCalendar(Guid appointmentStatus, Guid customerId, string phone, DateOnly day, TimeOnly start, TimeOnly end) =>
        new(HttpStatusCode.Created, appointmentStatus, customerId, "sr", false, phone, StoredTime.Of(day, start), StoredTime.Of(day, end), 1);

    private static string? OptionalText(DateTimeOffset? stored) => stored is { } value ? StoredTime.Text(value) : null;
}
