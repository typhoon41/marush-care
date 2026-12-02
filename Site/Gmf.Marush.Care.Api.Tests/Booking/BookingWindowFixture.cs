using System.Net;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>AppointmentRequestValidator date and time rules, against the server clock (AppointmentBookingWindow).</summary>
public sealed class BookingWindowFixture
{
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly MarushApiFactory _factory = new();
    private readonly PublicSite _site;

    public BookingWindowFixture() => _site = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    // Today is bookable on a weekday even when its noon has passed.
    [TestCaseSource(typeof(BookingDateSource), nameof(BookingDateSource.Cases))]
    public async Task ShouldAcceptOnlyWeekdaysFromTodayToTheSameDayNextMonth(BookingDateData day)
    {
        var status = await _site.Book(OnlineBooking.On(day.Date, Noon));

        Assert.That(status, Is.EqualTo(day.Expected));
    }

    // The last start is reviewed as wrong in RULE_REVIEWS.json (Phase 5 moves it to 20:00); this pins today's server rule.
    [TestCaseSource(typeof(StartTimeSource), nameof(StartTimeSource.Cases))]
    public async Task ShouldAcceptQuarterHourStartsFromNoonTo2045(StartTimeData time)
    {
        var status = await _site.Book(OnlineBooking.On(BookingWindow.Weekday(2), time.Start));

        Assert.That(status, Is.EqualTo(time.Expected));
    }

    // The phone check is reviewed as wrong (Phase 5 anchors the regex); "0641234567abc" passing is the half-anchored regex today.
    [TestCaseSource(typeof(PhoneSource), nameof(PhoneSource.Cases))]
    public async Task ShouldAcceptAHalfAnchoredPhoneOfAtMostSixteenCharacters(PhoneData phone)
    {
        var status = await _site.Book(OnlineBooking.On(BookingWindow.Weekday(2), Noon) with { Phone = phone.Phone });

        Assert.That(status, Is.EqualTo(phone.Expected));
    }

    // ValidateCaptchaAttribute skips the check outside Production, so no Captcha/CaptchaAction headers are needed here.
    [Test]
    public async Task ShouldSkipTheCaptchaOutsideProduction()
    {
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", OnlineBooking.On(BookingWindow.Weekday(1), Noon));

        Assert.That(CaptchaFreeCall.From(response), Is.EqualTo(CaptchaFreeCall.Accepted(HttpStatusCode.OK)).UsingPropertiesComparer());
    }
}
