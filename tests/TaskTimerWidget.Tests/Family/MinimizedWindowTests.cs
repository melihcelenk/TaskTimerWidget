using TaskTimerWidget.Family;
using WidgetFamily;

namespace TaskTimerWidget.Tests.Family
{
    /// <summary>S07 → B: a minimized family widget is never lost, and opening it from the hub places it correctly.</summary>
    public sealed class MinimizedWindowTests
    {
        private static readonly PixelRect HUB = new(900, 500, 64, 64);

        private readonly FakeFamilyWindow _window = new();
        private readonly FamilyMembership _membership;

        public MinimizedWindowTests()
        {
            _membership = new FamilyMembership(_window);
        }

        [Fact]
        public void MinimizingWhileTheHubRuns_PutsTheWindowOnTheTaskbar()
        {
            _membership.OnHubArrived();

            _window.SetMinimized(true);

            Assert.True(_window.IsShownInTaskbar);
        }

        [Fact]
        public void RestoringWhileTheHubRuns_TakesTheWindowOffTheTaskbarAgain()
        {
            _membership.OnHubArrived();
            _window.SetMinimized(true);

            _window.SetMinimized(false);

            Assert.False(_window.IsShownInTaskbar);
        }

        [Fact]
        public void MinimizedWindow_StaysOnTheTaskbarWhenTheHubArrives()
        {
            _window.SetMinimized(true);

            _membership.OnHubArrived();

            Assert.True(_window.IsShownInTaskbar);
        }

        [Fact]
        public void WithoutTheHub_RestoringKeepsTheWindowOnTheTaskbar()
        {
            _window.SetMinimized(true);

            _window.SetMinimized(false);

            Assert.True(_window.IsShownInTaskbar);
        }

        [Fact]
        public void OpeningAMinimizedWindow_RestoresItBeforePlacingIt()
        {
            _membership.OnHubArrived();
            _window.SetMinimized(true);

            _membership.OnActivated(ActivationUri.BuildOpen(FamilyMembership.PROTOCOL, Edge.Right, HUB));

            Assert.Equal(["Restore", "MoveTo", "BringToFront"], _window.Calls);
            Assert.False(_window.IsShownInTaskbar);
        }

        [Fact]
        public void OpeningAWindowThatIsNotMinimized_DoesNotRestoreIt()
        {
            _membership.OnActivated(ActivationUri.BuildOpen(FamilyMembership.PROTOCOL, Edge.Right, HUB));

            Assert.Equal(["MoveTo", "BringToFront"], _window.Calls);
        }
    }
}
