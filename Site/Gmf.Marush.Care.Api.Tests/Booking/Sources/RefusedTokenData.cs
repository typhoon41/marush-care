namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

/// <summary>A decision token the API must refuse, built from the request's real links.</summary>
public sealed record RefusedTokenData(Func<DecisionTokens, OwnerDecisionLinks, string> Token);
