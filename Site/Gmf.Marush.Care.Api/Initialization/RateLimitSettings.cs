namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>
/// The per-address limits of the anonymous endpoints that cost the salon something: login (password guessing),
/// booking (two emails each) and the owner's decision links. The defaults apply unless the RateLimits section overrides them.
/// </summary>
internal sealed class RateLimitSettings
{
    public ClientRateLimit Login { get; set; } = new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) };

    public ClientRateLimit Booking { get; set; } = new() { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) };

    public ClientRateLimit Decision { get; set; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
}
