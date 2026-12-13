namespace Gmf.Marush.Care.Infrastructure.Injection.Configuration;

/// <summary>How many requests one client address may send to an endpoint within a fixed window (an entry of RateLimits).</summary>
public sealed class ClientRateLimit
{
    public int PermitLimit { get; set; }

    public TimeSpan Window { get; set; }
}
