using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Gmf.Marush.Care.Api.Tests.Security.Sources;

namespace Gmf.Marush.Care.Api.Tests.Security;

/// <summary>JWT bearer validation on the staff endpoints (AuthenticationExtensions, [Authorize] on CalendarController and CustomerController).</summary>
public sealed class TokenValidationFixture
{
    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(typeof(StaffEndpointSource), nameof(StaffEndpointSource.Cases))]
    public async Task ShouldRequireAToken(StaffEndpointData endpoint)
    {
        var status = await SendAnonymously(endpoint);

        Assert.That(status, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCaseSource(typeof(CraftedTokenSource), nameof(CraftedTokenSource.Cases))]
    public async Task ShouldAcceptOnlyTheConfiguredKeyIssuerAudienceAndLifetime(CraftedTokenData token)
    {
        var status = await WeekWith(Crafted(token));

        Assert.That(status, Is.EqualTo(token.Expected));
    }

    private string Crafted(CraftedTokenData token)
    {
        var expires = DateTime.UtcNow.AddMinutes(token.ExpiresInMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(token.Key ?? Jwt("Key")));
        var crafted = new JwtSecurityToken(token.Issuer ?? Jwt("Issuer"), token.Audience ?? Jwt("Audience"),
            [new Claim(ClaimTypes.Name, "crafted"), new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            expires.AddMinutes(-60), expires, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(crafted);
    }

    private string Jwt(string setting) =>
        _factory.Services.GetRequiredService<IConfiguration>()[$"Jwt:{setting}"] ?? throw new InvalidOperationException($"Jwt:{setting} is not configured.");

    private async Task<HttpStatusCode> SendAnonymously(StaffEndpointData endpoint)
    {
        using var anonymous = _factory.CreateApiClient();
        using var response = endpoint.Method switch
        {
            "POST" => await anonymous.Post(endpoint.Route, new { }),
            "DELETE" => await anonymous.Delete(endpoint.Route),
            _ => await anonymous.Get(endpoint.Route)
        };
        return response.StatusCode;
    }

    private async Task<HttpStatusCode> WeekWith(string token)
    {
        using var client = _factory.CreateApiClient();
        client.UseToken(token);
        using var response = await client.Get(StaffEndpointSource.WeekRoute);
        return response.StatusCode;
    }
}
