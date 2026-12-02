using System.Globalization;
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
            appointment?.ScheduledFor.ToString("O", CultureInfo.InvariantCulture), appointment?.ExpectedEndTime?.ToString("O", CultureInfo.InvariantCulture), entries);

    public static PlacedAppointment Nothing(HttpStatusCode status) => new(status, null, null, null, null, null, null, null, 0);

    /// <summary>An entry stores the salon's wall-clock time with a zero offset (reviewed as wrong; Phase 5 unifies the time storage).</summary>
    public static PlacedAppointment OnCalendar(Guid appointmentStatus, Guid customerId, string phone, DateOnly day, TimeOnly start, TimeOnly end) =>
        new(HttpStatusCode.Created, appointmentStatus, customerId, "sr", false, phone, WallClock(day, start), WallClock(day, end), 1);

    private static string WallClock(DateOnly day, TimeOnly time) =>
        new DateTimeOffset(day, time, TimeSpan.Zero).ToString("O", CultureInfo.InvariantCulture);
}
