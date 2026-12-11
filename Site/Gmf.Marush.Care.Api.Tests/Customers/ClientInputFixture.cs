using System.Net;
using Gmf.Marush.Care.Api.Tests.Customers.Sources;

namespace Gmf.Marush.Care.Api.Tests.Customers;

/// <summary>What the client-card and client-list endpoints refuse with 400 instead of failing later.</summary>
public sealed class ClientInputFixture
{
    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [TestCaseSource(typeof(ClientCardSource), nameof(ClientCardSource.Cases))]
    public async Task RefuseInvalidCardBeforeSaving(ClientCardData card)
    {
        using var desk = await SalonDesk.SignIn(_factory);

        using var response = await desk.SendNewClient(card.Card);

        response.StatusCode.ShouldEqual(card.Expected);
    }

    [TestCaseSource(typeof(ClientListPageSource), nameof(ClientListPageSource.Cases))]
    public async Task AcceptPagesWithinLimits(ClientListPageData page)
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var status = await desk.ListClients(page.PageNumber, page.PageSize);

        status.ShouldEqual(page.Expected);
    }
}
