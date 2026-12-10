using System.Net;
using Gmf.Marush.Care.Infrastructure.Data.Entities.Appointments;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>A visitor of the public site posting the booking form to api/appointment.</summary>
public sealed class PublicSite(MarushApiFactory factory)
{
    private readonly StoredAppointments _stored = new(factory);
    private readonly BackgroundEvents _events = new(factory);

    public async Task<HttpResponseMessage> Send(OnlineBooking booking, string language = Language.Serbian)
    {
        using var visitor = factory.CreateApiClient(language);
        return await visitor.Post(ApiRoute.Appointment, booking);
    }

    public async Task<HttpStatusCode> Book(OnlineBooking booking, string language = Language.Serbian)
    {
        using var response = await Send(booking, language);
        return response.StatusCode;
    }

    public async Task<BookingOutcome> Attempt(OnlineBooking booking, string language = Language.Serbian)
    {
        ArgumentNullException.ThrowIfNull(booking);
        var mark = factory.Emails.Mark();
        var status = await Book(booking, language);
        await _events.Drain();
        var stored = await _stored.ForEmail(booking.Email);
        return new BookingOutcome(status, stored.Count,
            [.. factory.Emails.DeliveredToSince(mark, MarushApiFactory.DeveloperAddress).Select(email => email.Subject)]);
    }

    public async Task<Guid> Request(OnlineBooking booking, string language = Language.Serbian) => (await RequestStored(booking, language)).Id;

    /// <summary>
    /// Books as setup, waits until both request emails are out and reads the stored request back; anything but 200 means
    /// the arrangement itself is broken.
    /// </summary>
    public async Task<AppointmentDto> RequestStored(OnlineBooking booking, string language = Language.Serbian)
    {
        ArgumentNullException.ThrowIfNull(booking);
        var status = await Book(booking, language);
        if (status != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"The booking was answered with {status}.");
        }

        await _events.Drain();
        return await _stored.SingleForEmail(booking.Email);
    }
}
