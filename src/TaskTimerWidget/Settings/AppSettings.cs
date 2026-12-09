using Newtonsoft.Json;

namespace TaskTimerWidget.Settings
{
    /// <summary>The user's settings, kept in <c>settings.json</c>.</summary>
    public sealed class AppSettings
    {
        /// <summary>Minutes without input after which a task stops, until the user changes it (S13 A).</summary>
        public const int DefaultAwayMinutes = 5;

        /// <summary>Shortest away time the user can set.</summary>
        public const int MinimumAwayMinutes = 1;

        /// <summary>Longest away time the user can set.</summary>
        public const int MaximumAwayMinutes = 240;

        /// <summary>Whether a running task stops when the user is away; off until the user turns it on (S13 A).</summary>
        [JsonProperty("pauseWhenAway")]
        public bool PauseWhenAway { get; set; }

        /// <summary>Minutes without keyboard or mouse input after which a running task stops.</summary>
        [JsonProperty("awayMinutes")]
        public int AwayMinutes { get; set; } = DefaultAwayMinutes;

        /// <summary><see cref="AwayMinutes"/> kept within the allowed range.</summary>
        [JsonIgnore]
        public TimeSpan AwayThreshold =>
            TimeSpan.FromMinutes(Math.Clamp(AwayMinutes, MinimumAwayMinutes, MaximumAwayMinutes));
    }
}
