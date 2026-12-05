using System.Net;
using Gmf.Mail.Common.Models;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>The two emails of an online request, sent by AppointmentRequestedHandler once the booking is committed.</summary>
public sealed class BookingNotificationFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;
    private readonly BackgroundEvents _events;

    public BookingNotificationFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
        _events = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task EmailOwnerBeforeCustomer()
    {
        var booking = UniquelyNamedBooking(2);

        var emails = await Send(booking);

        var expected = new BookingEmails(HttpStatusCode.OK, 1, [OwnerEmail(), CustomerEmail(booking)], []);
        emails.ShouldEqual(expected);
    }

    [Test]
    public async Task KeepBookingWhenCustomerEmailFails()
    {
        var booking = UniquelyNamedBooking(3);
        _factory.Emails.MakeUnreachable(booking.Email);

        var emails = await Send(booking);

        var expected = new BookingEmails(HttpStatusCode.OK, 1, [OwnerEmail()], [CustomerEmail(booking)]);
        emails.ShouldEqual(expected);
    }

    /// <summary>A unique surname marks the owner email of this booking; the customer email is the one sent to its address.</summary>
    private static OnlineBooking UniquelyNamedBooking(int weekday) =>
        OnlineBooking.OnWeekday(weekday, new TimeOnly(17, 0)) with { Surname = $"Notified-{Guid.NewGuid():N}" };

    private static SentEmail OwnerEmail() => SentEmail.Addressed(MarushApiFactory.OwnerAddress, EmailSubject.OwnerRequest);

    private static SentEmail CustomerEmail(OnlineBooking booking) => SentEmail.Addressed(booking.Email, EmailSubject.SerbianCustomerRequest);

    private async Task<BookingEmails> Send(OnlineBooking booking)
    {
        var status = await _site.Book(booking);
        await _events.Drain();
        return new BookingEmails(status, (await _stored.ForEmail(booking.Email)).Count,
            Concerning(booking, _factory.Emails.Delivered), Concerning(booking, _factory.Emails.Failed));
    }

    private static List<SentEmail> Concerning(OnlineBooking booking, IEnumerable<EmailMessage> emails) =>
    [
        .. emails
            .Where(email => email.To.Contains(booking.Email) || email.Content.Contains(booking.Surname, StringComparison.Ordinal))
            .Select(SentEmail.From)
    ];
}
