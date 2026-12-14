namespace Gmf.Marush.Care.Api.Tests.Mail.Sources;

public static class MailAccountSource
{
    public static IEnumerable<TestFixtureData> Cases =>
    [
        Row(new MailAccountData("Gmail", string.Empty, "GoogleTokenProvider")),
        Row(new MailAccountData("Exchange Online", "7d3f3a51-1c4e-4b8e-9f2a-3b6c1d0e5a42", "MicrosoftEntraTokenProvider"))
    ];

    private static TestFixtureData Row(MailAccountData account) => new TestFixtureData(account).SetArgDisplayNames(account.Account);
}
