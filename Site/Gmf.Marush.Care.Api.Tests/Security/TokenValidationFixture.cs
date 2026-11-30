using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Gmf.Marush.Care.Api.Tests.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>JWT bearer validation on the staff endpoints (AuthenticationExtensions, [Authorize] on CalendarController and CustomerController).</summary>
public sealed class TokenValidationFixture
{
    private const string WeekRoute = "api/calendar/week?weekStart=2031-07-07";

    private readonly MarushApiFactory _factory = new();

    public static IEnumerable<TestCaseData> StaffEndpoints =>
    [
        new("GET", WeekRoute),
        new("GET", $"api/customer/{Guid.Empty}"),
        new("POST", "api/customer/get-all"),
        new("POST", "api/calendar/entry"),
        new("DELETE", $"api/calendar/entry/{Guid.Empty}")
    ];

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(nameof(StaffEndpoints))]
    public async Task ShouldRequireAToken(string method, string route) =>
        Assert.That(await SendAnonymously(method, route), Is.EqualTo(HttpStatusCode.Unauthorized));

    [Test]
    public async Task ShouldAcceptATokenSignedWithTheConfiguredSettings() =>
        Assert.That(await WeekWith(Token(Jwt("Key"), Jwt("Issuer"), Jwt("Audience"), InFiveMinutes())), Is.EqualTo(HttpStatusCode.OK));

    [Test]
    public async Task ShouldRejectAnotherSigningKey() =>
        Assert.That(await WeekWith(Token("another-fake-signing-key-0000000000000000000000000000000000000", Jwt("Issuer"), Jwt("Audience"), InFiveMinutes())),
            Is.EqualTo(HttpStatusCode.Unauthorized));

    [Test]
    public async Task ShouldRejectAnotherIssuer() =>
        Assert.That(await WeekWith(Token(Jwt("Key"), "https://other-issuer.marush.test", Jwt("Audience"), InFiveMinutes())), Is.EqualTo(HttpStatusCode.Unauthorized));

    [Test]
    public async Task ShouldRejectAnotherAudience() =>
        Assert.That(await WeekWith(Token(Jwt("Key"), Jwt("Issuer"), "https://other-audience.marush.test", InFiveMinutes())), Is.EqualTo(HttpStatusCode.Unauthorized));

    // The default clock skew is 5 minutes, so the token expired 10 minutes ago.
    [Test]
    public async Task ShouldRejectAnExpiredToken() =>
        Assert.That(await WeekWith(Token(Jwt("Key"), Jwt("Issuer"), Jwt("Audience"), DateTime.UtcNow.AddMinutes(-10))), Is.EqualTo(HttpStatusCode.Unauthorized));

    private static DateTime InFiveMinutes() => DateTime.UtcNow.AddMinutes(5);

    private static string Token(string key, string issuer, string audience, DateTime expires)
    {
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, audience, [new Claim(ClaimTypes.Name, "crafted"), new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            expires.AddMinutes(-60), expires, credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string Jwt(string setting) =>
        _factory.Services.GetRequiredService<IConfiguration>()[$"Jwt:{setting}"] ?? throw new InvalidOperationException($"Jwt:{setting} is not configured.");

    private async Task<HttpStatusCode> SendAnonymously(string method, string route)
    {
        using var anonymous = _factory.CreateApiClient();
        using var response = method switch
        {
            "POST" => await anonymous.Post(route, new { }),
            "DELETE" => await anonymous.Delete(route),
            _ => await anonymous.Get(route)
        };
        return response.StatusCode;
    }

    private async Task<HttpStatusCode> WeekWith(string token)
    {
        using var client = _factory.CreateApiClient();
        client.UseToken(token);
        using var response = await client.Get(WeekRoute);
        return response.StatusCode;
    }
}
