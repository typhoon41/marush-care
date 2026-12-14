using GMForce.Emails.Models;

namespace Gmf.Marush.Care.Infrastructure.Injection.Configuration;

/// <summary>
/// The OAuth client allowed to send as the salon's mailbox: an Entra ID app (SMTP.SendAsApp) for Exchange Online, or,
/// without a tenant, a Google OAuth client with the refresh token the Gmail account granted.
/// </summary>
public class MailApplicationSettings
{
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;

    public bool UsesGoogle => string.IsNullOrWhiteSpace(TenantId);

    public GoogleOAuthSettings ToGoogle() => new(ClientId, ClientSecret, RefreshToken);
}
