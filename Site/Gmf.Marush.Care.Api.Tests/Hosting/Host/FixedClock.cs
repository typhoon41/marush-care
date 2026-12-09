namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>A clock stopped at one instant, for rules that depend on what day it is.</summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
