using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>
/// What editing a calendar entry told the client: the answer, the AppointmentRescheduled events it published, the
/// subjects of the client's new emails and whether they show both the old and the new time (when those were given).
/// </summary>
public sealed record RescheduleOutcome(HttpStatusCode Status, int RescheduledEvents, IReadOnlyList<string> ClientEmailSubjects, bool? ShowsOldAndNewTime)
{
    public static RescheduleOutcome Unannounced() => new(HttpStatusCode.NoContent, 0, [], null);
}
