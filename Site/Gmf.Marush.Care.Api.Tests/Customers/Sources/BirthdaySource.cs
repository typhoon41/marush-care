namespace Gmf.Marush.Care.Api.Tests.Customers.Sources;

/// <summary>Birthdays around both ends of the window at BirthdaySource.Now, which is already 3 January 2031 in Belgrade.</summary>
public static class BirthdaySource
{
    public static readonly DateTimeOffset Now = new(2031, 1, 2, 23, 30, 0, TimeSpan.Zero);

    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new BirthdayData(Day: "not given", Birthday: null, Accepted: true)),
        Row(new BirthdayData(Day: "Belgrade today", Birthday: new DateOnly(2031, 1, 3), Accepted: true)),
        Row(new BirthdayData(Day: "Belgrade tomorrow", Birthday: new DateOnly(2031, 1, 4), Accepted: false)),
        Row(new BirthdayData(Day: "a day short of a hundred years", Birthday: new DateOnly(1931, 1, 4), Accepted: true)),
        Row(new BirthdayData(Day: "a hundred years ago", Birthday: new DateOnly(1931, 1, 3), Accepted: false))
    ];

    private static TestCaseData Row(BirthdayData data) => new TestCaseData(data).SetArgDisplayNames(data.Day);
}
