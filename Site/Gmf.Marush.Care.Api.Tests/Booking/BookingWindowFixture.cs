using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>AppointmentRequestValidator date and time rules, against the server clock (AppointmentBookingWindow).</summary>
public sealed class BookingWindowTests
{
    private readonly MarushApiFactory _factory = new();
    private static readonly TimeOnly Noon = new(12, 0);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    // Expected status for a date: inside today..today+1 month and Monday to Friday.
    private static HttpStatusCode Verdict(DateOnly date) =>
        date >= BookingWindow.Today && date <= BookingWindow.LastDay && BookingWindow.IsWeekday(date)
            ? HttpStatusCode.OK
            : HttpStatusCode.BadRequest;

    [Test]
    public async Task Rule017_Today_IsAcceptedOnAWeekday_EvenWhenTheTimeHasPassed()
    {
        var today = BookingWindow.Today;

        var status = await Book(today, Noon);

        Assert.That(status, Is.EqualTo(Verdict(today)));
    }

    [Test]
    public async Task Rule017_SameDayNextMonth_IsTheLastDay_TheDayAfterIsRejected()
    {
        var lastDay = BookingWindow.LastDay;
        var firstWeekdayAfter = lastDay.AddDays(1);
        while (!BookingWindow.IsWeekday(firstWeekdayAfter))
        {
            firstWeekdayAfter = firstWeekdayAfter.AddDays(1);
        }

        Assert.That(await Book(lastDay, Noon), Is.EqualTo(Verdict(lastDay)));
        Assert.That(await Book(firstWeekdayAfter, Noon), Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Rule017_Yesterday_IsRejected() =>
        Assert.That(await Book(BookingWindow.Today.AddDays(-1), Noon), Is.EqualTo(HttpStatusCode.BadRequest));

    [TestCase(DayOfWeek.Saturday)]
    [TestCase(DayOfWeek.Sunday)]
    public async Task Rule017_WeekendInsideTheWindow_IsRejected(DayOfWeek day) =>
        Assert.That(await Book(BookingWindow.Next(day), Noon), Is.EqualTo(HttpStatusCode.BadRequest));

    [Test]
    public async Task Rule017_AWeekdayInsideTheWindow_IsAccepted() =>
        Assert.That(await Book(BookingWindow.Weekday(1), Noon), Is.EqualTo(HttpStatusCode.OK));

    // RULE-019 is marked wrong in RULE_REVIEWS.json (Phase 5 will move the last start to 20:00); this pins today's server rule.
    [TestCase(12, 0, HttpStatusCode.OK)]
    [TestCase(20, 45, HttpStatusCode.OK)]
    [TestCase(21, 0, HttpStatusCode.BadRequest)]
    [TestCase(11, 45, HttpStatusCode.BadRequest)]
    [TestCase(12, 10, HttpStatusCode.BadRequest)]
    public async Task Rule019_StartHour12To20_OnQuarterHours(int hour, int minute, HttpStatusCode expected) =>
        Assert.That(await Book(BookingWindow.Weekday(2), new TimeOnly(hour, minute)), Is.EqualTo(expected));

    // RULE-021 is marked wrong (Phase 5 anchors the regex); "0641234567abc" passing is the half-anchored regex today.
    [TestCase("0641234567", HttpStatusCode.OK)]
    [TestCase("+381641234567", HttpStatusCode.OK)]
    [TestCase("0641234567abc", HttpStatusCode.OK)]
    [TestCase("abc+38164123456", HttpStatusCode.OK)]
    [TestCase("0123", HttpStatusCode.BadRequest)]
    [TestCase("0641234567abcdefg", HttpStatusCode.BadRequest)]
    public async Task Rule021_PhoneRegexIsHalfAnchored_MaximumSixteenCharacters(string phone, HttpStatusCode expected)
    {
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", OnlineBooking.On(BookingWindow.Weekday(2), Noon) with { Phone = phone });

        Assert.That(response.StatusCode, Is.EqualTo(expected));
    }

    // RULE-030: ValidateCaptchaAttribute skips the check outside Production, so no Captcha/CaptchaAction headers are needed here.
    [Test]
    public async Task Rule030_CaptchaIsSkippedOutsideProduction()
    {
        using var visitor = _factory.CreateApiClient();

        using var response = await visitor.Post("api/appointment", OnlineBooking.On(BookingWindow.Weekday(1), Noon));

        Assert.That(MarushApiFactory.EnvironmentName, Is.EqualTo("Test"));
        Assert.That(response.RequestMessage?.Headers.Contains("Captcha"), Is.False);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private async Task<HttpStatusCode> Book(DateOnly date, TimeOnly time)
    {
        using var visitor = _factory.CreateApiClient();
        using var response = await visitor.Post("api/appointment", OnlineBooking.On(date, time));
        return response.StatusCode;
    }
}
