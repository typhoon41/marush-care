namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class StoredMoneySource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new StoredMoneyData(Money: 12_500.50m, Start: new TimeOnly(12, 0))),
        new(new StoredMoneyData(Money: 99_999_999.99m, Start: new TimeOnly(13, 0))),
        new(new StoredMoneyData(Money: 0m, Start: new TimeOnly(14, 0))),
        new(new StoredMoneyData(Money: null, Start: new TimeOnly(15, 0)))
    ];
}
