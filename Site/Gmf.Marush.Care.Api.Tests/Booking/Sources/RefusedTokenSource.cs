namespace Gmf.Marush.Care.Api.Tests.Booking.Sources;

public static class RefusedTokenSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        new TestCaseData(new RefusedTokenData((tokens, links) => tokens.Expired(links))).SetArgDisplayNames("expired"),
        new TestCaseData(new RefusedTokenData((_, links) => DecisionTokens.SignedWithAnotherKey(links))).SetArgDisplayNames("another key"),
        new TestCaseData(new RefusedTokenData((_, links) => DecisionTokens.Swapped(links))).SetArgDisplayNames("swapped answer"),
        new TestCaseData(new RefusedTokenData((_, _) => DecisionTokens.Malformed)).SetArgDisplayNames("malformed")
    ];
}
