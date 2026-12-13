using System.Net;
using Gmf.Marush.Care.Api.Tests.Security.Sources;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>The API answers only the site's own hosts (AllowedHosts) and browser origin (CORS from Site:Url).</summary>
public sealed class SiteBoundaryFixture
{
    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(typeof(HostSource), nameof(HostSource.Cases))]
    public async Task AnswerOnlyKnownHosts(HostData host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, StaffEndpointSource.WeekRoute);
        request.Headers.Host = host.Host;

        var status = await StatusOf(request);

        status.ShouldEqual(host.Expected);
    }

    [TestCaseSource(typeof(OriginSource), nameof(OriginSource.Cases))]
    public async Task AllowOnlySiteOrigin(OriginData origin)
    {
        using var preflight = new HttpRequestMessage(HttpMethod.Options, ApiRoute.Appointment);
        preflight.Headers.Add("Origin", origin.Origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");

        var allowed = await AllowedOriginFor(preflight);

        allowed.ShouldEqual(origin.Expected);
    }

    private async Task<HttpStatusCode> StatusOf(HttpRequestMessage request)
    {
        using var client = _factory.CreateApiClient();
        using var response = await client.Send(request);
        return response.StatusCode;
    }

    private async Task<string?> AllowedOriginFor(HttpRequestMessage preflight)
    {
        using var client = _factory.CreateApiClient();
        using var response = await client.Send(preflight);
        return response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins) ? origins.Single() : null;
    }
}
