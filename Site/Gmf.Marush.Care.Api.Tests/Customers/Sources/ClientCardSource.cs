using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Customers.Sources;

/// <remarks>EF InMemory has no column lengths, so an oversized email is stored there; only the validator can refuse it.</remarks>
public static class ClientCardSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new ClientCardData(Case: "valid card", Card: new CustomerCardBody(), Expected: HttpStatusCode.Created)),
        Row(new ClientCardData(Case: "no email", Card: new CustomerCardBody { Emails = [] }, Expected: HttpStatusCode.Created)),
        Row(new ClientCardData(Case: "blank name", Card: new CustomerCardBody { Name = "   " }, Expected: HttpStatusCode.BadRequest)),
        Row(new ClientCardData(Case: "blank surname", Card: new CustomerCardBody { Surname = "   " }, Expected: HttpStatusCode.BadRequest)),
        Row(new ClientCardData(Case: "email of 100 characters", Card: CardWithEmailOf(100), Expected: HttpStatusCode.Created)),
        Row(new ClientCardData(Case: "email of 101 characters", Card: CardWithEmailOf(101), Expected: HttpStatusCode.BadRequest))
    ];

    private static TestCaseData Row(ClientCardData data) => new TestCaseData(data).SetArgDisplayNames(data.Case);

    private static CustomerCardBody CardWithEmailOf(int length)
    {
        const string domain = "@marush.test";
        var unique = Guid.NewGuid().ToString("N");
        return new CustomerCardBody { Emails = [unique + new string('a', length - unique.Length - domain.Length) + domain] };
    }
}
