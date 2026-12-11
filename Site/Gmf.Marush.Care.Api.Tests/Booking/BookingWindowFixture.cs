using System.Net;
using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>AppointmentRequestValidator date and time rules, against the server clock (AppointmentBookingWindow).</summary>
public sealed class BookingWindowFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly PublicSite _site;

    public BookingWindowFixture() => _site = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    /// <summary>Today is bookable on a weekday even when its noon has passed.</summary>
    [TestCaseSource(typeof(BookingDateSource), nameof(BookingDateSource.Cases))]
    public async Task AcceptWeekdaysUntilSameDayNextMonth(BookingDateData day)
    {
        var status = await _site.Book(OnlineBooking.On(day.Date, SalonHours.Noon));

        status.ShouldEqual(day.Expected);
    }

    /// <summary>The last online start is 20:00, the last time the booking form offers.</summary>
    [TestCaseSource(typeof(StartTimeSource), nameof(StartTimeSource.Cases))]
    public async Task AcceptQuarterHoursFromNoonToEight(StartTimeData time)
    {
        var status = await _site.Book(OnlineBooking.OnWeekday(2, time.Start));

        status.ShouldEqual(time.Expected);
    }

    [TestCaseSource(typeof(PhoneSource), nameof(PhoneSource.Cases))]
    public async Task AcceptOnlyWholeMobileOrInternationalPhone(PhoneData phone)
    {
        var status = await _site.Book(OnlineBooking.OnWeekday(2, SalonHours.Noon) with { Phone = phone.Phone });

        status.ShouldEqual(phone.Expected);
    }

    [TestCaseSource(typeof(VisitorNameSource), nameof(VisitorNameSource.Cases))]
    public async Task RequireNonBlankNameAndSurname(VisitorNameData visitor)
    {
        var status = await _site.Book(OnlineBooking.OnWeekday(3, SalonHours.Noon) with { Name = visitor.Name, Surname = visitor.Surname });

        status.ShouldEqual(visitor.Expected);
    }

    [Test]
    public async Task SkipCaptchaOutsideProduction()
    {
        using var response = await _site.Send(OnlineBooking.OnWeekday(1, SalonHours.Noon));

        CaptchaFreeCall.From(response).ShouldEqual(CaptchaFreeCall.Accepted(HttpStatusCode.OK));
    }
}
