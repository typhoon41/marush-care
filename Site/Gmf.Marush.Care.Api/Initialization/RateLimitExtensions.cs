using System.Threading.RateLimiting;

namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>
/// Limits each client address with a fixed window per policy and answers 429 beyond it. IIS hosts the API in process
/// with no proxy in front of api routes, so the connection's address is the client's.
/// </summary>
internal static class RateLimitExtensions
{
    internal const string Login = "login";
    internal const string Booking = "booking";
    internal const string Decision = "decision";

    internal static void AddRateLimits(this WebApplicationBuilder builder)
    {
        var limits = builder.Configuration.GetSection("RateLimits").Get<RateLimitSettings>() ?? new RateLimitSettings();
        _ = builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            _ = options.AddPolicy(Login, context => PerClient(context, limits.Login));
            _ = options.AddPolicy(Booking, context => PerClient(context, limits.Booking));
            _ = options.AddPolicy(Decision, context => PerClient(context, limits.Decision));
        });
    }

    private static RateLimitPartition<string> PerClient(HttpContext context, ClientRateLimit limit) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit.PermitLimit, Window = limit.Window, QueueLimit = 0 });
}
