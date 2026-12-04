using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>The answers to entries placed one after another for one client, and how many appointments the client ends up with.</summary>
public sealed record PlacementSequence(IReadOnlyList<HttpStatusCode> Answers, int StoredAppointments);
