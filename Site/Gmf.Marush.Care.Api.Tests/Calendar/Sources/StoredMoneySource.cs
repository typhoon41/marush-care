namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class StoredMoneySource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new StoredMoneyData(Money: 12_500.50m, Start: SalonHours.Noon)),
        new(new StoredMoneyData(Money: MoneyLimit.EntryMaximum, Start: SalonHours.OneHourAfterNoon)),
        new(new StoredMoneyData(Money: 0m, Start: new TimeOnly(14, 0))),
        new(new StoredMoneyData(Money: null, Start: new TimeOnly(15, 0)))
    ];
}
