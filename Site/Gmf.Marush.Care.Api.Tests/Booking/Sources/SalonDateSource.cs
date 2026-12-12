using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>
/// Days around SalonDateSource.Now, 2031-01-02 23:30 UTC: already Friday 3 January 00:30 in Belgrade, so the UTC
/// date and the salon's date disagree on today and on the window's last day.
/// </summary>
public static class SalonDateSource
{
    public static readonly DateTimeOffset Now = new(2031, 1, 2, 23, 30, 0, TimeSpan.Zero);

    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new BookingDateData(Day: "UTC today, Belgrade yesterday", Date: new DateOnly(2031, 1, 2), Expected: HttpStatusCode.BadRequest)),
        Row(new BookingDateData(Day: "Belgrade today", Date: new DateOnly(2031, 1, 3), Expected: HttpStatusCode.OK)),
        Row(new BookingDateData(Day: "Belgrade same day next month", Date: new DateOnly(2031, 2, 3), Expected: HttpStatusCode.OK)),
        Row(new BookingDateData(Day: "day after the Belgrade window", Date: new DateOnly(2031, 2, 4), Expected: HttpStatusCode.BadRequest))
    ];

    private static TestCaseData Row(BookingDateData data) => new TestCaseData(data).SetArgDisplayNames(data.Day);
}
