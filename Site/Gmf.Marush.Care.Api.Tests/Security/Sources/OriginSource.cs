namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

public static class OriginSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData(new OriginData(Origin: "https://site.marush.test", Expected: "https://site.marush.test")).SetArgDisplayNames("site origin"),
        new TestCaseData(new OriginData(Origin: "https://attacker.example", Expected: null)).SetArgDisplayNames("foreign origin")
    ];
}
