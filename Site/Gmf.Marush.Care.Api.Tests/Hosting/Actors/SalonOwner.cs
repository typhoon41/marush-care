namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>
/// The salon owner answering online requests: a decision link opens the confirmation page, which previews the token
/// and posts it once the owner confirms.
/// </summary>
public sealed class SalonOwner(MarushApiFactory factory)
{
    public async Task<OwnerDecisionLinks> LinksFor(Guid appointmentId) => await OwnerDecisionLinks.For(factory, appointmentId);

    public async Task<HttpResponseMessage> Preview(string token)
    {
        using var page = factory.CreateApiClient();
        return await page.Post(ApiRoute.DecisionPreview, new DecisionBody(token));
    }

    public async Task<HttpResponseMessage> Confirm(string token)
    {
        using var page = factory.CreateApiClient();
        return await page.Post(ApiRoute.Decision, new DecisionBody(token));
    }

    public async Task Reject(Guid appointmentId)
    {
        var links = await LinksFor(appointmentId);
        using var decision = await Confirm(links.RejectToken);
    }
}
