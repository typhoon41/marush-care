using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class VisitorNameSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new VisitorNameData(Case: "both given", Name: "Ana", Surname: "Petrović", Expected: HttpStatusCode.OK)),
        Row(new VisitorNameData(Case: "empty name", Name: string.Empty, Surname: "Petrović", Expected: HttpStatusCode.BadRequest)),
        Row(new VisitorNameData(Case: "blank name", Name: "   ", Surname: "Petrović", Expected: HttpStatusCode.BadRequest)),
        Row(new VisitorNameData(Case: "blank surname", Name: "Ana", Surname: "   ", Expected: HttpStatusCode.BadRequest))
    ];

    private static TestCaseData Row(VisitorNameData data) => new TestCaseData(data).SetArgDisplayNames(data.Case);
}
