using System.IdentityModel.Tokens.Jwt;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Security;

/// <summary>The parts of an issued JWT the API configures, whether it lasts the configured hour, and the audit event of the login.</summary>
public sealed record IssuedToken(string Issuer, IReadOnlyList<string> Audiences, bool LastsTheConfiguredHour, string AuditEvent)
{
    private static readonly TimeSpan ShortestRemainingLifetime = TimeSpan.FromMinutes(58);
    private static readonly TimeSpan LongestRemainingLifetime = TimeSpan.FromMinutes(60);

    public static IssuedToken From(JwtSecurityToken token, string auditEvent)
    {
        ArgumentNullException.ThrowIfNull(token);
        var remaining = token.ValidTo - TimeProvider.System.GetUtcNow().UtcDateTime;
        return new(token.Issuer, [.. token.Audiences], remaining >= ShortestRemainingLifetime && remaining <= LongestRemainingLifetime, auditEvent);
    }
}
