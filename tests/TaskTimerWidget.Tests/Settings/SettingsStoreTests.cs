using TaskTimerWidget.Settings;

namespace TaskTimerWidget.Tests.Settings;

/// <summary>TTW-18 Faz 2: the settings are kept in settings.json next to the tasks.</summary>
public sealed class SettingsStoreTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Load_WithoutAFile_GivesTheDefaults_AwayPauseOffAndFiveMinutes()
    {
        var settings = new SettingsStore(_folder.Path).Load();

        Assert.False(settings.PauseWhenAway);
        Assert.Equal(5, settings.AwayMinutes);
    }

    [Fact]
    public void Save_ThenLoad_ReturnsTheSameSettings()
    {
        new SettingsStore(_folder.Path).Save(new AppSettings { PauseWhenAway = true, AwayMinutes = 12 });

        var settings = new SettingsStore(_folder.Path).Load();

        Assert.True(settings.PauseWhenAway);
        Assert.Equal(12, settings.AwayMinutes);
    }

    [Fact]
    public void Load_WhenTheFileIsUnreadable_GivesTheDefaults()
    {
        File.WriteAllText(_folder.File("settings.json"), "{ broken");

        var settings = new SettingsStore(_folder.Path).Load();

        Assert.False(settings.PauseWhenAway);
        Assert.Equal(5, settings.AwayMinutes);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(500, 240)]
    [InlineData(30, 30)]
    public void AwayThreshold_StaysWithinOneMinuteToFourHours(int minutes, int expected)
    {
        Assert.Equal(TimeSpan.FromMinutes(expected), new AppSettings { AwayMinutes = minutes }.AwayThreshold);
    }
}
