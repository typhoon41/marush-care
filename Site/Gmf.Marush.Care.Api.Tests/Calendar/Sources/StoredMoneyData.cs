namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

/// <summary>An amount inside the money limits (or none) and the start of the half-hour entry that carries it.</summary>
public sealed record StoredMoneyData(decimal? Money, TimeOnly Start);
