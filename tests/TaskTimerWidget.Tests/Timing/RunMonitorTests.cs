using TaskTimerWidget.Settings;
using TaskTimerWidget.Timing;

namespace TaskTimerWidget.Tests.Timing;

/// <summary>
/// TTW-18: time is counted from the clock, a task stops when the PC sleeps, and - when the setting is on - when the
/// user is away or locks the PC (S11 B, S12 A, S13 A).
/// </summary>
public sealed class RunMonitorTests
{
    private readonly FakeTime _time = new();
    private readonly FakeIdleClock _idle = new();
    private readonly AppSettings _settings = new();

    private RunMonitor NewMonitor() => new(_time, _idle, () => _settings);

    private RunMonitor Started()
    {
        var monitor = NewMonitor();
        monitor.Start();
        return monitor;
    }

    [Fact]
    public void Tick_CountsTheSecondsThatPassedOnTheClock_NotTheNumberOfTicks()
    {
        var monitor = Started();

        _time.Advance(TimeSpan.FromSeconds(3.5));
        var first = monitor.Tick();
        _time.Advance(TimeSpan.FromSeconds(0.6));
        var second = monitor.Tick();

        Assert.Equal(3, first.SecondsToAdd);
        Assert.Equal(1, second.SecondsToAdd);
        Assert.Equal(PauseReason.None, second.StoppedBecause);
        Assert.True(monitor.IsRunning);
    }

    [Fact]
    public void Tick_AfterTheTicksStoppedForLong_StopsAtTheLastTickBecauseThePcSlept()
    {
        var monitor = Started();
        _time.Advance(TimeSpan.FromSeconds(2));
        monitor.Tick();

        _time.Advance(TimeSpan.FromMinutes(40));
        var afterSleep = monitor.Tick();

        Assert.Equal(0, afterSleep.SecondsToAdd);
        Assert.Equal(PauseReason.Sleep, afterSleep.StoppedBecause);
        Assert.False(monitor.IsRunning);
    }

    [Fact]
    public void Tick_WhenTheClockIsSetBack_CountsNothing()
    {
        var monitor = Started();

        _time.Advance(TimeSpan.FromMinutes(-10));

        Assert.Equal(new RunTick(0, PauseReason.None), monitor.Tick());
        Assert.True(monitor.IsRunning);
    }

    [Fact]
    public void Tick_WhenAwayPauseIsOnAndInputStoppedForTheThreshold_StopsAndKeepsTheTimeUpToNow()
    {
        _settings.PauseWhenAway = true;
        _settings.AwayMinutes = 5;
        var monitor = Started();

        _time.Advance(TimeSpan.FromSeconds(2));
        _idle.IdleTime = TimeSpan.FromMinutes(5);
        var tick = monitor.Tick();

        Assert.Equal(new RunTick(2, PauseReason.Away), tick);
        Assert.False(monitor.IsRunning);
    }

    [Fact]
    public void Tick_WhenInputStoppedForLessThanTheThreshold_KeepsCounting()
    {
        _settings.PauseWhenAway = true;
        _settings.AwayMinutes = 5;
        var monitor = Started();

        _time.Advance(TimeSpan.FromSeconds(1));
        _idle.IdleTime = TimeSpan.FromMinutes(4.9);

        Assert.Equal(new RunTick(1, PauseReason.None), monitor.Tick());
    }

    [Fact]
    public void Tick_WhenAwayPauseIsOff_KeepsCountingWhileNobodyTypes()
    {
        var monitor = Started();

        _time.Advance(TimeSpan.FromSeconds(1));
        _idle.IdleTime = TimeSpan.FromHours(1);

        Assert.Equal(new RunTick(1, PauseReason.None), monitor.Tick());
    }

    [Fact]
    public void IdleTime_IsOnlyReadWhileATaskRunsAndAwayPauseIsOn()
    {
        var monitor = NewMonitor();
        _time.Advance(TimeSpan.FromSeconds(1));
        monitor.Tick();
        monitor.Start();
        _time.Advance(TimeSpan.FromSeconds(1));
        monitor.Tick();

        Assert.Equal(0, _idle.Reads);
    }

    [Fact]
    public void OnLocked_WhenAwayPauseIsOn_StopsAtOnce()
    {
        _settings.PauseWhenAway = true;
        var monitor = Started();
        _time.Advance(TimeSpan.FromSeconds(3));

        Assert.Equal(new RunTick(3, PauseReason.Locked), monitor.OnLocked());
        Assert.False(monitor.IsRunning);
    }

    [Fact]
    public void OnLocked_WhenAwayPauseIsOff_KeepsRunning()
    {
        var monitor = Started();
        _time.Advance(TimeSpan.FromSeconds(3));

        Assert.Equal(new RunTick(0, PauseReason.None), monitor.OnLocked());
        Assert.True(monitor.IsRunning);
    }

    [Fact]
    public void OnSuspending_StopsEvenWhenAwayPauseIsOff()
    {
        var monitor = Started();
        _time.Advance(TimeSpan.FromSeconds(4));

        Assert.Equal(new RunTick(4, PauseReason.Sleep), monitor.OnSuspending());
        Assert.False(monitor.IsRunning);
    }

    [Fact]
    public void Stop_ReturnsTheWholeSecondsSinceTheLastTick()
    {
        var monitor = Started();
        _time.Advance(TimeSpan.FromSeconds(1.2));
        monitor.Tick();
        _time.Advance(TimeSpan.FromSeconds(2.9));

        Assert.Equal(3, monitor.Stop());
        Assert.False(monitor.IsRunning);
    }

    [Fact]
    public void Events_WhenNotRunning_CountNothingAndStopNothing()
    {
        var monitor = NewMonitor();
        _settings.PauseWhenAway = true;
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(new RunTick(0, PauseReason.None), monitor.Tick());
        Assert.Equal(new RunTick(0, PauseReason.None), monitor.OnLocked());
        Assert.Equal(new RunTick(0, PauseReason.None), monitor.OnSuspending());
        Assert.Equal(0, monitor.Stop());
    }

    [Fact]
    public void EveryPauseReason_HasANoteForTheTaskCard()
    {
        foreach (var reason in Enum.GetValues<PauseReason>())
        {
            var note = PauseNotes.For(reason);
            Assert.Equal(reason == PauseReason.None, string.IsNullOrEmpty(note));
        }
    }

    private sealed class FakeIdleClock : IIdleClock
    {
        private TimeSpan _idleTime;

        public int Reads { get; private set; }

        public TimeSpan IdleTime
        {
            get
            {
                Reads++;
                return _idleTime;
            }
            set => _idleTime = value;
        }
    }
}
