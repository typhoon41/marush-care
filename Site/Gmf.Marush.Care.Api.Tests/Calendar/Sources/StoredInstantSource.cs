namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

public static class StoredInstantSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData(new StoredInstantData(Day: new DateOnly(2031, 1, 15), ExpectedStart: "2031-01-15T13:00:00.0000000+00:00"))
            .SetArgDisplayNames("winter, UTC+1"),
        new TestCaseData(new StoredInstantData(Day: new DateOnly(2031, 7, 15), ExpectedStart: "2031-07-15T12:00:00.0000000+00:00"))
            .SetArgDisplayNames("summer, UTC+2")
    ];
}
