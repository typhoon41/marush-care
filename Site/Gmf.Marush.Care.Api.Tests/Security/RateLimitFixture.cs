using System.Net;
using Gmf.Marush.Care.Api.Tests.Security.Sources;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>
/// Per-address limits on login, booking and the decision links (RateLimitExtensions), under a host whose limits are
/// two per window. Every request of the in-memory host comes from the same (unknown) address.
/// </summary>
public sealed class RateLimitFixture
{
    private readonly MarushApiFactory _factory = new() { Settings = RateLimitSource.TwoPerWindow };

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(typeof(RateLimitSource), nameof(RateLimitSource.Cases))]
    public async Task RefuseRequestsBeyondLimit(RateLimitData endpoint)
    {
        var statuses = await ThreeInARow(endpoint);

        statuses.ShouldEqual(endpoint.Expected);
    }

    private async Task<IReadOnlyList<HttpStatusCode>> ThreeInARow(RateLimitData endpoint) =>
        [await endpoint.Send(_factory), await endpoint.Send(_factory), await endpoint.Send(_factory)];
}
