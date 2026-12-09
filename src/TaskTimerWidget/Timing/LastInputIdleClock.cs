using System.Runtime.InteropServices;

namespace TaskTimerWidget.Timing
{
    /// <summary>
    /// Reads the idle time from Windows' <c>GetLastInputInfo</c>, which gives only the time of the last keyboard or
    /// mouse input in this session. No input is hooked or recorded; this is the way Microsoft recommends for detecting
    /// that the user is away.
    /// </summary>
    public sealed class LastInputIdleClock : IIdleClock
    {
        /// <inheritdoc />
        public TimeSpan IdleTime
        {
            get
            {
                var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
                return GetLastInputInfo(ref info)
                    ? IdleTimeBetween(unchecked((uint)Environment.TickCount), info.Time)
                    : TimeSpan.Zero;
            }
        }

        /// <summary>
        /// Time between two Windows tick counts (milliseconds since start-up), which wrap around after 49.7 days.
        /// </summary>
        public static TimeSpan IdleTimeBetween(uint nowTicks, uint lastInputTicks) =>
            TimeSpan.FromMilliseconds(unchecked(nowTicks - lastInputTicks));

        [StructLayout(LayoutKind.Sequential)]
        private struct LastInputInfo
        {
            public uint Size;
            public uint Time;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLastInputInfo(ref LastInputInfo info);
    }
}
