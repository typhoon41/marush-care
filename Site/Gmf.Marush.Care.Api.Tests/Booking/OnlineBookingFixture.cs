using System.Net;
using Gmf.Mail.Common.Models;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Enumerations;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>POST api/appointment: what an online request stores (AppointmentController.Post, AppointmentRepository.Create).</summary>
public sealed class OnlineBookingFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly StoredAppointments _stored;
    private readonly PublicSite _site;

    public OnlineBookingFixture()
    {
        _stored = new(_factory);
        _site = new(_factory);
    }

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldEndAfterTheDurationInServerLocalTime()
    {
        var date = BookingWindow.Weekday(3);
        var booking = OnlineBooking.On(date, new TimeOnly(14, 30)) with { Duration = 120 };

        await _site.Request(booking);

        var stored = await _stored.SingleForEmail(booking.Email);
        var localStart = new DateTimeOffset(date.ToDateTime(new TimeOnly(14, 30), DateTimeKind.Local));
        var expected = new { Offset = TimeSpan.Zero, Start = localStart.UtcDateTime, End = (DateTime?)localStart.AddMinutes(120).UtcDateTime };
        var actual = new { stored.ScheduledFor.Offset, Start = stored.ScheduledFor.UtcDateTime, End = stored.ExpectedEndTime?.UtcDateTime };
        Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [TestCase(1, 600)]
    [TestCase(0, 0)]
    [TestCase(99_999_999, 30)]
    public async Task ShouldStoreSumAndDurationUnchecked(int sum, int duration)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0)) with { Sum = sum, Duration = duration };

        await _site.Request(booking);

        var stored = await _stored.SingleForEmail(booking.Email);
        var actual = new { stored.Money, Length = stored.ExpectedEndTime - stored.ScheduledFor };
        Assert.That(actual, Is.EqualTo(new { Money = (decimal?)sum, Length = (TimeSpan?)TimeSpan.FromMinutes(duration) }).UsingPropertiesComparer());
    }

    [TestCase(-1)]
    [TestCase(100_000_000)]
    public async Task ShouldRejectASumOutsideTheMoneyRange(int sum)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0)) with { Sum = sum };

        var status = await _site.Book(booking);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
        }
    }

    // Duration has no validator rule; a negative one makes Period throw, which surfaces as a 500 and emails the developer.
    [Test]
    public async Task ShouldFailAndEmailTheDeveloperOnANegativeDuration()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(13, 0)) with { Duration = -30 };
        var developerEmailsBefore = DeveloperEmails().Count;

        var status = await _site.Book(booking);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status, Is.EqualTo(HttpStatusCode.InternalServerError));
            Assert.That(await _stored.ForEmail(booking.Email), Is.Empty);
            Assert.That(DeveloperEmails(), Has.Count.EqualTo(developerEmailsBefore + 1));
            Assert.That(DeveloperEmails()[^1].Subject, Is.EqualTo("Unhandled exception occurred!"));
        }
    }

    [Test]
    public async Task ShouldStoreARequestedOnlineAppointmentInTheVisitorLanguage()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(15, 0)) with
        {
            Treatments = ["Hydrafacial treatment"],
            SerbianTreatments = ["Hidrafacijalni tretman"],
            Sum = 4500,
            Duration = 90
        };

        await _site.Request(booking, "en");

        var stored = await _stored.SingleForEmail(booking.Email);
        var actual = new { Status = stored.Status.Id, stored.BookedOnline, stored.Language, stored.Money, Treatments = stored.TreatmentNames().ToArray(), stored.Phone };
        var expected = new { Status = AppointmentStatus.Requested.Value, BookedOnline = true, Language = (string?)"en", Money = (decimal?)4500m, Treatments = new[] { "Hidrafacijalni tretman" }, booking.Phone };
        Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [TestCase("de", "sr")]
    [TestCase("ru", "ru")]
    public async Task ShouldFallBackToSerbianForAnUnsupportedLanguage(string acceptLanguage, string storedLanguage)
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(5), new TimeOnly(16, 0));

        await _site.Request(booking, acceptLanguage);

        Assert.That((await _stored.SingleForEmail(booking.Email)).Language, Is.EqualTo(storedLanguage));
    }

    private IReadOnlyList<EmailMessage> DeveloperEmails() => _factory.Emails.DeliveredTo(MarushApiFactory.DeveloperAddress);
}
