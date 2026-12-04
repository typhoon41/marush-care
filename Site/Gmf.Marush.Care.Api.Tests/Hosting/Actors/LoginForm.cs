using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>The admin login form posting to api/user/login, and the DEBUG-only api/user/create next to it.</summary>
public sealed class LoginForm(MarushApiFactory factory)
{
    public async Task<HttpResponseMessage> Submit(Credentials credentials)
    {
        using var client = factory.CreateApiClient();
        return await client.Post(ApiRoute.Login, credentials);
    }

    public async Task<HttpStatusCode> Status(Credentials credentials)
    {
        using var response = await Submit(credentials);
        return response.StatusCode;
    }

    /// <summary>A refused login answers without a token and publishes UserAuthenticationFailure for the username.</summary>
    public async Task<LoginOutcome> Refusal(Credentials credentials)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        using var response = await Submit(credentials);
        var body = await response.Content.ReadAsStringAsync(TestContext.CurrentContext.CancellationToken);
        var audit = await factory.PublishedEvents.WaitForFailedLoginOf(credentials.Email);
        return new LoginOutcome(response.StatusCode, body.Contains("token", StringComparison.Ordinal), audit.Name);
    }

    public async Task<HttpStatusCode> CreateUser(Credentials credentials)
    {
        using var client = factory.CreateApiClient();
        using var response = await client.Post(ApiRoute.CreateUser, credentials);
        return response.StatusCode;
    }
}
