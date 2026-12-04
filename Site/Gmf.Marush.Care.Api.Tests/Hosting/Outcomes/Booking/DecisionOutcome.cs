using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>
/// What opening an owner decision link left behind: the answer, where it redirects, the appointment's status, and the
/// emails the client got because of it (with whether they mention an expected text, when one was given).
/// </summary>
public sealed record DecisionOutcome(
    HttpStatusCode Status,
    string? RedirectTo,
    Guid? AppointmentStatus,
    IReadOnlyList<string> NewClientEmailSubjects,
    bool? NewClientEmailsMention)
{
    public static DecisionOutcome Redirected(string page, Guid? appointmentStatus) => new(HttpStatusCode.Redirect, page, appointmentStatus, [], null);
}
