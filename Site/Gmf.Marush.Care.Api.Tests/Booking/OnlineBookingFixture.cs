using System.Net;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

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
    public async Task ShouldStoreARequestedOnlineAppointmentEndingAfterTheDuration()
    {
        var booking = OnlineBooking.On(BookingWindow.Weekday(3), new TimeOnly(14, 30)) with { Duration = 120 };

        var stored = await Request(booking);

        Assert.That(stored, Is.EqualTo(StoredBooking.ExpectedFor(booking)).UsingPropertiesComparer());
    }

    [TestCaseSource(typeof(UncheckedAmountSource), nameof(UncheckedAmountSource.Cases))]
    public async Task ShouldStoreSumAndDurationUnchecked(UncheckedAmountData amount)
    {
        var booking = Booking() with { Sum = amount.Sum, Duration = amount.Duration };

        var stored = await Request(booking);

        Assert.That(stored, Is.EqualTo(StoredBooking.ExpectedFor(booking)).UsingPropertiesComparer());
    }

    [TestCaseSource(typeof(RejectedSumSource), nameof(RejectedSumSource.Cases))]
    public async Task ShouldRejectASumOutsideTheMoneyRange(RejectedSumData rejected)
    {
        var outcome = await _site.Attempt(Booking() with { Sum = rejected.Sum });

        Assert.That(outcome, Is.EqualTo(BookingOutcome.Rejected(HttpStatusCode.BadRequest)).UsingPropertiesComparer());
    }

    // Duration has no validator rule; a negative one makes Period throw, which surfaces as a 500 and emails the developer.
    [Test]
    public async Task ShouldFailAndEmailTheDeveloperOnANegativeDuration()
    {
        var outcome = await _site.Attempt(Booking() with { Duration = -30 });

        var expected = BookingOutcome.Rejected(HttpStatusCode.InternalServerError) with { DeveloperEmailSubjects = ["Unhandled exception occurred!"] };
        Assert.That(outcome, Is.EqualTo(expected).UsingPropertiesComparer());
    }

    [TestCaseSource(typeof(VisitorLanguageSource), nameof(VisitorLanguageSource.Cases))]
    public async Task ShouldStoreTheRequestInTheVisitorLanguage(VisitorLanguageData language)
    {
        var booking = Booking() with { Treatments = ["Hydrafacial treatment"], SerbianTreatments = ["Hidrafacijalni tretman"], Sum = 4500 };

        var stored = await Request(booking, language.AcceptLanguage);

        Assert.That(stored, Is.EqualTo(StoredBooking.ExpectedFor(booking) with { Language = language.StoredLanguage }).UsingPropertiesComparer());
    }

    private static OnlineBooking Booking() => OnlineBooking.On(BookingWindow.Weekday(4), new TimeOnly(12, 0));

    private async Task<StoredBooking> Request(OnlineBooking booking, string language = "sr")
    {
        await _site.Request(booking, language);
        return StoredBooking.From(await _stored.SingleForEmail(booking.Email));
    }
}
