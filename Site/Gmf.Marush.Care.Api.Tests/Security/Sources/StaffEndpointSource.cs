namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

public static class StaffEndpointSource
{
    public const string WeekRoute = "api/calendar/week?weekStart=2031-07-07";

    public static IEnumerable<TestCaseData> Cases =>
    [
        new(new StaffEndpointData(Method: "GET", Route: WeekRoute)),
        new(new StaffEndpointData(Method: "GET", Route: $"api/customer/{Guid.Empty}")),
        new(new StaffEndpointData(Method: "POST", Route: "api/customer/get-all")),
        new(new StaffEndpointData(Method: "POST", Route: "api/calendar/entry")),
        new(new StaffEndpointData(Method: "DELETE", Route: $"api/calendar/entry/{Guid.Empty}"))
    ];
}
