namespace Gmf.Marush.Care.Api.Tests.CodeBooks;

/// <summary>Times of the salon day that tests place entries and bookings at.</summary>
public static class SalonHours
{
    public static TimeOnly Eleven => new(11, 0);

    public static TimeOnly Noon => new(12, 0);

    public static TimeOnly OneHourAfterNoon => new(13, 0);

    /// <summary>A time given in hours, where a half hour is .5 (14.5 is 14:30).</summary>
    public static TimeOnly At(double hours) => TimeOnly.FromTimeSpan(TimeSpan.FromHours(hours));
}
