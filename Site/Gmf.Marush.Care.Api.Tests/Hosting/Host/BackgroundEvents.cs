namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>The background queue the API publishes domain events through after a commit.</summary>
public sealed class BackgroundEvents(MarushApiFactory factory)
{
    /// <summary>Publishes a login through the same queue and waits for it, so every event queued before it was handled.</summary>
    public async Task Drain()
    {
        var account = await StaffAccount.Register(factory);
        using var marker = factory.CreateApiClient();
        _ = await account.SignIn(marker);
        _ = await factory.PublishedEvents.WaitForLoginOf(account.Username);
    }
}
