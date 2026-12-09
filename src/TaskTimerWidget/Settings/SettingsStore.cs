using Newtonsoft.Json;
using Serilog;
using TaskTimerWidget.Services;

namespace TaskTimerWidget.Settings
{
    /// <summary>Keeps <see cref="AppSettings"/> in <c>settings.json</c> next to the tasks.</summary>
    public sealed class SettingsStore
    {
        private readonly string _path;

        /// <summary>Keeps the settings in <paramref name="directory"/>.</summary>
        public SettingsStore(string directory)
        {
            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, "settings.json");
        }

        /// <summary>Reads the settings; a missing or unreadable file gives the defaults.</summary>
        public AppSettings Load()
        {
            if (!File.Exists(_path))
            {
                return new AppSettings();
            }

            try
            {
                return JsonConvert.DeserializeObject<AppSettings>(File.ReadAllText(_path)) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Log.Error(ex, "Could not read {Path}; using the default settings", _path);
                return new AppSettings();
            }
        }

        /// <summary>Writes the settings.</summary>
        public void Save(AppSettings settings)
        {
            AtomicFile.WriteAllText(_path, JsonConvert.SerializeObject(settings, Formatting.Indented));
            Log.Information("Settings saved: pause when away {PauseWhenAway}, after {AwayMinutes} min", settings.PauseWhenAway, settings.AwayMinutes);
        }
    }
}
