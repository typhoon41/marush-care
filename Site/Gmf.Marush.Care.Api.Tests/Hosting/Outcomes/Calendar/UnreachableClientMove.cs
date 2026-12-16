namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>Moving the entry of a client without email: whether the calendar says the client can be emailed, and what the move announced.</summary>
public sealed record UnreachableClientMove(bool ClientHasEmail, RescheduleOutcome Move);
