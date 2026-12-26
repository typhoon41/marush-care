using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using GMForce.Emails.Contracts;
using Microsoft.Identity.Client;

namespace Gmf.Marush.Care.Infrastructure.Services;

/// <summary>Exchange Online access tokens for SMTP, through the client credentials flow; MSAL caches them until they expire.</summary>
public class MicrosoftEntraTokenProvider(MailApplicationSettings settings) : IOAuthTokenProvider
{
    private static readonly string[] ExchangeOnlineScopes = ["https://outlook.office365.com/.default"];

    private readonly IConfidentialClientApplication _application = ConfidentialClientApplicationBuilder
        .Create(settings.ClientId)
        .WithClientSecret(settings.ClientSecret)
        .WithTenantId(settings.TenantId)
        .Build();

    public async Task<string> GetAccessToken(CancellationToken cancellationToken = default)
    {
        var result = await _application.AcquireTokenForClient(ExchangeOnlineScopes).ExecuteAsync(cancellationToken);
        return result.AccessToken;
    }
}
