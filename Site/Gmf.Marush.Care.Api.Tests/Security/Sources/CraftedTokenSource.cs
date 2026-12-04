using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Security.Sources;

/// <summary>The default clock skew is 5 minutes, so the expired token expired 10 minutes ago.</summary>
public static class CraftedTokenSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new CraftedTokenData(Variation: "configured settings", Key: null, Issuer: null, Audience: null, ExpiresInMinutes: 5, Expected: HttpStatusCode.OK)),
        Row(new CraftedTokenData(Variation: "another signing key", Key: "another-fake-signing-key-0000000000000000000000000000000000000",
            Issuer: null, Audience: null, ExpiresInMinutes: 5, Expected: HttpStatusCode.Unauthorized)),
        Row(new CraftedTokenData(Variation: "another issuer", Key: null, Issuer: "https://other-issuer.marush.test", Audience: null,
            ExpiresInMinutes: 5, Expected: HttpStatusCode.Unauthorized)),
        Row(new CraftedTokenData(Variation: "another audience", Key: null, Issuer: null, Audience: "https://other-audience.marush.test",
            ExpiresInMinutes: 5, Expected: HttpStatusCode.Unauthorized)),
        Row(new CraftedTokenData(Variation: "expired", Key: null, Issuer: null, Audience: null, ExpiresInMinutes: -10, Expected: HttpStatusCode.Unauthorized))
    ];

    private static TestCaseData Row(CraftedTokenData data) => new TestCaseData(data).SetArgDisplayNames(data.Variation);
}
