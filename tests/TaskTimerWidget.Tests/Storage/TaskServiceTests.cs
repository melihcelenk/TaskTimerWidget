using TaskTimerWidget.Models;
using TaskTimerWidget.Services;

namespace TaskTimerWidget.Tests.Storage;

/// <summary>TTW-18 Faz 1: a task left "running" by a shutdown is paused when the app starts.</summary>
public sealed class TaskServiceTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Initialize_PausesATaskThatWasRunningWhenTheAppEnded()
    {
        await new StorageService(_folder.Path).SaveTasksAsync([new TaskItem("Report") { ElapsedSeconds = 60, IsRunning = true }]);

        var service = new TaskService(new StorageService(_folder.Path));
        await service.InitializeAsync();

        Assert.False(Assert.Single(await service.GetAllTasksAsync()).IsRunning);
        var stored = Assert.Single(await new StorageService(_folder.Path).LoadTasksAsync());
        Assert.False(stored.IsRunning);
        Assert.Equal(60, stored.ElapsedSeconds);
    }
}
