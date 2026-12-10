using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class PhoneSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new PhoneData(Phone: "0641234567", Expected: HttpStatusCode.OK)),
        new(new PhoneData(Phone: "+381641234567", Expected: HttpStatusCode.OK)),
        new(new PhoneData(Phone: "0641234567abc", Expected: HttpStatusCode.BadRequest)),
        new(new PhoneData(Phone: "abc+38164123456", Expected: HttpStatusCode.BadRequest)),
        new(new PhoneData(Phone: "0123", Expected: HttpStatusCode.BadRequest)),
        new(new PhoneData(Phone: "0641234567abcdefg", Expected: HttpStatusCode.BadRequest))
    ];
}
