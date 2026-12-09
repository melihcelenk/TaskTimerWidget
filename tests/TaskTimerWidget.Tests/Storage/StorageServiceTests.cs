using TaskTimerWidget.Models;
using TaskTimerWidget.Services;

namespace TaskTimerWidget.Tests.Storage;

/// <summary>TTW-18 Faz 1: a shutdown in the middle of a save must not lose the tasks.</summary>
public sealed class StorageServiceTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private StorageService NewStorage() => new(_folder.Path);

    private static TaskItem Task(string name, long seconds) => new(name) { ElapsedSeconds = seconds };

    [Fact]
    public async Task Save_ThenLoad_ReturnsTheSameTasks()
    {
        await NewStorage().SaveTasksAsync([Task("Report", 90), Task("Review", 30)]);

        var loaded = (await NewStorage().LoadTasksAsync()).ToList();

        Assert.Equal(["Report", "Review"], loaded.Select(t => t.Name));
        Assert.Equal([90L, 30L], loaded.Select(t => t.ElapsedSeconds));
    }

    [Fact]
    public async Task Save_KeepsThePreviousVersionAsABackup()
    {
        var storage = NewStorage();
        await storage.SaveTasksAsync([Task("Report", 10)]);
        await storage.SaveTasksAsync([Task("Report", 20)]);

        Assert.Contains("\"elapsedSeconds\": 10", File.ReadAllText(_folder.File("tasks.json.bak")));
        Assert.Contains("\"elapsedSeconds\": 20", File.ReadAllText(_folder.File("tasks.json")));
    }

    [Fact]
    public async Task Save_LeavesNoTemporaryFileBehind()
    {
        await NewStorage().SaveTasksAsync([Task("Report", 10)]);

        Assert.Equal(["tasks.json"], Directory.GetFiles(_folder.Path).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[{\"id\": \"6f9619ff-8b86-d011-b42d-00c04fc964ff\", \"name\": \"Rep")]
    public async Task Load_WhenTheFileWasCutOffByAShutdown_ReadsTheBackup(string cutOff)
    {
        var storage = NewStorage();
        await storage.SaveTasksAsync([Task("Report", 10)]);
        await storage.SaveTasksAsync([Task("Report", 20)]);
        File.WriteAllText(_folder.File("tasks.json"), cutOff);

        var loaded = (await NewStorage().LoadTasksAsync()).ToList();

        Assert.Equal("Report", Assert.Single(loaded).Name);
        Assert.Equal(10, loaded[0].ElapsedSeconds);
    }

    [Fact]
    public async Task Load_WhenNothingCanBeRead_KeepsTheUnreadableFileAsideSoTheNextSaveDoesNotOverwriteIt()
    {
        File.WriteAllText(_folder.File("tasks.json"), "{ not json");
        var storage = NewStorage();

        var loaded = await storage.LoadTasksAsync();
        await storage.SaveTasksAsync([Task("New", 1)]);

        Assert.Empty(loaded);
        var keptAside = Assert.Single(Directory.GetFiles(_folder.Path, "tasks.unreadable-*.json"));
        Assert.Equal("{ not json", File.ReadAllText(keptAside));
    }
}
