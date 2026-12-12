using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

public static class HostSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData(new HostData(Host: "site.marush.test", Expected: HttpStatusCode.Unauthorized)).SetArgDisplayNames("site host"),
        new TestCaseData(new HostData(Host: "localhost", Expected: HttpStatusCode.Unauthorized)).SetArgDisplayNames("localhost"),
        new TestCaseData(new HostData(Host: "attacker.example", Expected: HttpStatusCode.BadRequest)).SetArgDisplayNames("foreign host")
    ];
}
