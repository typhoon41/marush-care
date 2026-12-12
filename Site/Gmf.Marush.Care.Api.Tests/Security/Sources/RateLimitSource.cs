using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>Each limited endpoint, under the limit of two requests per window that TwoPerWindow sets.</summary>
public static class RateLimitSource
{
    public static IReadOnlyDictionary<string, string> TwoPerWindow => new Dictionary<string, string>
    {
        ["RateLimits:Login:PermitLimit"] = "2",
        ["RateLimits:Booking:PermitLimit"] = "2",
        ["RateLimits:Decision:PermitLimit"] = "2"
    };

    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData(new RateLimitData(
            async factory => await new LoginForm(factory).Status(Credentials.Unique()),
            [HttpStatusCode.BadRequest, HttpStatusCode.BadRequest, HttpStatusCode.TooManyRequests])).SetArgDisplayNames("login"),
        new TestCaseData(new RateLimitData(
            async factory => await new PublicSite(factory).Book(OnlineBooking.OnWeekday(4, SalonHours.Noon)),
            [HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests])).SetArgDisplayNames("booking"),
        new TestCaseData(new RateLimitData(
            async factory => await PreviewStatus(factory),
            [HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests])).SetArgDisplayNames("decision link")
    ];

    private static async Task<HttpStatusCode> PreviewStatus(MarushApiFactory factory)
    {
        using var response = await new SalonOwner(factory).Preview(DecisionTokens.Malformed);
        return response.StatusCode;
    }
}
