using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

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
        var booking = OnlineBooking.On(BookingWindow.Weekday(2), new TimeOnly(17, 0)) with { Surname = $"Owner-first-{Guid.NewGuid():N}" };

        var appointmentId = (await _site.Request(booking)).ToString();

        var delivered = _factory.Emails.Delivered.ToList();
        var owner = delivered.FindIndex(message => message.Content.Contains(appointmentId, StringComparison.Ordinal));
        var customer = delivered.FindIndex(message => message.To.Contains(booking.Email));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(owner >= 0 && customer > owner, Is.True, $"owner email at {owner}, customer email at {customer}");
            Assert.That(delivered[owner].To, Is.EqualTo([MarushApiFactory.OwnerAddress]));
            Assert.That(delivered[owner].Subject, Is.EqualTo(OwnerSubject));
            Assert.That(delivered[customer].Subject, Is.EqualTo(SerbianCustomerSubject));
        }
    }

    [Test]
    public async Task ShouldSaveNothingWhenTheCustomerEmailFailsAfterTheOwnerEmail()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(17, 0)) with { Surname = $"Unreachable-{Guid.NewGuid():N}" };
        _factory.Emails.MakeUnreachable(booking.Email);

        var status = await _site.Book(booking);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.InternalServerError));
            Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
            Assert.That(_factory.Emails.DeliveredTo(MarushApiFactory.OwnerAddress).Any(message => message.Content.Contains(booking.Surname, StringComparison.Ordinal)), Is.True);
            Assert.That(_factory.Emails.Failed.Any(message => message.To.Contains(booking.Email)), Is.True);
        }
    }
}
