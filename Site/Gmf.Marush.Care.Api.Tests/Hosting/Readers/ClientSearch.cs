using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Readers;

/// <summary>POST api/customer/get-all with a name filter, as the calendar's client search sends it: the answer and each client's name and phone.</summary>
public sealed record ClientSearch(HttpStatusCode Status, IReadOnlyList<string> Clients)
{
    public static async Task<ClientSearch> For(MarushApiClient staff, string filter)
    {
        ArgumentNullException.ThrowIfNull(staff);
        using var response = await staff.Post(ApiRoute.AllCustomers, new ClientListQuery(1, 8, filter));
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return new(response.StatusCode, [.. page.GetProperty("items").EnumerateArray()
            .Select(client => $"{client.GetProperty("fullName").GetString()} {client.GetProperty("contactNumber").GetString()}")]);
    }
}
