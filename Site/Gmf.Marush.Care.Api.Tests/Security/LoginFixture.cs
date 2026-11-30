using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Events.User;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>POST api/user/login (UserController.Login, UserService.Validate) and the DEBUG-only api/user/create.</summary>
public sealed class LoginTests
{
    private readonly MarushApiFactory _factory = new();
    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();
    [Test]
    public async Task Rule031_ValidLogin_ReturnsATokenForTheConfiguredIssuerAudienceAndExpiry_AndAuditsTheSuccess()
    {
        var account = await StaffAccount.Register(_factory);
        using var client = _factory.CreateApiClient();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(await account.SignIn(client));

        Assert.That(token.Issuer, Is.EqualTo("https://issuer.marush.test"));
        Assert.That(token.Audiences, Is.EqualTo(["https://audience.marush.test"]));
        Assert.That(token.ValidTo - DateTime.UtcNow, Is.InRange(TimeSpan.FromMinutes(58), TimeSpan.FromMinutes(60)));
        var audit = await _factory.PublishedEvents.WaitFor<UserAuthenticated>(published => published.Details()[0] == account.Username);
        Assert.That(audit.Name, Is.EqualTo("UserAuthenticated"));
    }

    // RULE-042: the failure audit is queued in the request's unit of work; it is published only because a 400 still commits.
    [Test]
    public async Task Rule031_Rule042_WrongPassword_Returns400WithoutAToken_AndTheFailureAuditIsPublished()
    {
        var account = await StaffAccount.Register(_factory);
        using var client = _factory.CreateApiClient();

        using var response = await client.Post("api/user/login", new { email = account.Username, password = "not-the-password" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(await response.Content.ReadAsStringAsync(TestContext.CurrentContext.CancellationToken), Does.Not.Contain("token"));
        var audit = await _factory.PublishedEvents.WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == account.Username);
        Assert.That(audit.Name, Is.EqualTo("UserUnauthorized"));
    }

    [Test]
    public async Task Rule031_UnknownUser_IsTreatedLikeAWrongPassword()
    {
        var username = $"nobody-{Guid.NewGuid():N}";
        using var client = _factory.CreateApiClient();

        using var response = await client.Post("api/user/login", new { email = username, password = "anything" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = await _factory.PublishedEvents.WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == username);
    }

    // RULE-030: login and client create carry ValidateCaptchaAttribute too; outside Production no Captcha headers are needed.
    [Test]
    public async Task Rule030_LoginAndClientCreate_NeedNoCaptchaHeadersOutsideProduction()
    {
        var account = await StaffAccount.Register(_factory);
        using var client = _factory.CreateApiClient();

        client.UseToken(await account.SignIn(client));
        using var created = await client.Post("api/customer", new CustomerCardBody());

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

#if DEBUG
    [Test]
    public async Task Rule041_UserCreation_ExistsInDebugBuilds_AndNeedsNoLogin()
    {
        var username = $"created-{Guid.NewGuid():N}";
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", new { email = username, password = "fake-password-for-tests" });
        using var login = await client.Post("api/user/login", new { email = username, password = "fake-password-for-tests" });

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
#else
    [Test]
    public async Task Rule041_UserCreation_DoesNotExistInReleaseBuilds()
    {
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", new { email = $"created-{Guid.NewGuid():N}", password = "fake-password-for-tests" });

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
#endif
}
