using System.Threading.RateLimiting;
using GMForce.Bricks.Configuration;
using Gmf.Marush.Care.Infrastructure.Injection.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>
/// Limits each client address with a fixed window per policy and answers 429 beyond it. Every entry of the RateLimits
/// section becomes a policy, so a new limited endpoint needs only its entry and an EnableRateLimiting attribute. IIS
/// hosts the API in process with no proxy in front of api routes, so the connection's address is the client's.
/// </summary>
internal static class RateLimitExtensions
{
    private const string Section = "RateLimits";

    extension(WebApplicationBuilder builder)
    {
        internal void AddRateLimits()
        {
            var limits = builder.Configuration.ResolveFrom<Dictionary<string, ClientRateLimit>>(Section);
            RequireUsable(limits);
            _ = builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                foreach (var (policy, limit) in limits)
                {
                    _ = options.AddPolicy(policy, context => PerClient(context, limit));
                }
            });
        }
    }

    /// <summary>
    /// An endpoint naming an unconfigured policy, or a limit the limiter would reject, would otherwise fail only on the
    /// first request to it. Startup fails instead, naming the policy.
    /// </summary>
    private static void RequireUsable(Dictionary<string, ClientRateLimit> limits)
    {
        var missing = PoliciesInUse().Where(policy => !limits.ContainsKey(policy))
            .Select(policy => $"'{policy}' is used by an endpoint but missing from the {Section} section");
        var unusable = limits.Where(entry => entry.Value.PermitLimit <= 0 || entry.Value.Window <= TimeSpan.Zero)
            .Select(entry => $"'{entry.Key}' needs a positive PermitLimit and Window");
        var problems = missing.Concat(unusable).ToList();
        if (problems.Count > 0)
        {
            throw new InvalidOperationException($"Rate limit policy {string.Join("; ", problems)}.");
        }
    }

    private static IEnumerable<string> PoliciesInUse() => typeof(RateLimitExtensions).Assembly.GetTypes()
        .Where(type => type.IsAssignableTo(typeof(ControllerBase)))
        .SelectMany(controller => controller.GetMethods().Cast<System.Reflection.MemberInfo>().Prepend(controller))
        .SelectMany(member => member.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true).Cast<EnableRateLimitingAttribute>())
        .Select(attribute => attribute.PolicyName)
        .OfType<string>()
        .Distinct(StringComparer.Ordinal);

    private static RateLimitPartition<string> PerClient(HttpContext context, ClientRateLimit limit) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limit.PermitLimit, Window = limit.Window, QueueLimit = 0 });
}
