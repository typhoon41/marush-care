using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Security;

/// <summary>The answer to a login attempt, whether it carried a token, and the name of the audit event it published.</summary>
public sealed record LoginOutcome(HttpStatusCode Status, bool TokenIssued, string AuditEvent)
{
    public static LoginOutcome Refused() => new(HttpStatusCode.BadRequest, false, "UserUnauthorized");
}
