using System;

using YellowDog.Client.Common.Web.Retry;

namespace YellowDog.Client.Tests.Common.Web.Retry;

public class BackoffCalculatorTests
{
    [Fact]
    public void NextDelay_IsZero_WhenInitialIntervalIsZero()
    {
        TimeSpan delay = BackoffCalculator.NextDelay(0, TimeSpan.Zero, TimeSpan.FromMinutes(1), new Random());

        Assert.Equal(TimeSpan.Zero, delay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(10)]
    public void NextDelay_NeverExceedsMinOfMaxIntervalAndExponentialGrowth(int retriesAttempted)
    {
        TimeSpan initialInterval = TimeSpan.FromSeconds(10);
        TimeSpan maxInterval = TimeSpan.FromMinutes(1);

        double expectedCeilingMillis = Math.Min(
                maxInterval.TotalMilliseconds,
                initialInterval.TotalMilliseconds * Math.Pow(2, retriesAttempted));

        for (int i = 0; i < 50; i++)
        {
            TimeSpan delay = BackoffCalculator.NextDelay(retriesAttempted, initialInterval, maxInterval, new Random());

            Assert.True(delay >= TimeSpan.Zero);
            Assert.True(delay.TotalMilliseconds <= expectedCeilingMillis);
        }
    }

    [Fact]
    public void NextDelay_IsCappedByMaxInterval_OnceExponentialGrowthExceedsIt()
    {
        TimeSpan initialInterval = TimeSpan.FromSeconds(10);
        TimeSpan maxInterval = TimeSpan.FromSeconds(15);

        for (int i = 0; i < 50; i++)
        {
            TimeSpan delay = BackoffCalculator.NextDelay(5, initialInterval, maxInterval, new Random());

            Assert.True(delay <= maxInterval);
        }
    }
}
