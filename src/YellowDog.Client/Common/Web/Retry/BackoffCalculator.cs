using System;

namespace YellowDog.Client.Common.Web.Retry;

/// <summary>
/// AWS's "Full Jitter" exponential backoff: a uniformly random delay between 0 and
/// min(maxInterval, initialInterval * 2^attempt).
/// </summary>
internal static class BackoffCalculator
{
    public static TimeSpan NextDelay(int retriesAttempted, TimeSpan initialInterval, TimeSpan maxInterval, Random random)
    {
        if (initialInterval <= TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        double exponentialMillis = initialInterval.TotalMilliseconds * Math.Pow(2, retriesAttempted);
        double ceilingMillis = Math.Min(maxInterval.TotalMilliseconds, exponentialMillis);

        return TimeSpan.FromMilliseconds(random.NextDouble() * ceilingMillis);
    }
}
