using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>POST api/appointment: what an online request stores (AppointmentController.Post, AppointmentRepository.Create).</summary>
public sealed class OnlineBookingTests
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;

    public OnlineBookingTests()
    {
        _stored = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task Rule002_EndIsStartPlusDuration_StoredAsUtcOfServerLocalTime()
    {
        var date = BookingWindow.Weekday(3);
        var booking = OnlineBooking.On(date, new TimeOnly(14, 30)) with { Duration = 120 };
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var stored = await _stored.SingleForEmail(booking.Email);
        var localStart = new DateTimeOffset(date.ToDateTime(new TimeOnly(14, 30), DateTimeKind.Local));
        Assert.That(stored.ScheduledFor.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(stored.ScheduledFor.UtcDateTime, Is.EqualTo(localStart.UtcDateTime));
        Assert.That(stored.ExpectedEndTime?.UtcDateTime, Is.EqualTo(localStart.AddMinutes(120).UtcDateTime));
    }

    [TestCase(1, 600)]
    [TestCase(0, 0)]
    [TestCase(99_999_999, 30)]
    public async Task Rule003_SumAndDurationAreStoredUnchecked(int sum, int duration)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0)) with { Sum = sum, Duration = duration };
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var stored = await _stored.SingleForEmail(booking.Email);
        Assert.That(stored.Money, Is.EqualTo(sum));
        Assert.That(stored.ExpectedEndTime - stored.ScheduledFor, Is.EqualTo(TimeSpan.FromMinutes(duration)));
    }

    [TestCase(-1)]
    [TestCase(100_000_000)]
    public async Task Rule003_SumOutsideZeroToMaximumWholeMoney_Returns400(int sum)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0)) with { Sum = sum };
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
    }

    // Observed: Duration has no validator rule; a negative one makes Period throw, which surfaces as a 500 and emails the developer.
    [Test]
    public async Task Rule003_NegativeDuration_Returns500_SavesNothing_AndEmailsTheDeveloper()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(13, 0)) with { Duration = -30 };
        using var visitor = _factory.CreateApiClient();
        var developerEmailsBefore = _factory.Emails.DeliveredTo(MarushApiFactory.DeveloperAddress).Count;

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
        var developerEmails = _factory.Emails.DeliveredTo(MarushApiFactory.DeveloperAddress);
        Assert.That(developerEmails.Count, Is.EqualTo(developerEmailsBefore + 1));
        Assert.That(developerEmails[^1].Subject, Is.EqualTo("Unhandled exception occurred!"));
    }

    [Test]
    public async Task Rule044_Rule045_OnlineRequestIsStoredRequested_BookedOnline_WithVisitorLanguage()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(15, 0)) with
        {
            Treatments = ["Hydrafacial treatment"],
            SerbianTreatments = ["Hidrafacijalni tretman"],
            Sum = 4500,
            Duration = 90
        };
        using var visitor = _factory.CreateApiClient("en");

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var stored = await _stored.SingleForEmail(booking.Email);
        Assert.That(stored.Status.Id, Is.EqualTo(AppointmentStatus.Requested.Value));
        Assert.That(stored.BookedOnline, Is.True);
        Assert.That(stored.Language, Is.EqualTo("en"));
        Assert.That(stored.Money, Is.EqualTo(4500m));
        Assert.That(stored.TreatmentNames(), Is.EqualTo(["Hidrafacijalni tretman"]));
        Assert.That(stored.Phone, Is.EqualTo(booking.Phone));
    }

    [TestCase("de", "sr")]
    [TestCase("ru", "ru")]
    public async Task Rule045_UnsupportedLanguageFallsBackToSerbian(string acceptLanguage, string storedLanguage)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(16, 0));
        using var visitor = _factory.CreateApiClient(acceptLanguage);

        using var response = await visitor.Post("api/appointment", booking);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await _stored.SingleForEmail(booking.Email)).Language, Is.EqualTo(storedLanguage));
    }
}
