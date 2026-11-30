using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>
/// The two emails of an online request (AppointmentNotificationService.SendAppointmentNotificationTo). RULE-046 is marked
/// wrong in RULE_REVIEWS.json (Phase 5 changes the email order and atomicity); these tests pin today's behavior.
/// </summary>
public sealed class BookingNotificationTests
{
    private readonly MarushApiFactory _factory = new();
    private const string OwnerSubject = "Marush: Space of Care - zahtev za zakazivanje termina";
    private const string SerbianCustomerSubject = "Marush: Space of Care - zahtev za zakazivanje termina je podnet";

    private readonly StoredAppointments _stored;

    public BookingNotificationTests()
    {
        _stored = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule046_BothEmailsAreSent_TheOwnerFirst_ThenTheCustomer()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(2), new TimeOnly(17, 0)) with { Surname = $"Owner-first-{Guid.NewGuid():N}" };
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var appointmentId = (await _stored.SingleForEmail(booking.Email)).Id.ToString();
        var delivered = _factory.Emails.Delivered.ToList();
        var ownerIndex = delivered.FindIndex(message => message.Content.Contains(appointmentId, StringComparison.Ordinal));
        var customerIndex = delivered.FindIndex(message => message.To.Contains(booking.Email));
        Assert.That(ownerIndex >= 0 && customerIndex > ownerIndex, Is.True, $"owner email at {ownerIndex}, customer email at {customerIndex}");
        Assert.That(delivered[ownerIndex].To, Is.EqualTo([MarushApiFactory.OwnerAddress]));
        Assert.That(delivered[ownerIndex].Subject, Is.EqualTo(OwnerSubject));
        Assert.That(delivered[customerIndex].Subject, Is.EqualTo(SerbianCustomerSubject));
    }

    [Test]
    public async Task Rule046_CustomerEmailFails_NothingIsSaved_ButTheOwnerAlreadyHasTheEmail()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(17, 0)) with { Surname = $"Unreachable-{Guid.NewGuid():N}" };
        _factory.Emails.MakeUnreachable(booking.Email);
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
        Assert.That(_factory.Emails.DeliveredTo(MarushApiFactory.OwnerAddress).Any(message => message.Content.Contains(booking.Surname, StringComparison.Ordinal)), Is.True);
        Assert.That(_factory.Emails.Failed.Any(message => message.To.Contains(booking.Email)), Is.True);
    }
}
