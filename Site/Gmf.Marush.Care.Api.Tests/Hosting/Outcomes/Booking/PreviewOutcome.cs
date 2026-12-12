using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Booking;

/// <summary>What opening a decision link's confirmation page showed, and the appointment's status afterwards.</summary>
public sealed record PreviewOutcome(HttpStatusCode Status, PreviewBody? Preview, Guid? AppointmentStatus);
