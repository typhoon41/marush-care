using System.Globalization;

namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>The salon's clock: a Belgrade wall-clock time and the UTC instant it is stored as, in round-trip text.</summary>
public static class BelgradeTime
{
    public static string Instant(DateOnly day, TimeOnly time)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");
        var utc = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), zone);
        return new DateTimeOffset(utc).ToString("O", CultureInfo.InvariantCulture);
    }
}
