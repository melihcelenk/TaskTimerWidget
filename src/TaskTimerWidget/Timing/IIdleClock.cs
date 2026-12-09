namespace TaskTimerWidget.Timing
{
    /// <summary>How long the user has not used the keyboard or the mouse.</summary>
    public interface IIdleClock
    {
        /// <summary>Time since the last keyboard or mouse input in this session.</summary>
        TimeSpan IdleTime { get; }
    }
}
