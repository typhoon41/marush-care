using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Readers;

/// <summary>GET api/customer/{id} as a staff member reads it: the answer, the medical fields, the first email and the visit dates.</summary>
public sealed record ClientRecord(HttpStatusCode Status, string? Diagnosis, string? Allergies, string? Email, IReadOnlyList<string?> VisitDates)
{
    public static async Task<ClientRecord> Load(MarushApiClient staff, Guid client)
    {
        ArgumentNullException.ThrowIfNull(staff);
        using var response = await staff.Get(ApiRoute.CustomerById(client));
        var record = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return new(response.StatusCode, record.GetProperty("diagnosis").GetString(), record.GetProperty("allergies").GetString(),
            record.GetProperty("emails")[0].GetString(),
            [.. record.GetProperty("appointments").EnumerateArray().Select(visit => visit.GetProperty("date").GetString())]);
    }
}
