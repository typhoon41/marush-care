using System.Net;
using System.Text.RegularExpressions;
using System.Web;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>The accept and reject links of the owner's "new request" email: the confirmation page and the token each carries.</summary>
public sealed partial class OwnerDecisionLinks
{
    private OwnerDecisionLinks(Guid appointmentId, Uri accept, Uri reject)
    {
        AppointmentId = appointmentId;
        Accept = accept;
        Reject = reject;
    }

    public Guid AppointmentId { get; }

    public Uri Accept { get; }

    public Uri Reject { get; }

    public string AcceptToken => TokenOf(Accept);

    public string RejectToken => TokenOf(Reject);

    public static async Task<OwnerDecisionLinks> For(MarushApiFactory factory, Guid appointmentId)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var id = appointmentId.ToString();
        var email = await Polling.Until(() => factory.Emails.DeliveredTo(MarushApiFactory.OwnerAddress)
            .FirstOrDefault(message => message.Content.Contains(id, StringComparison.Ordinal)), $"the owner email for {id}");
        var links = DecisionLink().Matches(email.Content)
            .Select(match => new Uri(WebUtility.HtmlDecode(match.Groups["link"].Value)))
            .ToList();
        return new OwnerDecisionLinks(appointmentId, links[0], links[1]);
    }

    public static string TokenOf(Uri link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return HttpUtility.ParseQueryString(link.Query)["token"] ?? string.Empty;
    }

    [GeneratedRegex("href=\"(?<link>[^\"]*odluka-o-terminu[^\"]*)\"")]
    private static partial Regex DecisionLink();
}
