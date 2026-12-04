using System.Net;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>POST api/appointment: what an online request stores (AppointmentController.Post, AppointmentRepository.Create).</summary>
public sealed class OnlineBookingFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly PublicSite _site;

    public OnlineBookingFixture() => _site = new(_factory);

    private static OnlineBooking Booking => OnlineBooking.OnWeekday(4, SalonHours.Noon);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task StoreRequestEndingAfterDuration()
    {
        var booking = OnlineBooking.OnWeekday(3, new TimeOnly(14, 30)) with { Duration = 120 };

        var stored = StoredBooking.From(await _site.RequestStored(booking));

        stored.ShouldEqual(StoredBooking.ExpectedFor(booking));
    }

    [TestCaseSource(typeof(UncheckedAmountSource), nameof(UncheckedAmountSource.Cases))]
    public async Task StoreSumAndDurationUnchecked(UncheckedAmountData amount)
    {
        var booking = Booking with { Sum = amount.Sum, Duration = amount.Duration };

        var stored = StoredBooking.From(await _site.RequestStored(booking));

        stored.ShouldEqual(StoredBooking.ExpectedFor(booking));
    }

    [TestCaseSource(typeof(RejectedSumSource), nameof(RejectedSumSource.Cases))]
    public async Task RejectSumOutsideMoneyRange(RejectedSumData rejected)
    {
        var outcome = await _site.Attempt(Booking with { Sum = rejected.Sum });

        outcome.ShouldEqual(BookingOutcome.Rejected(HttpStatusCode.BadRequest));
    }

    /// <summary>Duration has no validator rule; a negative one makes Period throw, which surfaces as a 500 and emails the developer.</summary>
    [Test]
    public async Task EmailDeveloperOnNegativeDuration()
    {
        var outcome = await _site.Attempt(Booking with { Duration = -30 });

        var expected = BookingOutcome.Rejected(HttpStatusCode.InternalServerError) with { DeveloperEmailSubjects = [EmailSubject.UnhandledException] };
        outcome.ShouldEqual(expected);
    }

    [TestCaseSource(typeof(VisitorLanguageSource), nameof(VisitorLanguageSource.Cases))]
    public async Task StoreRequestInVisitorLanguage(VisitorLanguageData language)
    {
        var booking = Booking with { Treatments = ["Hydrafacial treatment"], SerbianTreatments = ["Hidrafacijalni tretman"], Sum = 4500 };

        var stored = StoredBooking.From(await _site.RequestStored(booking, language.AcceptLanguage));

        stored.ShouldEqual(StoredBooking.ExpectedFor(booking) with { Language = language.StoredLanguage });
    }
}
