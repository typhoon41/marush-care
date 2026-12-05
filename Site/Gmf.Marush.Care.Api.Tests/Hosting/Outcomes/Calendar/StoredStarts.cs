namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>The stored start of an online request and of a calendar entry, as round-trip text, so the offset is compared too.</summary>
public sealed record StoredStarts(string? Request, string? Entry);
