namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

/// <summary>An entry time outside the admin grid, the field the validator flags and every message it gives, in rule order.</summary>
public sealed record OffGridTimeData(TimeOnly Start, TimeOnly End, string Field, IReadOnlyList<string> Messages);
