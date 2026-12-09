using TaskTimerWidget.Models;
using TaskTimerWidget.Services;
using TaskTimerWidget.Helpers;
using System.Windows.Input;

namespace TaskTimerWidget.ViewModels
{
    /// <summary>
    /// ViewModel for individual task representation and management.
    /// </summary>
    public class TaskViewModel : ViewModelBase
    {
        private readonly ITaskService _taskService;
        private TaskItem _model;
        private bool _isActive;
        private long _totalElapsedSeconds;
        private string _pauseNote = string.Empty;

        private ICommand? _startCommand;
        private ICommand? _pauseCommand;
        private ICommand? _deleteCommand;

        public object? Tag { get; set; }

        public Guid Id => _model.Id;

        public string Name
        {
            get => _model.Name;
            set
            {
                if (_model.Name != value)
                {
                    _model.Name = value;
                    OnPropertyChanged();
                    _ = _taskService.UpdateTaskAsync(_model);
                }
            }
        }

        public long ElapsedSeconds
        {
            get => _model.ElapsedSeconds;
            set
            {
                if (_model.ElapsedSeconds != value)
                {
                    _model.ElapsedSeconds = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FormattedTime));
                    _ = _taskService.UpdateTaskAsync(_model);
                }
            }
        }

        public bool IsRunning
        {
            get => _model.IsRunning;
            set
            {
                if (_model.IsRunning != value)
                {
                    _model.IsRunning = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsActive));
                    _ = _taskService.UpdateTaskAsync(_model);
                }
            }
        }

        public bool IsActive
        {
            get => _isActive;
            set => SetProperty(ref _isActive, value, nameof(IsActive));
        }

        public string FormattedTime => _model.GetFormattedTime();

        /// <summary>Why the task was paused without the user pausing it; empty otherwise (S12 A).</summary>
        public string PauseNote
        {
            get => _pauseNote;
            set
            {
                if (SetProperty(ref _pauseNote, value, nameof(PauseNote)))
                {
                    OnPropertyChanged(nameof(HasPauseNote));
                }
            }
        }

        /// <summary>Whether <see cref="PauseNote"/> is shown.</summary>
        public bool HasPauseNote => !string.IsNullOrEmpty(_pauseNote);

        public string TimePercentage
        {
            get
            {
                if (_totalElapsedSeconds == 0)
                    return "0%";

                var percentage = (ElapsedSeconds * 100) / _totalElapsedSeconds;
                return $"{percentage}%";
            }
        }

        public DateTime CreatedAt => _model.CreatedAt;

        public ICommand StartCommand =>
            _startCommand ??= new RelayCommand(() => IsRunning = true);

        public ICommand PauseCommand =>
            _pauseCommand ??= new RelayCommand(() => IsRunning = false);

        public ICommand DeleteCommand =>
            _deleteCommand ??= new RelayCommand(async () =>
            {
                await _taskService.DeleteTaskAsync(Id);
                OnTaskDeleted?.Invoke(this, Id);
            });

        public event EventHandler<Guid>? OnTaskDeleted;

        public TaskViewModel(TaskItem model, ITaskService taskService)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _taskService = taskService ?? throw new ArgumentNullException(nameof(taskService));
            _isActive = false;
        }

        /// <summary>
        /// Updates the elapsed time display without changing the model.
        /// Used for live timer updates.
        /// </summary>
        public void UpdateElapsedDisplay(long seconds)
        {
            _model.ElapsedSeconds = seconds;
            OnPropertyChanged(nameof(ElapsedSeconds));
            OnPropertyChanged(nameof(FormattedTime));
        }

        /// <summary>
        /// Sets the total elapsed seconds for all tasks (for percentage calculation).
        /// </summary>
        public void SetTotalElapsedSeconds(long totalSeconds)
        {
            if (_totalElapsedSeconds != totalSeconds)
            {
                _totalElapsedSeconds = totalSeconds;
                OnPropertyChanged(nameof(TimePercentage));
            }
        }

        /// <summary>
        /// Gets the underlying task model.
        /// </summary>
        public TaskItem GetModel() => _model;
    }
}
