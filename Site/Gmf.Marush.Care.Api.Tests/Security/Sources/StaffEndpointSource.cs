namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

public static class StaffEndpointSource
{
    public static string WeekRoute => ApiRoute.CalendarWeek(new DateOnly(2031, 7, 7));

    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new StaffEndpointData(Method: "GET", Route: WeekRoute)),
        new(new StaffEndpointData(Method: "GET", Route: ApiRoute.CustomerById(Guid.Empty))),
        new(new StaffEndpointData(Method: "POST", Route: ApiRoute.AllCustomers)),
        new(new StaffEndpointData(Method: "POST", Route: ApiRoute.CalendarEntry)),
        new(new StaffEndpointData(Method: "DELETE", Route: ApiRoute.CalendarEntryById(Guid.Empty)))
    ];
}
