using System.Globalization;
using Gmf.Marush.Care.Domain.Models;

namespace Gmf.Marush.Care.Api.Tests.Hosting.Readers;

/// <summary>An appointment time as the database holds it, in round-trip text so the offset is compared too.</summary>
public static class StoredTime
{
    public static string Text(DateTimeOffset stored) => stored.ToString("O", CultureInfo.InvariantCulture);

    /// <summary>The stored text of a salon wall-clock time, converted by the domain's own time zone.</summary>
    public static string Of(DateOnly day, TimeOnly time) => Text(SalonTimeZone.Instant(day, time));
}
