using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>What deleting a calendar entry left behind: the answer, whether its appointment and entries remain, and the client's new emails.</summary>
public sealed record DeletedEntry(HttpStatusCode Status, bool AppointmentRemains, int EntriesRemaining, int NewClientEmails)
{
    public static DeletedEntry Silently() => new(HttpStatusCode.NoContent, false, 0, 0);
}
