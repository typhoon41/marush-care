namespace Gmf.Marush.Care.Api.Validation;

/// <summary>The start times the booking form offers: quarter hours from 12:00 to 20:00.</summary>
public static class OnlineBookingHours
{
    public static readonly TimeOnly FirstStart = new(12, 0);
    public static readonly TimeOnly LastStart = new(20, 0);
    private const int StepInMinutes = 15;

    public static bool Offers(TimeOnly time) =>
        time >= FirstStart && time <= LastStart && time.Minute % StepInMinutes == 0;
}
