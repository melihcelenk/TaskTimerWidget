using Microsoft.UI.Windowing;
using TaskTimerWidget.Family;
using Windows.Graphics;
using WidgetFamily;

namespace TaskTimerWidget
{
    /// <summary>The window's side of the widget family membership (MEW-5); window-level state only.</summary>
    public sealed partial class MainWindow : IFamilyWindow
    {
        private bool _wasMinimized;
        private EventHandler? _minimizedChanged;

        event EventHandler? IFamilyWindow.MinimizedChanged
        {
            add
            {
                if (_minimizedChanged is null && _appWindow is not null)
                {
                    _appWindow.Changed += OnAppWindowChangedForFamily;
                }

                _minimizedChanged += value;
            }

            remove => _minimizedChanged -= value;
        }

        bool IFamilyWindow.IsMinimized =>
            _appWindow?.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized };

        void IFamilyWindow.Restore()
        {
            if (_appWindow?.Presenter is OverlappedPresenter presenter)
            {
                presenter.Restore(false);
            }
        }

        private void OnAppWindowChangedForFamily(AppWindow sender, AppWindowChangedEventArgs args)
        {
            var minimized = ((IFamilyWindow)this).IsMinimized;
            if (minimized != _wasMinimized)
            {
                _wasMinimized = minimized;
                _minimizedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        PixelSize IFamilyWindow.Size =>
            _appWindow is null ? default : new PixelSize(_appWindow.Size.Width, _appWindow.Size.Height);

        PixelRect IFamilyWindow.WorkAreaAround(PixelRect anchor)
        {
            var area = DisplayArea.GetFromRect(
                new RectInt32(anchor.Left, anchor.Top, anchor.Width, anchor.Height),
                DisplayAreaFallback.Nearest).WorkArea;
            return new PixelRect(area.X, area.Y, area.Width, area.Height);
        }

        void IFamilyWindow.SetShownInTaskbar(bool shown)
        {
            if (_appWindow is not null)
            {
                _appWindow.IsShownInSwitchers = shown;
            }
        }

        void IFamilyWindow.MoveTo(PixelRect bounds) => _appWindow?.Move(new PointInt32(bounds.Left, bounds.Top));

        void IFamilyWindow.Show() => _appWindow?.Show(false);

        void IFamilyWindow.Hide() => _appWindow?.Hide();

        void IFamilyWindow.BringToFront()
        {
            _appWindow?.Show(true);
            Activate();
        }
    }
}
