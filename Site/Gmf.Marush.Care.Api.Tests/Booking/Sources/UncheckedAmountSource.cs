namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class UncheckedAmountSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new UncheckedAmountData(Sum: 1, Duration: 600)),
        new(new UncheckedAmountData(Sum: 0, Duration: 0)),
        new(new UncheckedAmountData(Sum: MoneyLimit.BookingMaximum, Duration: 30))
    ];
}
