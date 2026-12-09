using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TaskTimerWidget.Models;
using TaskTimerWidget.Services;
using TaskTimerWidget.Helpers;
using TaskTimerWidget.Settings;
using TaskTimerWidget.Timing;
using Serilog;

namespace TaskTimerWidget.ViewModels
{
    /// <summary>
    /// Main ViewModel managing application state and task operations.
    /// Handles timer coordination and task management.
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        /// <summary>While a task runs it is saved this often; a stop, a shutdown or sleep saves at once.</summary>
        private const int SAVE_INTERVAL_SECONDS = 10;

        private readonly ITaskService _taskService;
        private readonly SettingsStore _settingsStore;
        private readonly RunMonitor _runMonitor;
        private int _secondsSinceSave;
        private TaskViewModel? _activeTask;
        private bool _isLoading;
        private string? _errorMessage;
        private DispatcherTimer? _timerUpdate;
        private TaskViewModel? _selectedTask;

        private ICommand? _addTaskCommand;
        private ICommand? _selectTaskCommand;

        public ObservableCollection<TaskViewModel> Tasks { get; }

        public TaskViewModel? ActiveTask
        {
            get => _activeTask;
            private set => SetProperty(ref _activeTask, value);
        }

        public TaskViewModel? SelectedTask
        {
            get => _selectedTask;
            set => SetProperty(ref _selectedTask, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ICommand AddTaskCommand =>
            _addTaskCommand ??= new RelayCommand<string>(async (taskName) =>
            {
                if (!string.IsNullOrWhiteSpace(taskName))
                {
                    await AddTaskAsync(taskName);
                }
            });

        public ICommand SelectTaskCommand =>
            _selectTaskCommand ??= new RelayCommand<TaskViewModel>(async (taskVm) =>
            {
                if (taskVm != null)
                {
                    await SelectTaskAsync(taskVm);
                }
            });

        /// <summary>The user's settings; change them through <see cref="SaveSettings"/>.</summary>
        public AppSettings Settings { get; }

        /// <summary>Raised when a task was paused without the user pausing it (away, locked, sleep).</summary>
        public event EventHandler<TaskViewModel>? TaskPausedAutomatically;

        public MainViewModel(ITaskService taskService, SettingsStore settingsStore)
        {
            _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            Settings = _settingsStore.Load();
            _runMonitor = new RunMonitor(TimeProvider.System, new LastInputIdleClock(), () => Settings);
            Tasks = new ObservableCollection<TaskViewModel>();

            // Initialize timer for updating UI
            InitializeTimer();
        }

        /// <summary>
        /// Initializes the ViewModel and loads existing tasks.
        /// </summary>
        public async Task InitializeAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;

                // Load tasks from service
                var tasks = await _taskService.GetAllTasksAsync();

                // Sort by Order property (ascending), then by CreatedAt for ties
                var sortedTasks = tasks.OrderBy(t => t.Order).ThenBy(t => t.CreatedAt);

                foreach (var task in sortedTasks)
                {
                    var viewModel = new TaskViewModel(task, _taskService);
                    viewModel.OnTaskDeleted += (sender, id) => OnTaskDeleted(id);
                    Tasks.Add(viewModel);
                }

                // Initial percentage update
                UpdateTaskPercentages();

                Log.Information($"Loaded {Tasks.Count} tasks into UI");
            }
            catch (Exception ex)
            {
                ErrorMessage = "Failed to load tasks";
                Log.Error(ex, "Error initializing MainViewModel");
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Adds a new task with the given name.
        /// </summary>
        private async Task AddTaskAsync(string taskName)
        {
            try
            {
                var newTask = await _taskService.CreateTaskAsync(taskName);

                // Set order to place at the end
                newTask.Order = Tasks.Count;
                await _taskService.UpdateTaskAsync(newTask);

                var viewModel = new TaskViewModel(newTask, _taskService);
                viewModel.OnTaskDeleted += (sender, id) => OnTaskDeleted(id);
                Tasks.Add(viewModel);

                // Update percentages with new task
                UpdateTaskPercentages();

                // Don't auto-select new task, let user click it
                Log.Information($"Task added: {newTask.Name}");
            }
            catch (Exception ex)
            {
                ErrorMessage = "Failed to add task";
                Log.Error(ex, "Error adding task");
            }
        }

        /// <summary>
        /// Selects a task and starts/pauses its timer appropriately.
        /// </summary>
        private Task SelectTaskAsync(TaskViewModel taskVm)
        {
            try
            {
                // If same task is clicked, toggle its active state (pause/resume)
                if (ActiveTask == taskVm)
                {
                    if (taskVm.IsRunning)
                    {
                        PauseRunningTask(taskVm, PauseReason.None);
                    }
                    else
                    {
                        StartTask(taskVm);
                    }
                }
                else
                {
                    // Different task is clicked: pause the previous active task
                    if (ActiveTask != null)
                    {
                        PauseRunningTask(ActiveTask, PauseReason.None);
                    }

                    SelectedTask = taskVm;
                    ActiveTask = taskVm;
                    StartTask(taskVm);
                }

                Log.Debug($"Task selected: {taskVm.Name}");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                ErrorMessage = "Failed to select task";
                Log.Error(ex, "Error selecting task");
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// Removes a task from the collection when it's deleted.
        /// </summary>
        private void OnTaskDeleted(Guid taskId)
        {
            var taskVm = Tasks.FirstOrDefault(t => t.Id == taskId);
            if (taskVm != null)
            {
                Tasks.Remove(taskVm);
                if (ActiveTask?.Id == taskId)
                {
                    ActiveTask = null;
                }
                Log.Information($"Task removed from UI: {taskId}");
            }
        }

        /// <summary>
        /// Initializes the UI update timer (1 second interval).
        /// </summary>
        private void InitializeTimer()
        {
            _timerUpdate = new DispatcherTimer();
            _timerUpdate.Interval = TimeSpan.FromSeconds(1);
            _timerUpdate.Tick += (sender, e) => UpdateActiveTaskTimer();
            _timerUpdate.Start();
        }

        /// <summary>
        /// Updates the active task's elapsed time display and recalculates percentages.
        /// </summary>
        private void UpdateActiveTaskTimer()
        {
            var active = ActiveTask;
            if (active?.IsRunning == true && !_runMonitor.IsRunning)
            {
                // Started by a path that does not go through StartTask.
                _runMonitor.Start();
            }
            else if (active?.IsRunning != true && _runMonitor.IsRunning)
            {
                _runMonitor.Stop();
            }

            if (active is not null && _runMonitor.IsRunning)
            {
                ApplyRunTick(active, _runMonitor.Tick());
            }

            // Recalculate and update percentages for all tasks
            UpdateTaskPercentages();
        }

        /// <summary>The PC was locked: with away pause on, the running task stops (S13 A).</summary>
        public void OnSessionLocked() => ApplyEventToActiveTask(_runMonitor.OnLocked());

        /// <summary>The PC is going to sleep: the running task stops and is saved.</summary>
        public void OnSystemSuspending() => ApplyEventToActiveTask(_runMonitor.OnSuspending());

        /// <summary>
        /// The app is closing or Windows is shutting down: the running task is paused and saved with every second
        /// counted, so nothing is lost and it is not left marked as running.
        /// </summary>
        public void PauseForExit()
        {
            if (ActiveTask?.IsRunning == true)
            {
                PauseRunningTask(ActiveTask, PauseReason.None);
                Log.Information("Paused {Task} because the app is closing", ActiveTask.Name);
            }
        }

        /// <summary>Saves the settings after the user changed <see cref="Settings"/>.</summary>
        public void SaveSettings()
        {
            try
            {
                _settingsStore.Save(Settings);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Error(ex, "Could not save the settings");
            }
        }

        private void StartTask(TaskViewModel task)
        {
            task.PauseNote = string.Empty;
            task.IsActive = true;
            task.IsRunning = true;
            _runMonitor.Start();
            _secondsSinceSave = 0;
        }

        /// <summary>Counts the seconds not counted yet and pauses the task; pausing saves it.</summary>
        private void PauseRunningTask(TaskViewModel task, PauseReason reason)
        {
            AddSeconds(task, _runMonitor.Stop());
            MarkPaused(task, reason);
        }

        private void ApplyEventToActiveTask(RunTick tick)
        {
            if (ActiveTask is not null)
            {
                ApplyRunTick(ActiveTask, tick);
            }
        }

        private void ApplyRunTick(TaskViewModel task, RunTick tick)
        {
            AddSeconds(task, tick.SecondsToAdd);
            if (tick.StoppedBecause != PauseReason.None)
            {
                MarkPaused(task, tick.StoppedBecause);
                Log.Information("Paused {Task}: {Reason}", task.Name, tick.StoppedBecause);
                TaskPausedAutomatically?.Invoke(this, task);
                return;
            }

            _secondsSinceSave += (int)tick.SecondsToAdd;
            if (_secondsSinceSave >= SAVE_INTERVAL_SECONDS)
            {
                _secondsSinceSave = 0;
                _ = _taskService.UpdateTaskAsync(task.GetModel());
            }
        }

        private static void AddSeconds(TaskViewModel task, long seconds)
        {
            if (seconds > 0)
            {
                task.UpdateElapsedDisplay(task.ElapsedSeconds + seconds);
            }
        }

        /// <summary>Marks the task paused; the running flag's change saves it.</summary>
        private static void MarkPaused(TaskViewModel task, PauseReason reason)
        {
            task.IsActive = false;
            task.IsRunning = false;
            task.PauseNote = PauseNotes.For(reason);
        }

        /// <summary>
        /// Calculates total elapsed time and updates percentage for each task.
        /// </summary>
        private void UpdateTaskPercentages()
        {
            long totalElapsedSeconds = Tasks.Sum(t => t.ElapsedSeconds);

            foreach (var task in Tasks)
            {
                task.SetTotalElapsedSeconds(totalElapsedSeconds);
            }
        }

        /// <summary>
        /// Sets a task's elapsed time to an absolute value and updates percentages.
        /// Used by the Change Time flyout for manual time adjustment.
        /// </summary>
        public void SetTaskElapsedTime(TaskViewModel taskVm, long totalSeconds)
        {
            taskVm.ElapsedSeconds = Math.Max(0, totalSeconds);
            UpdateTaskPercentages();
        }

        /// <summary>
        /// Updates the order of all tasks in the database based on their current position in the collection.
        /// Called after drag-and-drop reordering.
        /// </summary>
        public async Task UpdateTaskOrdersAsync()
        {
            try
            {
                for (int i = 0; i < Tasks.Count; i++)
                {
                    var task = Tasks[i];
                    var model = task.GetModel();

                    // Update order property
                    model.Order = i;
                    model.ModifiedAt = DateTime.UtcNow;

                    // Save to database
                    await _taskService.UpdateTaskAsync(model);
                }

                Log.Information("Task orders updated successfully");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error updating task orders");
            }
        }

        /// <summary>
        /// Cleanup method for disposal.
        /// </summary>
        public void Dispose()
        {
            PauseForExit();
            _timerUpdate?.Stop();
            _timerUpdate = null;
        }
    }
}
