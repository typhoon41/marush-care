using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Gmf.Marush.Care.Domain.Events.User;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>POST api/user/login (UserController.Login, UserService.Validate) and the DEBUG-only api/user/create.</summary>
public sealed class LoginFixture
{
    private const string FakePassword = "fake-password-for-tests";

    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldIssueAConfiguredTokenAndAuditTheSuccess()
    {
        var account = await StaffAccount.Register(_factory);
        using var client = _factory.CreateApiClient();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(await account.SignIn(client));

        var audit = await _factory.PublishedEvents.WaitFor<UserAuthenticated>(published => published.Details()[0] == account.Username);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(token.Issuer, Is.EqualTo("https://issuer.marush.test"));
            Assert.That(token.Audiences, Is.EqualTo(["https://audience.marush.test"]));
            Assert.That(token.ValidTo - DateTime.UtcNow, Is.InRange(TimeSpan.FromMinutes(58), TimeSpan.FromMinutes(60)));
            Assert.That(audit.Name, Is.EqualTo("UserAuthenticated"));
        }
    }

    // The failure audit is queued in the request's unit of work; it is published only because a 400 still commits.
    [Test]
    public async Task ShouldRejectAWrongPasswordAndPublishTheFailureAudit()
    {
        var account = await StaffAccount.Register(_factory);

        using var response = await SignIn(account.Username, "not-the-password");

        var audit = await _factory.PublishedEvents.WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == account.Username);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await response.Content.ReadAsStringAsync(TestContext.CurrentContext.CancellationToken), Does.Not.Contain("token"));
            Assert.That(audit.Name, Is.EqualTo("UserUnauthorized"));
        }
    }

    [Test]
    public async Task ShouldTreatAnUnknownUserLikeAWrongPassword()
    {
        var username = $"nobody-{Guid.NewGuid():N}";

        using var response = await SignIn(username, "anything");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        _ = await _factory.PublishedEvents.WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == username);
    }

    // Login and client create carry ValidateCaptchaAttribute too; outside Production no Captcha headers are needed.
    [Test]
    public async Task ShouldNeedNoCaptchaHeadersOutsideProduction()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        using var created = await desk.Staff.Post("api/customer", new CustomerCardBody());

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
    }

#if DEBUG
    [Test]
    public async Task ShouldCreateUsersWithoutLoginInDebugBuilds()
    {
        var username = $"created-{Guid.NewGuid():N}";
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", new { email = username, password = FakePassword });

        using var login = await SignIn(username, FakePassword);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }
#else
    [Test]
    public async Task ShouldNotOfferUserCreationInReleaseBuilds()
    {
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", new { email = $"created-{Guid.NewGuid():N}", password = FakePassword });

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
#endif

    private async Task<HttpResponseMessage> SignIn(string username, string password)
    {
        using var client = _factory.CreateApiClient();
        return await client.Post("api/user/login", new { email = username, password });
    }
}
