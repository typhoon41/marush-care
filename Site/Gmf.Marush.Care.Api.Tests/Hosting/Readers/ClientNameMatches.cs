using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Readers;

/// <summary>POST api/customer/find-by-name, as the calendar entry dialog sends a typed name: the answer and the full names found.</summary>
public sealed record ClientNameMatches(HttpStatusCode Status, IReadOnlyList<string> FullNames)
{
    public static async Task<ClientNameMatches> For(MarushApiClient staff, string fullName)
    {
        ArgumentNullException.ThrowIfNull(staff);
        using var response = await staff.Post(ApiRoute.CustomersByName, new { FullName = fullName });
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return new(response.StatusCode, []);
        }

        var clients = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return new(response.StatusCode, [.. clients.EnumerateArray().Select(client => client.GetProperty("fullName").GetString() ?? string.Empty)]);
    }

    public static ClientNameMatches Found(params string[] fullNames) => new(HttpStatusCode.OK, fullNames);
}
