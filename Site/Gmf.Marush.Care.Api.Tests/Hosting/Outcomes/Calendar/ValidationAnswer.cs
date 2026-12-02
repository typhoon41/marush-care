using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Outcomes.Calendar;

/// <summary>A validation answer of the API: its status and the messages it gives for one field.</summary>
public sealed record ValidationAnswer(HttpStatusCode Status, IReadOnlyList<string?> Errors)
{
    public static async Task<ValidationAnswer> Read(HttpResponseMessage response, string field)
    {
        ArgumentNullException.ThrowIfNull(response);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CurrentContext.CancellationToken);
        return new(response.StatusCode, [.. body.GetProperty("errors").GetProperty(field).EnumerateArray().Select(error => error.GetString())]);
    }

    public static ValidationAnswer Rejected(params IReadOnlyList<string> messages) => new(HttpStatusCode.BadRequest, messages);
}
