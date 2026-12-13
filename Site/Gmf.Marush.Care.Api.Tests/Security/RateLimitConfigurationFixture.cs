namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>
/// The RateLimits section is checked at startup (RateLimitExtensions), so a limit the limiter would reject, or an
/// endpoint naming an unconfigured policy, stops the host instead of failing the first request.
/// </summary>
public sealed class RateLimitConfigurationFixture
{
    private readonly MarushApiFactory _factory = new()
    {
        Settings = new Dictionary<string, string> { ["RateLimits:Login:PermitLimit"] = "0" }
    };

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public void RefuseUnusableLimitAtStartup()
    {
        var failure = _factory.StartupFailure();

        failure.ShouldEqual("Rate limit policy 'Login' needs a positive PermitLimit and Window.");
    }
}
