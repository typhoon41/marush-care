using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>
/// What confirming an owner decision left behind: the answer, the appointment's status, and the emails the client got
/// because of it (with whether they mention an expected text, when one was given).
/// </summary>
public sealed record DecisionOutcome(
    HttpStatusCode Status,
    Guid? AppointmentStatus,
    IReadOnlyList<string> NewClientEmailSubjects,
    bool? NewClientEmailsMention)
{
    public static DecisionOutcome Answered(HttpStatusCode status, Guid? appointmentStatus) => new(status, appointmentStatus, [], null);
}
