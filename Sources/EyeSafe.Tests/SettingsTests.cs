using EyeSafe.Core;
using Xunit;

namespace EyeSafe.Tests;

public class SettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    private string File => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void RoundTrips()
    {
        var settings = new AppSettings { IntervalMinutes = 45, DisabledExercises = ["grid"], StartWithWindows = false };
        settings.SetBreakDuration(90, DurationUnit.Seconds);
        new SettingsStore(File).Save(settings);

        var loaded = new SettingsStore(File).Load();
        Assert.Equal(45, loaded.IntervalMinutes);
        Assert.Equal(TimeSpan.FromSeconds(90), loaded.BreakDuration);
        Assert.Equal(["grid"], loaded.DisabledExercises);
        Assert.False(loaded.StartWithWindows);
    }

    [Fact]
    public void BrokenOrMissingFileGivesDefaults()
    {
        Assert.Equal(30, new SettingsStore(File).Load().IntervalMinutes);
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, "{ oops");
        Assert.Equal(30, new SettingsStore(File).Load().IntervalMinutes);
    }

    [Fact]
    public void ValuesAreClamped()
    {
        var settings = new AppSettings { IntervalMinutes = 0 };
        Assert.Equal(1, settings.IntervalMinutes);
        settings.SetBreakDuration(0, DurationUnit.Seconds);
        Assert.Equal(TimeSpan.FromSeconds(5), settings.BreakDuration);
        settings.SetBreakDuration(999, DurationUnit.Minutes);
        Assert.Equal(TimeSpan.FromMinutes(60), settings.BreakDuration);
    }
}
