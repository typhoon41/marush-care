namespace Gmf.Marush.Care.Api.Tests.Hosting.Host;

/// <summary>Waits for work the API finishes in the background (events and emails sent after the commit).</summary>
public static class Polling
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(25);

    public static async Task<T> Until<T>(Func<T?> probe, string description) where T : class
    {
        ArgumentNullException.ThrowIfNull(probe);
        var started = TimeProvider.System.GetTimestamp();
        while (TimeProvider.System.GetElapsedTime(started) < Timeout)
        {
            if (probe() is { } found)
            {
                return found;
            }

            await Task.Delay(Interval, TestContext.CurrentContext.CancellationToken);
        }

        throw new TimeoutException($"Gave up after {Timeout.TotalSeconds} s waiting for {description}.");
    }
}
