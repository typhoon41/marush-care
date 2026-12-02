using System.IdentityModel.Tokens.Jwt;
using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>POST api/user/login (UserController.Login, UserService.Validate) and the DEBUG-only api/user/create.</summary>
public sealed class LoginFixture
{
    private readonly MarushApiFactory _factory = new();
    private readonly LoginForm _form;

    public LoginFixture() => _form = new(_factory);

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task ShouldIssueAConfiguredTokenAndAuditTheSuccess()
    {
        var account = await StaffAccount.Register(_factory);
        using var client = _factory.CreateApiClient();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(await account.SignIn(client));

        var audit = await _factory.PublishedEvents.WaitForLoginOf(account.Username);
        var expected = new IssuedToken(_factory.Setting(JwtSetting.Issuer), [_factory.Setting(JwtSetting.Audience)], true, "UserAuthenticated");
        Assert.That(IssuedToken.From(token, audit.Name), Is.EqualTo(expected).UsingPropertiesComparer());
    }

    // The failure audit is queued in the request's unit of work; it is published only because a 400 still commits.
    [Test]
    public async Task ShouldRejectAWrongPasswordAndPublishTheFailureAudit()
    {
        var account = await StaffAccount.Register(_factory);

        var outcome = await _form.Refusal(account.LoginBody with { Password = "not-the-password" });

        Assert.That(outcome, Is.EqualTo(LoginOutcome.Refused()).UsingPropertiesComparer());
    }

    [Test]
    public async Task ShouldTreatAnUnknownUserLikeAWrongPassword()
    {
        var outcome = await _form.Refusal(Credentials.Unique() with { Password = "anything" });

        Assert.That(outcome, Is.EqualTo(LoginOutcome.Refused()).UsingPropertiesComparer());
    }

    // Login and client create carry ValidateCaptchaAttribute too; outside Production no Captcha headers are needed.
    [Test]
    public async Task ShouldNeedNoCaptchaHeadersOutsideProduction()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        using var created = await desk.SendNewClient(new CustomerCardBody());

        Assert.That(CaptchaFreeCall.From(created), Is.EqualTo(CaptchaFreeCall.Accepted(HttpStatusCode.Created)).UsingPropertiesComparer());
    }

#if DEBUG
    [Test]
    public async Task ShouldCreateUsersWithoutLoginInDebugBuilds()
    {
        var credentials = Credentials.Unique();

        var created = await _form.CreateUser(credentials);

        var creation = new UserCreation(created, await _form.Status(credentials));
        Assert.That(creation, Is.EqualTo(new UserCreation(HttpStatusCode.OK, HttpStatusCode.OK)).UsingPropertiesComparer());
    }
#else
    [Test]
    public async Task ShouldNotOfferUserCreationInReleaseBuilds()
    {
        var created = await _form.CreateUser(Credentials.Unique());

        Assert.That(created, Is.EqualTo(HttpStatusCode.NotFound));
    }
#endif
}
