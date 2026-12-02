namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class RejectedSumSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new RejectedSumData(Sum: -1)),
        new(new RejectedSumData(Sum: MoneyLimit.BookingAboveMaximum))
    ];
}
