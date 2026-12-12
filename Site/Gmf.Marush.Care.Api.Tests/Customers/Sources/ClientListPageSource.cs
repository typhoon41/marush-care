using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Customers.Sources;

public static class ClientListPageSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new ClientListPageData(PageNumber: 1, PageSize: 20, Expected: HttpStatusCode.OK)),
        Row(new ClientListPageData(PageNumber: 1, PageSize: 100, Expected: HttpStatusCode.OK)),
        Row(new ClientListPageData(PageNumber: 0, PageSize: 20, Expected: HttpStatusCode.BadRequest)),
        Row(new ClientListPageData(PageNumber: -1, PageSize: 20, Expected: HttpStatusCode.BadRequest)),
        Row(new ClientListPageData(PageNumber: 1, PageSize: 0, Expected: HttpStatusCode.BadRequest)),
        Row(new ClientListPageData(PageNumber: 1, PageSize: 101, Expected: HttpStatusCode.BadRequest))
    ];

    private static TestCaseData Row(ClientListPageData data) =>
        new TestCaseData(data).SetArgDisplayNames($"page {data.PageNumber}, size {data.PageSize}");
}
