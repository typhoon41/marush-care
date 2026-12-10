using Gmf.Net.Core.Common.Requests;

namespace Gmf.Marush.Care.Api.Models.Customers;

public class CustomerFilteredPagination : PaginatedRequest
{
    /// <summary>The client list asks for 20 and the client search for 8; anything above this is not a page.</summary>
    public const int MaximumPageSize = 100;

    public string Filter { get; set; } = string.Empty;
}
