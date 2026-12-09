using Newtonsoft.Json;
using TaskTimerWidget.Models;
using Serilog;

namespace TaskTimerWidget.Services
{
    /// <summary>
    /// Implementation of storage service using local JSON files.
    /// </summary>
    public class StorageService : IStorageService
    {
        private readonly string _storageDirectory;
        private readonly string _tasksFilePath;
        private readonly object _lockObject = new();
        private bool _savingBlocked;

        /// <summary>Folder the app keeps its data in.</summary>
        public static string DefaultDirectory { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TaskTimerWidget",
            "Data");

        /// <summary>Keeps the tasks in <c>tasks.json</c> in <paramref name="storageDirectory"/>.</summary>
        public StorageService(string storageDirectory)
        {
            _storageDirectory = storageDirectory;

            _tasksFilePath = Path.Combine(_storageDirectory, "tasks.json");

            // Ensure directory exists
            EnsureStorageDirectoryExists();
        }

        public System.Threading.Tasks.Task<IEnumerable<TaskItem>> LoadTasksAsync()
        {
            lock (_lockObject)
            {
                if (TryRead(_tasksFilePath, out var tasks))
                {
                    Log.Information($"Loaded {tasks.Count} tasks from {_tasksFilePath}");
                    return Task.FromResult(tasks.AsEnumerable());
                }

                var backupPath = AtomicFile.BackupPathOf(_tasksFilePath);
                if (TryRead(backupPath, out tasks))
                {
                    Log.Warning($"{_tasksFilePath} could not be read; loaded {tasks.Count} tasks from the backup");
                    return Task.FromResult(tasks.AsEnumerable());
                }

                if (File.Exists(_tasksFilePath))
                {
                    KeepUnreadableFileAside();
                }
                else
                {
                    Log.Information("No existing tasks file found, returning empty collection");
                }

                return Task.FromResult(Enumerable.Empty<TaskItem>());
            }
        }

        public System.Threading.Tasks.Task SaveTasksAsync(IEnumerable<TaskItem> tasks)
        {
            try
            {
                lock (_lockObject)
                {
                    if (_savingBlocked)
                    {
                        Log.Error($"Not saving: {_tasksFilePath} could not be read or moved aside, and saving would overwrite it");
                        return Task.CompletedTask;
                    }

                    var list = tasks.ToList();
                    AtomicFile.WriteAllText(_tasksFilePath, JsonConvert.SerializeObject(list, Formatting.Indented));
                    Log.Debug($"Saved {list.Count} tasks to {_tasksFilePath}");
                }
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error saving tasks to storage");
                throw;
            }
        }

        /// <summary>
        /// Reads a task file. A missing, empty, cut-off or otherwise unreadable file gives <see langword="false"/>.
        /// </summary>
        private static bool TryRead(string path, out List<TaskItem> tasks)
        {
            tasks = [];
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                var json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    Log.Warning($"{path} is empty");
                    return false;
                }

                var read = JsonConvert.DeserializeObject<List<TaskItem>>(json);
                if (read is null)
                {
                    return false;
                }

                tasks = read;
                return true;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Log.Error(ex, $"Could not read {path}");
                return false;
            }
        }

        /// <summary>
        /// Renames a task file that neither it nor its backup could be read, so that the next save does not overwrite
        /// the tasks in it. When it cannot be renamed either, saving is stopped for this run.
        /// </summary>
        private void KeepUnreadableFileAside()
        {
            var asidePath = Path.Combine(_storageDirectory, $"tasks.unreadable-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            try
            {
                File.Move(_tasksFilePath, asidePath);
                Log.Error($"{_tasksFilePath} could not be read; kept it as {asidePath} and started with no tasks");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _savingBlocked = true;
                Log.Error(ex, $"{_tasksFilePath} could not be read or moved aside; saving is stopped so it is not overwritten");
            }
        }

        public System.Threading.Tasks.Task ClearAsync()
        {
            try
            {
                lock (_lockObject)
                {
                    if (File.Exists(_tasksFilePath))
                    {
                        File.Delete(_tasksFilePath);
                        Log.Information("Tasks storage cleared");
                    }
                }
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error clearing tasks storage");
                throw;
            }
        }

        /// <summary>
        /// Ensures the storage directory exists.
        /// </summary>
        private void EnsureStorageDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_storageDirectory))
                {
                    Directory.CreateDirectory(_storageDirectory);
                    Log.Information($"Created storage directory: {_storageDirectory}");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error creating storage directory: {_storageDirectory}");
                throw;
            }
        }
    }
}
