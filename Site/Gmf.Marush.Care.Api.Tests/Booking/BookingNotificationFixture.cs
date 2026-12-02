using System.Net;
using Gmf.Mail.Common.Models;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>
/// The two emails of an online request (AppointmentNotificationService.SendAppointmentNotificationTo). The email order
/// and atomicity are reviewed as wrong in RULE_REVIEWS.json and change in Phase 5; these tests pin today's behavior.
/// </summary>
public sealed class BookingNotificationFixture
{
    private const string OwnerSubject = "Marush: Space of Care - zahtev za zakazivanje termina";
    private const string SerbianCustomerSubject = "Marush: Space of Care - zahtev za zakazivanje termina je podnet";

    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public BookingNotificationFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldEmailTheOwnerFirstAndThenTheCustomer()
    {
        var booking = Booking(2);

        var emails = await Send(booking);

        var expected = new BookingEmails(HttpStatusCode.OK, 1, [OwnerEmail(), CustomerEmail(booking)], []);
        Assert.That(emails, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldSaveNothingWhenTheCustomerEmailFailsAfterTheOwnerEmail()
    {
        var booking = Booking(3);
        _factory.Emails.MakeUnreachable(booking.Email);

        var emails = await Send(booking);

        var expected = new BookingEmails(HttpStatusCode.InternalServerError, 0, [OwnerEmail()], [CustomerEmail(booking)]);
        Assert.That(emails, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    // A unique surname marks the owner email of this booking; the customer email is the one sent to its address.
    private static OnlineBooking Booking(int weekday) =>
        OnlineBooking.On(BookingWindow.Weekday(weekday), new TimeOnly(17, 0)) with { Surname = $"Notified-{Guid.NewGuid():N}" };

    private static SentEmail OwnerEmail() => SentEmail.Addressed(MarushApiFactory.OwnerAddress, OwnerSubject);

    private static SentEmail CustomerEmail(OnlineBooking booking) => SentEmail.Addressed(booking.Email, SerbianCustomerSubject);

    private async Task<BookingEmails> Send(OnlineBooking booking)
    {
        var status = await _site.Book(booking);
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
