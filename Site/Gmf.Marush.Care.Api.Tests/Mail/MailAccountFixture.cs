using Gmf.Marush.Care.Api.Tests.Mail.Sources;
using GMForce.Emails.Contracts;

namespace Gmf.Marush.Care.Api.Tests.Mail;

/// <summary>
/// The test environment sends through Gmail and production through Exchange Online. Each needs its own OAuth token, and
/// an empty Smtp:Application:TenantId is what selects Gmail.
/// </summary>
[TestFixtureSource(typeof(MailAccountSource), nameof(MailAccountSource.Cases))]
public sealed class MailAccountFixture(MailAccountData account)
{
    private readonly MarushApiFactory _factory = new()
    {
        Settings = new Dictionary<string, string>
        {
            ["Smtp:Application:TenantId"] = account.TenantId,
            ["Smtp:Application:ClientId"] = "mail-client-id",
            ["Smtp:Application:ClientSecret"] = "mail-client-secret",
            ["Smtp:Application:RefreshToken"] = "mail-refresh-token"
        }
    };

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public void SignInWithTenantsTokenProvider()
    {
        var provider = _factory.Service<IOAuthTokenProvider>();

        provider.GetType().Name.ShouldEqual(account.ExpectedProvider);
    }
}
