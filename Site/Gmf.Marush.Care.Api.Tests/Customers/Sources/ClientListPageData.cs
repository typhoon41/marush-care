using System.Net;

namespace Gmf.Marush.Care.Api.Tests.Customers.Sources;

/// <summary>A requested client-list page and the answer api/customer/get-all gives for it.</summary>
public sealed record ClientListPageData(int PageNumber, int PageSize, HttpStatusCode Expected);
