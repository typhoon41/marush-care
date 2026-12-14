namespace Gmf.Marush.Care.Api.Tests.Mail.Sources;

/// <summary>An Smtp:Application tenant and the token provider the API signs in to SMTP with.</summary>
public sealed record MailAccountData(string Account, string TenantId, string ExpectedProvider);
