using EyeSafe.Core;
using Xunit;

namespace EyeSafe.Tests;

public class BreakSchedulerTests
{
    private readonly AppSettings _settings = new() { IntervalMinutes = 1 };
    private readonly BreakScheduler _scheduler;
    private int _seconds;
    private int _breaks;
    private int _warnings;

    public BreakSchedulerTests()
    {
        _scheduler = new BreakScheduler(_settings);
        _scheduler.BreakDue += () => _breaks++;
        _scheduler.BreakApproaching += () => _warnings++;
        _scheduler.Tick(TimeSpan.Zero, TimeSpan.Zero);
    }

    private void Run(int seconds, TimeSpan idle = default)
    {
        for (var i = 0; i < seconds; i++)
        {
            _scheduler.Tick(TimeSpan.FromSeconds(++_seconds), idle);
        }
    }

    [Fact]
    public void WarnsOnceThenStartsBreakAndRepeats()
    {
        Run(49);
        Assert.Equal(0, _warnings);
        Run(10);
        Assert.Equal((1, 0), (_warnings, _breaks));
        Run(1);
        Assert.Equal((1, 1), (_warnings, _breaks));
        Run(60);
        Assert.Equal((2, 2), (_warnings, _breaks));
    }

    [Fact]
    public void DisabledNeverFires()
    {
        _settings.Enabled = false;
        Run(300);
        Assert.Equal(0, _breaks);
        Assert.Equal(SchedulerState.Disabled, _scheduler.State);
    }

    [Fact]
    public void AwayRestartsInterval()
    {
        Run(40);
        Run(1, idle: TimeSpan.FromMinutes(5));
        Assert.Equal(SchedulerState.Away, _scheduler.State);
        Run(59);
        Assert.Equal(0, _breaks);
        Run(1);
        Assert.Equal(1, _breaks);
    }

    [Fact]
    public void SleepRestartsInterval()
    {
        Run(50);
        _seconds += 3600;
        Run(1);
        Assert.Equal(0, _breaks);
        Assert.Equal(TimeSpan.FromMinutes(1), _scheduler.Remaining);
    }

    [Fact]
    public void DueBreakWaitsUntilAllowed()
    {
        var allowed = false;
        _scheduler.CanStartBreak = () => allowed;
        Run(90);
        Assert.Equal((0, 0), (_warnings, _breaks));
        allowed = true;
        Run(1);
        Assert.Equal(1, _breaks);
    }
}
