using System.Security.Cryptography;
using System.Text;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Services;

namespace Gmf.Marush.Care.Infrastructure.Services.Decisions;

/// <summary>
/// The owner's accept and reject links. They open the site's confirmation page, which posts the decision, so a mail
/// scanner prefetching a link decides nothing. The token travels in the fragment, which browsers never send, so no
/// request line or server log carries it. The signing key is derived from the JWT key for this purpose only.
/// </summary>
public sealed class AppointmentDecisionLinks(JwtSettings jwtSettings, SiteSettings siteSettings, TimeProvider clock)
{
    public const string PagePath = "sr/odluka-o-terminu";

    private readonly byte[] _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(jwtSettings.Key), Encoding.UTF8.GetBytes("appointment-decision"));

    public Uri LinkFor(Guid appointmentId, bool accepted, DateTimeOffset appointmentStart)
    {
        var token = new DecisionToken(appointmentId, accepted, appointmentStart).Sign(_key);
        return new Uri($"{siteSettings.Origin}/{PagePath}#{token}");
    }

    /// <summary>The decision a token carries, or null when it is forged, malformed or expired.</summary>
    public DecisionToken? Read(string token)
    {
        var decision = DecisionToken.Read(token, _key);
        return decision is not null && decision.IsValidAt(clock.GetUtcNow()) ? decision : null;
    }
}
