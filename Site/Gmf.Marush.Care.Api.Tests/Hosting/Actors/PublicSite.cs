using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>A visitor of the public site posting the booking form to api/appointment.</summary>
public sealed class PublicSite(MarushApiFactory factory)
{
    private readonly StoredAppointments _stored = new(factory);

    public async Task<HttpStatusCode> Book(OnlineBooking booking, string language = "sr")
    {
        using var visitor = factory.CreateApiClient(language);
        using var response = await visitor.Post("api/appointment", booking);
        return response.StatusCode;
    }

    public async Task<BookingOutcome> Attempt(OnlineBooking booking, string language = "sr")
    {
        ArgumentNullException.ThrowIfNull(booking);
        var earlierDeveloperEmails = DeveloperEmails().Count;
        var status = await Book(booking, language);
        var stored = await _stored.ForEmail(booking.Email);
        return new BookingOutcome(status, stored.Count, [.. DeveloperEmails().Skip(earlierDeveloperEmails).Select(email => email.Subject)]);
    }

    public async Task<Guid> Request(OnlineBooking booking, string language = "sr")
    {
        ArgumentNullException.ThrowIfNull(booking);
        var status = await Book(booking, language);
        if (status != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"The booking was answered with {status}.");
        }

        return (await _stored.SingleForEmail(booking.Email)).Id;
    }

    private IReadOnlyList<Gmf.Mail.Common.Models.EmailMessage> DeveloperEmails() => factory.Emails.DeliveredTo(MarushApiFactory.DeveloperAddress);
}
