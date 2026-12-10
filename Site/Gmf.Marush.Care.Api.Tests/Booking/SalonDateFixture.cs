using Gmf.Marush.Care.Api.Tests.Booking.Sources;

namespace Gmf.Marush.Care.Api.Tests.Booking;

/// <summary>The booking window counts days in Belgrade, not in UTC or the server's own zone.</summary>
public sealed class SalonDateFixture
{
    private readonly MarushApiFactory _factory = new(new FixedClock(SalonDateSource.Now));
    private readonly PublicSite _site;

    public SalonDateFixture() => _site = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(typeof(SalonDateSource), nameof(SalonDateSource.Cases))]
    public async Task CountWindowInSalonDays(BookingDateData day)
    {
        var status = await _site.Book(OnlineBooking.On(day.Date, SalonHours.Noon));

        status.ShouldEqual(day.Expected);
    }
}
