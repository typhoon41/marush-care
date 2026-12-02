namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>A new client with one calendar entry placed for them, and the ids the API stored for it.</summary>
public sealed record ScheduledVisit(Guid ClientId, Guid AppointmentId, Guid EntryId, CalendarEntryBody Entry);
