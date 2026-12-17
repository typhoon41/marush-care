using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Customers;

/// <summary>The exact full-name lookup the calendar entry dialog runs when the client field is left (api/customer/find-by-name).</summary>
/// <remarks>EF InMemory has no collation; ignoring case rests on SQL Server's, as the client search does.</remarks>
public sealed class ClientNameLookupFixture
{
    private readonly MarushApiFactory _factory = new();

    [OneTimeTearDown]
    public void DisposeHost() => _factory.Dispose();

    [Test]
    public async Task FindOnlyExactFullName()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        _ = await desk.NewClient(CardFor(ClientName.Jana));
        _ = await desk.NewClient(CardFor(ClientName.Janaina));

        var matches = await ClientNameMatches.For(desk.Staff, ClientName.Jana.FullName);

        matches.ShouldEqual(ClientNameMatches.Found(ClientName.Jana.FullName));
    }

    [Test]
    public async Task FindNothingForPartialName()
    {
        using var desk = await SalonDesk.SignIn(_factory);
        _ = await desk.NewClient(CardFor(ClientName.Janaina));

        var matches = await ClientNameMatches.For(desk.Staff, ClientName.Janaina.Name);

        matches.ShouldEqual(ClientNameMatches.Found());
    }

    [Test]
    public async Task RejectBlankName()
    {
        using var desk = await SalonDesk.SignIn(_factory);

        var matches = await ClientNameMatches.For(desk.Staff, "  ");

        matches.ShouldEqual(new ClientNameMatches(HttpStatusCode.BadRequest, []));
    }

    private static CustomerCardBody CardFor(PersonName person) => new() { Name = person.Name, Surname = person.Surname };
}
