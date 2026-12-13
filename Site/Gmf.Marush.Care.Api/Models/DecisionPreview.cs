using System.Globalization;
using Gmf.Marush.Care.Domain.Models;
using Gmf.Marush.Care.Infrastructure.Services.Decisions;

namespace Gmf.Marush.Care.Api.Models;

/// <summary>What the confirmation page shows before the owner confirms: the answer and the requested start, in Serbian.</summary>
public record DecisionPreview(bool Accepted, string Start)
{
    public static DecisionPreview Of(DecisionToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return new(token.Accepted, SalonTimeZone.WallClock(token.ExpiresAt).ToString("g", new CultureInfo("sr")));
    }
}
