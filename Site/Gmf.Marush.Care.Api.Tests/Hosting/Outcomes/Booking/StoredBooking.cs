using Gmf.Marush.Care.Domain.Enumerations;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>What an online request stored, in the shape tests compare as a whole.</summary>
public sealed record StoredBooking(
    Guid Status,
    bool BookedOnline,
    string? Language,
    decimal? Money,
    IReadOnlyCollection<string> Treatments,
    string Phone,
    DateTime StartUtc,
    TimeSpan StartOffset,
    DateTime? EndUtc)
{
    public static StoredBooking From(AppointmentDto appointment)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        return new(appointment.Status.Id, appointment.BookedOnline, appointment.Language, appointment.Money,
            [.. appointment.Treatments.Select(treatment => treatment.Name)], appointment.Phone, appointment.ScheduledFor.UtcDateTime, appointment.ScheduledFor.Offset, appointment.ExpectedEndTime?.UtcDateTime);
    }

    /// <summary>Requested, booked online, in Serbian; the requested Belgrade time is stored as a UTC instant and the end is start plus the duration.</summary>
    public static StoredBooking ExpectedFor(OnlineBooking booking)
    {
        ArgumentNullException.ThrowIfNull(booking);
        var start = SalonTimeZone.Instant(WireFormat.ParseDate(booking.Date), WireFormat.ParseTime(booking.Time));
        return new(AppointmentStatus.Requested.Value, true, "sr", booking.Sum, booking.SerbianTreatments, booking.Phone,
            start.UtcDateTime, TimeSpan.Zero, start.AddMinutes(booking.Duration).UtcDateTime);
    }
}
