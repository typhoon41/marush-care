using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Gmf.Marush.Care.Infrastructure.Services.Decisions;
using Gmf.Marush.Care.Services;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Requests;

/// <summary>Decision tokens the API must refuse: expired, signed with another key, altered or not a token at all.</summary>
public sealed class DecisionTokens(MarushApiFactory factory)
{
    public const string Malformed = "not-a-decision-token";

    public string Expired(OwnerDecisionLinks links)
    {
        ArgumentNullException.ThrowIfNull(links);
        return TokenFrom(factory.Setting(JwtSetting.Key), links.AppointmentId, TimeProvider.System.GetUtcNow().AddMinutes(-1));
    }

    public static string SignedWithAnotherKey(OwnerDecisionLinks links)
    {
        ArgumentNullException.ThrowIfNull(links);
        return TokenFrom("another-signing-key-0000000000000000000000000000000000000000000", links.AppointmentId,
            TimeProvider.System.GetUtcNow().AddDays(30));
    }

    /// <summary>The reject payload under the accept signature: turning one answer into the other.</summary>
    public static string Swapped(OwnerDecisionLinks links)
    {
        ArgumentNullException.ThrowIfNull(links);
        return $"{links.RejectToken.Split('.')[0]}.{links.AcceptToken.Split('.')[1]}";
    }

    private static string TokenFrom(string key, Guid appointmentId, DateTimeOffset expiresAt)
    {
        var links = new AppointmentDecisionLinks(new JwtSettings { Key = key }, new SiteSettings(), TimeProvider.System);
        return OwnerDecisionLinks.TokenOf(links.LinkFor(appointmentId, true, expiresAt));
    }
}
