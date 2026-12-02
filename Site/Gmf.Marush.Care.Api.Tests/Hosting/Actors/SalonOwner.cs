namespace Gmf.Marush.Care.Api.Tests.Hosting.Actors;

/// <summary>The salon owner answering online requests through the anonymous decision links of the "new request" email.</summary>
public sealed class SalonOwner(MarushApiFactory factory)
{
    public async Task<OwnerDecisionLinks> LinksFor(Guid appointmentId) => await OwnerDecisionLinks.For(factory, appointmentId);

    public async Task<HttpResponseMessage> Open(string route)
    {
        using var owner = factory.CreateApiClient();
        return await owner.Get(route);
    }

    public async Task Reject(Guid appointmentId)
    {
        using var decision = await Open(ApiRoute.Decision(appointmentId, false, "x"));
    }
}
