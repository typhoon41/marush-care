using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class StartTimeSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new StartTimeData(Start: new TimeOnly(12, 0), Expected: HttpStatusCode.OK)),
        new(new StartTimeData(Start: new TimeOnly(20, 0), Expected: HttpStatusCode.OK)),
        new(new StartTimeData(Start: new TimeOnly(20, 15), Expected: HttpStatusCode.BadRequest)),
        new(new StartTimeData(Start: new TimeOnly(20, 45), Expected: HttpStatusCode.BadRequest)),
        new(new StartTimeData(Start: new TimeOnly(21, 0), Expected: HttpStatusCode.BadRequest)),
        new(new StartTimeData(Start: new TimeOnly(11, 45), Expected: HttpStatusCode.BadRequest)),
        new(new StartTimeData(Start: new TimeOnly(12, 10), Expected: HttpStatusCode.BadRequest))
    ];
}
