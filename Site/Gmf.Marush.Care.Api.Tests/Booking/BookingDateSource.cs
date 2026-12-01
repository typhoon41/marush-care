using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;

namespace Gmf.Marush.Care.Api.Tests.Booking;

// Days are relative to the server clock; the display name stays stable while the dates move with it.
public static class BookingDateSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new BookingDateData(Day: "today", Date: BookingWindow.Today, Expected: Verdict(BookingWindow.Today))),
        Row(new BookingDateData(Day: "same day next month", Date: BookingWindow.LastDay, Expected: Verdict(BookingWindow.LastDay))),
        Row(new BookingDateData(Day: "first weekday after the window", Date: FirstWeekdayAfter(BookingWindow.LastDay), Expected: HttpStatusCode.BadRequest)),
        Row(new BookingDateData(Day: "yesterday", Date: BookingWindow.Today.AddDays(-1), Expected: HttpStatusCode.BadRequest)),
        Row(new BookingDateData(Day: "next Saturday", Date: BookingWindow.Next(DayOfWeek.Saturday), Expected: HttpStatusCode.BadRequest)),
        Row(new BookingDateData(Day: "next Sunday", Date: BookingWindow.Next(DayOfWeek.Sunday), Expected: HttpStatusCode.BadRequest)),
        Row(new BookingDateData(Day: "first weekday", Date: BookingWindow.Weekday(1), Expected: HttpStatusCode.OK))
    ];

    private static TestCaseData Row(BookingDateData data) => new TestCaseData(data).SetArgDisplayNames(data.Day);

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
}
