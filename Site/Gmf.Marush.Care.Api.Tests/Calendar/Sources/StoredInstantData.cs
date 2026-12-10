namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

/// <summary>A day an entry starts at 14:00 Belgrade time, and the UTC instant stored for it, written out.</summary>
public sealed record StoredInstantData(DateOnly Day, string ExpectedStart);
