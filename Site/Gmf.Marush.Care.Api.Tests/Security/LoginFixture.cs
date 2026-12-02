using System.IdentityModel.Tokens.Jwt;
using System.Net;
using Gmf.Marush.Care.Domain.Events.User;
using Gmf.Marush.Care.Api.Tests.Security.Sources;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>POST api/user/login (UserController.Login, UserService.Validate) and the DEBUG-only api/user/create.</summary>
public sealed class LoginFixture
{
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
        var expected = new IssuedToken("https://issuer.marush.test", ["https://audience.marush.test"], true, "UserAuthenticated");
        Assert.That(IssuedToken.From(token, audit.Name), Is.EqualTo(expected).UsingPropertiesComparer());
    }

    // The failure audit is queued in the request's unit of work; it is published only because a 400 still commits.
    [Test]
    public async Task ShouldRejectAWrongPasswordAndPublishTheFailureAudit()
    {
        var account = await StaffAccount.Register(_factory);

        var outcome = await SignIn(new Credentials(account.Username, "not-the-password"));

        Assert.That(outcome, Is.EqualTo(LoginOutcome.Refused()).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldTreatAnUnknownUserLikeAWrongPassword()
    {
        var outcome = await SignIn(Credentials.Unique() with { Password = "anything" });

        Assert.That(outcome, Is.EqualTo(LoginOutcome.Refused()).UsingPropertiesComparer());
    }

    // Login and client create carry ValidateCaptchaAttribute too; outside Production no Captcha headers are needed.
    [Test]
    public async Task ShouldNeedNoCaptchaHeadersOutsideProduction()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        using var created = await desk.Staff.Post("api/customer", new CustomerCardBody());

        Assert.That(CaptchaFreeCall.From(created), Is.EqualTo(CaptchaFreeCall.Accepted(HttpStatusCode.Created)).UsingPropertiesComparer());
    }

#if DEBUG
    [Test]
    public async Task ShouldCreateUsersWithoutLoginInDebugBuilds()
    {
        var credentials = Credentials.Unique();
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", credentials);

        var login = await LoginStatus(credentials);
        Assert.That(new UserCreation(created.StatusCode, login), Is.EqualTo(new UserCreation(HttpStatusCode.OK, HttpStatusCode.OK)).UsingPropertiesComparer());
    }
#else
    [Test]
    public async Task ShouldNotOfferUserCreationInReleaseBuilds()
    {
        using var client = _factory.CreateApiClient();

        using var created = await client.Post("api/user/create", Credentials.Unique());

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
#endif

    private async Task<HttpResponseMessage> Post(Credentials credentials)
    {
        using var client = _factory.CreateApiClient();
        return await client.Post("api/user/login", credentials);
    }

    private async Task<HttpStatusCode> LoginStatus(Credentials credentials)
    {
        using var response = await Post(credentials);
        return response.StatusCode;
    }

    // A refused login answers without a token and publishes UserAuthenticationFailure for the username.
    private async Task<LoginOutcome> SignIn(Credentials credentials)
    {
        using var response = await Post(credentials);
        var body = await response.Content.ReadAsStringAsync(TestContext.CurrentContext.CancellationToken);
        var audit = await _factory.PublishedEvents.WaitFor<UserAuthenticationFailure>(published => published.Details()[0] == credentials.Email);
        return new LoginOutcome(response.StatusCode, body.Contains("token", StringComparison.Ordinal), audit.Name);
    }
}
