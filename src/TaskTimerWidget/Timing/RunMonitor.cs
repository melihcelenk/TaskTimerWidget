using TaskTimerWidget.Settings;

namespace TaskTimerWidget.Timing
{
    /// <summary>
    /// Counts the running task's time from the clock and decides when it has to stop (TTW-18):
    /// <list type="bullet">
    /// <item>The time is the clock time that passed, not the number of timer ticks, so late or missed ticks lose
    /// nothing.</item>
    /// <item>When the PC goes to sleep the task stops (<see cref="OnSuspending"/>); if that notice is missed, a long
    /// pause between ticks means the same and the task stops at the last tick.</item>
    /// <item>With away pause on, the task stops after the set time without keyboard or mouse input and the time up to
    /// then is kept (S11 B), and it stops at once when the PC is locked (S13 A).</item>
    /// </list>
    /// </summary>
    public sealed class RunMonitor
    {
        /// <summary>A pause between ticks this long means the PC was asleep.</summary>
        public static readonly TimeSpan SleepGap = TimeSpan.FromSeconds(30);

        private readonly TimeProvider _time;
        private readonly IIdleClock _idle;
        private readonly Func<AppSettings> _settings;

        /// <summary>The instant up to which whole seconds were counted.</summary>
        private DateTimeOffset _countedUntil;

        private DateTimeOffset _lastTick;

        /// <summary>Creates the monitor.</summary>
        /// <param name="time">Clock.</param>
        /// <param name="idle">Time since the last keyboard or mouse input.</param>
        /// <param name="settings">Current settings.</param>
        public RunMonitor(TimeProvider time, IIdleClock idle, Func<AppSettings> settings)
        {
            _time = time;
            _idle = idle;
            _settings = settings;
        }

        /// <summary>Whether a task is being counted.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Starts counting a task.</summary>
        public void Start()
        {
            var now = _time.GetUtcNow();
            _countedUntil = now;
            _lastTick = now;
            IsRunning = true;
        }

        /// <summary>Stops counting and gives the whole seconds not counted yet.</summary>
        public long Stop()
        {
            if (!IsRunning)
            {
                return 0;
            }

            var seconds = CountUpTo(_time.GetUtcNow());
            IsRunning = false;
            return seconds;
        }

        /// <summary>Counts the time since the last tick and checks whether the task has to stop.</summary>
        public RunTick Tick()
        {
            if (!IsRunning)
            {
                return new RunTick(0, PauseReason.None);
            }

            var now = _time.GetUtcNow();
            if (now < _lastTick)
            {
                // The clock was set back; count on from the new time.
                _countedUntil = now;
                _lastTick = now;
                return new RunTick(0, PauseReason.None);
            }

            if (now - _lastTick > SleepGap)
            {
                IsRunning = false;
                return new RunTick(CountUpTo(_lastTick), PauseReason.Sleep);
            }

            _lastTick = now;
            var seconds = CountUpTo(now);
            var settings = _settings();
            if (settings.PauseWhenAway && _idle.IdleTime >= settings.AwayThreshold)
            {
                IsRunning = false;
                return new RunTick(seconds, PauseReason.Away);
            }

            return new RunTick(seconds, PauseReason.None);
        }

        /// <summary>The PC was locked: with away pause on, the task stops at once.</summary>
        public RunTick OnLocked() =>
            IsRunning && _settings().PauseWhenAway ? StopBecause(PauseReason.Locked) : new RunTick(0, PauseReason.None);

        /// <summary>The PC is going to sleep: the task always stops.</summary>
        public RunTick OnSuspending() =>
            IsRunning ? StopBecause(PauseReason.Sleep) : new RunTick(0, PauseReason.None);

        private RunTick StopBecause(PauseReason reason) => new(Stop(), reason);

        private long CountUpTo(DateTimeOffset instant)
        {
            var seconds = (long)Math.Floor((instant - _countedUntil).TotalSeconds);
            if (seconds <= 0)
            {
                return 0;
            }

            _countedUntil += TimeSpan.FromSeconds(seconds);
            return seconds;
        }
    }
}
