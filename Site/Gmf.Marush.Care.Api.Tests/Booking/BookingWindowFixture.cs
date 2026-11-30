using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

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

    [Test]
    public async Task ShouldAcceptTodayOnAWeekdayEvenWhenTheTimeHasPassed() =>
        Assert.That(await BookAt(BookingWindow.Today), Is.EqualTo(Verdict(BookingWindow.Today)));

    [Test]
    public async Task ShouldEndOnTheSameDayNextMonth()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await BookAt(BookingWindow.LastDay), Is.EqualTo(Verdict(BookingWindow.LastDay)));
            Assert.That(await BookAt(FirstWeekdayAfter(BookingWindow.LastDay)), Is.EqualTo(HttpStatusCode.BadRequest));
        }
    }

    [Test]
    public async Task ShouldRejectYesterday() =>
        Assert.That(await BookAt(BookingWindow.Today.AddDays(-1)), Is.EqualTo(HttpStatusCode.BadRequest));

    [TestCase(DayOfWeek.Saturday)]
    [TestCase(DayOfWeek.Sunday)]
    public async Task ShouldRejectWeekendDays(DayOfWeek day) =>
        Assert.That(await BookAt(BookingWindow.Next(day)), Is.EqualTo(HttpStatusCode.BadRequest));

    [Test]
    public async Task ShouldAcceptAWeekdayInsideTheWindow() =>
        Assert.That(await BookAt(BookingWindow.Weekday(1)), Is.EqualTo(HttpStatusCode.OK));

    // The last start is reviewed as wrong in RULE_REVIEWS.json (Phase 5 moves it to 20:00); this pins today's server rule.
    [TestCase(12, 0, HttpStatusCode.OK)]
    [TestCase(20, 45, HttpStatusCode.OK)]
    [TestCase(21, 0, HttpStatusCode.BadRequest)]
    [TestCase(11, 45, HttpStatusCode.BadRequest)]
    [TestCase(12, 10, HttpStatusCode.BadRequest)]
    public async Task ShouldAcceptQuarterHourStartsFromNoonTo2045(int hour, int minute, HttpStatusCode expected) =>
        Assert.That(await _site.Book(OnlineBooking.On(BookingWindow.Weekday(2), new TimeOnly(hour, minute))), Is.EqualTo(expected));

    // The phone check is reviewed as wrong (Phase 5 anchors the regex); "0641234567abc" passing is the half-anchored regex today.
    [TestCase("0641234567", HttpStatusCode.OK)]
    [TestCase("+381641234567", HttpStatusCode.OK)]
    [TestCase("0641234567abc", HttpStatusCode.OK)]
    [TestCase("abc+38164123456", HttpStatusCode.OK)]
    [TestCase("0123", HttpStatusCode.BadRequest)]
    [TestCase("0641234567abcdefg", HttpStatusCode.BadRequest)]
    public async Task ShouldAcceptAHalfAnchoredPhoneOfAtMostSixteenCharacters(string phone, HttpStatusCode expected) =>
        Assert.That(await _site.Book(OnlineBooking.On(BookingWindow.Weekday(2), Noon) with { Phone = phone }), Is.EqualTo(expected));

    // ValidateCaptchaAttribute skips the check outside Production, so no Captcha/CaptchaAction headers are needed here.
    [Test]
    public async Task ShouldSkipTheCaptchaOutsideProduction()
    {
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", OnlineBooking.On(BookingWindow.Weekday(1), Noon));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(MarushApiFactory.EnvironmentName, Is.EqualTo("Test"));
            Assert.That(response.RequestMessage?.Headers.Contains("Captcha"), Is.False);
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    // Inside today..today+1 month and Monday to Friday.
    private static HttpStatusCode Verdict(DateOnly date) =>
        date >= BookingWindow.Today && date <= BookingWindow.LastDay && BookingWindow.IsWeekday(date)
            ? HttpStatusCode.OK
            : HttpStatusCode.BadRequest;

    private static DateOnly FirstWeekdayAfter(DateOnly date)
    {
        var next = date.AddDays(1);
        while (!BookingWindow.IsWeekday(next))
        {
            next = next.AddDays(1);
        }

        return next;
    }

    private async Task<HttpStatusCode> BookAt(DateOnly date) => await _site.Book(OnlineBooking.On(date, Noon));
}
