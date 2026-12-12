namespace Gmf.Marush.Care.Infrastructure.Injection.Configuration;

/// <summary>The Entra ID app registration allowed to send as the salon's mailbox (SMTP.SendAsApp).</summary>
public class MailApplicationSettings
{
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
