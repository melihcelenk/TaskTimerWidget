namespace TaskTimerWidget.Timing
{
    /// <summary>Why a running task was paused without the user pausing it.</summary>
    public enum PauseReason
    {
        /// <summary>The task was not paused.</summary>
        None,

        /// <summary>No keyboard or mouse input for the time set in the settings.</summary>
        Away,

        /// <summary>The PC was locked while away pause was on.</summary>
        Locked,

        /// <summary>The PC went to sleep.</summary>
        Sleep,
    }

    /// <summary>What one step of a running task gives: the seconds to add and whether it stopped.</summary>
    /// <param name="SecondsToAdd">Whole seconds to add to the task.</param>
    /// <param name="StoppedBecause">Why the task stopped, or <see cref="PauseReason.None"/> when it keeps running.</param>
    public readonly record struct RunTick(long SecondsToAdd, PauseReason StoppedBecause);

    /// <summary>The note a task card shows after the task was paused for a <see cref="PauseReason"/> (S12 A).</summary>
    public static class PauseNotes
    {
        /// <summary>The note for <paramref name="reason"/>; empty for <see cref="PauseReason.None"/>.</summary>
        public static string For(PauseReason reason) => reason switch
        {
            PauseReason.None => string.Empty,
            PauseReason.Away => "Paused while you were away",
            PauseReason.Locked => "Paused when the PC was locked",
            PauseReason.Sleep => "Paused when the PC went to sleep",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "No note for this pause reason"),
        };
    }
}
