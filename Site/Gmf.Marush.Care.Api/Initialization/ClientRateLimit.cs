namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>How many requests one client address may send to an endpoint within a fixed window.</summary>
internal sealed class ClientRateLimit
{
    public int PermitLimit { get; set; }

    public TimeSpan Window { get; set; }
}
