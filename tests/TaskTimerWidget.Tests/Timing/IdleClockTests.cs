using TaskTimerWidget.Timing;

namespace TaskTimerWidget.Tests.Timing;

/// <summary>The idle time is the distance between two Windows tick counts, which wrap after 49.7 days.</summary>
public sealed class IdleClockTests
{
    [Fact]
    public void IdleTimeBetween_SubtractsTheLastInputFromNow()
    {
        Assert.Equal(TimeSpan.FromSeconds(90), LastInputIdleClock.IdleTimeBetween(nowTicks: 100_000, lastInputTicks: 10_000));
    }

    [Fact]
    public void IdleTimeBetween_WhenTheTickCountWrapped_StillGivesTheShortDistance()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), LastInputIdleClock.IdleTimeBetween(nowTicks: 1_000, lastInputTicks: uint.MaxValue - 1_999));
    }
}
