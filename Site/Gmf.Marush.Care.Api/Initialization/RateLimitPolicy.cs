namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>
/// The rate-limit policies endpoints name in EnableRateLimiting. Each one needs an entry of the same name in the
/// RateLimits section of appsettings.json; startup fails without it.
/// </summary>
internal static class RateLimitPolicy
{
    internal const string Login = "Login";
    internal const string Booking = "Booking";
    internal const string Decision = "Decision";
}
