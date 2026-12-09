using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Serilog;
using TaskTimerWidget.Interop;
using TaskTimerWidget.Settings;
using TaskTimerWidget.ViewModels;
using Windows.UI;

namespace TaskTimerWidget
{
    /// <summary>
    /// TTW-18: the Settings flyout, and pausing the running task when the PC is locked, goes to sleep or shuts down.
    /// </summary>
    public sealed partial class MainWindow
    {
        private SessionEvents? _sessionEvents;

        /// <summary>Starts following lock, sleep and shutdown, and repaints a task the view model paused.</summary>
        private void FollowSessionEvents()
        {
            try
            {
                _sessionEvents = new SessionEvents(WinRT.Interop.WindowNative.GetWindowHandle(this));
                _sessionEvents.Locked += (_, _) => _viewModel?.OnSessionLocked();
                _sessionEvents.Suspending += (_, _) => _viewModel?.OnSystemSuspending();
                _sessionEvents.SessionEnding += (_, _) => _viewModel?.PauseForExit();
            }
            catch (Exception ex)
            {
                // The timer still works; only the automatic pausing on lock, sleep and shutdown is missing.
                Log.Error(ex, "Could not follow lock, sleep and shutdown");
            }

            if (_viewModel is not null)
            {
                _viewModel.TaskPausedAutomatically += (_, _) =>
                {
                    UpdateTaskItemColors();
                    UpdateStatusBar();
                };
            }
        }

        private void StopFollowingSessionEvents()
        {
            _sessionEvents?.Dispose();
            _sessionEvents = null;
        }

        /// <summary>Shows the Settings flyout.</summary>
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            var flyout = new Flyout
            {
                FlyoutPresenterStyle = CreateFlyoutStyle(),
                Placement = FlyoutPlacementMode.Top,
                Content = CreateSettingsPanel(_viewModel),
            };
            flyout.ShowAt(AddTaskButton);
        }

        private StackPanel CreateSettingsPanel(MainViewModel viewModel)
        {
            var settings = viewModel.Settings;

            // The flyout is light in both Windows themes, so its controls use the light theme too; in the dark theme
            // their text would otherwise be white on the light background.
            var panel = new StackPanel { Spacing = 10, Width = 172, RequestedTheme = ElementTheme.Light };
            panel.Children.Add(new TextBlock
            {
                Text = "Settings",
                FontSize = 14,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(new Color { A = 255, R = 0x33, G = 0x33, B = 0x33 }),
            });

            var awayToggle = new ToggleSwitch
            {
                Header = CreateSettingsLabel("Pause when I'm away"),
                IsOn = settings.PauseWhenAway,
                // The rest of the app is in English; without these the switch says On and Off in the Windows language.
                OnContent = "On",
                OffContent = "Off",
                MinWidth = 0,
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(awayToggle, "AwayPauseToggle");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(awayToggle, "Pause when I'm away");

            var minutesBox = new NumberBox
            {
                Header = CreateSettingsLabel("Minutes without input"),
                Value = Math.Clamp(settings.AwayMinutes, AppSettings.MinimumAwayMinutes, AppSettings.MaximumAwayMinutes),
                Minimum = AppSettings.MinimumAwayMinutes,
                Maximum = AppSettings.MaximumAwayMinutes,
                SmallChange = 1,
                LargeChange = 5,
                SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
                ValidationMode = NumberBoxValidationMode.InvalidInputOverwritten,
                IsEnabled = settings.PauseWhenAway,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(minutesBox, "AwayMinutesBox");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(minutesBox, "Minutes without input");

            awayToggle.Toggled += (_, _) =>
            {
                settings.PauseWhenAway = awayToggle.IsOn;
                minutesBox.IsEnabled = awayToggle.IsOn;
                viewModel.SaveSettings();
            };
            minutesBox.ValueChanged += (_, args) =>
            {
                if (double.IsNaN(args.NewValue))
                {
                    return;
                }

                settings.AwayMinutes = (int)Math.Round(args.NewValue);
                viewModel.SaveSettings();
            };

            panel.Children.Add(awayToggle);
            panel.Children.Add(minutesBox);
            panel.Children.Add(new TextBlock
            {
                Text = "Also pauses when the PC is locked. Only the time of your last input is checked; "
                    + "what you type is never read.",
                FontSize = 11,
                TextWrapping = TextWrapping.WrapWholeWords,
                Foreground = new SolidColorBrush(new Color { A = 255, R = 0x55, G = 0x55, B = 0x55 }),
            });
            return panel;
        }

        private static TextBlock CreateSettingsLabel(string text) => new()
        {
            Text = text,
            FontSize = 12,
            Foreground = new SolidColorBrush(new Color { A = 255, R = 0x44, G = 0x44, B = 0x44 }),
        };
    }
}
