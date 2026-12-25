namespace EyeSafe.Core;

public enum SchedulerState
{
    Counting,
    Away,
    Disabled,
}

/// <summary>
/// Counts working time and decides when a break is due. Has no timer of its own:
/// the app calls <see cref="Tick"/> about once a second.
/// </summary>
public sealed class BreakScheduler(AppSettings settings)
{
    /// <summary>A gap this long between ticks means the PC slept, which counts as rest.</summary>
    private static readonly TimeSpan SleepGap = TimeSpan.FromMinutes(1);

    public static readonly TimeSpan WarningTime = TimeSpan.FromSeconds(10);

    private TimeSpan? _lastTick;
    private TimeSpan _worked;
    private bool _warned;

    /// <summary>Raised once, shortly before a break.</summary>
    public event Action? BreakApproaching;

    /// <summary>Raised when a break is due. The timer has already been restarted.</summary>
    public event Action? BreakDue;

    /// <summary>When this returns false a due break waits until it returns true.</summary>
    public Func<bool> CanStartBreak { get; set; } = () => true;

    public SchedulerState State { get; private set; }

    public TimeSpan Remaining => settings.Interval > _worked ? settings.Interval - _worked : TimeSpan.Zero;

    public void Tick(TimeSpan now, TimeSpan idle)
    {
        var delta = now - (_lastTick ?? now);
        _lastTick = now;

        if (!settings.Enabled)
        {
            Restart();
            State = SchedulerState.Disabled;
            return;
        }

        if (settings.AutoAway && idle >= TimeSpan.FromMinutes(settings.AutoAwayMinutes))
        {
            Restart();
            State = SchedulerState.Away;
            return;
        }

        State = SchedulerState.Counting;

        if (delta >= SleepGap)
        {
            Restart();
            return;
        }

        _worked += delta;

        if (Remaining > WarningTime)
        {
            // Also re-arms the warning when the user lengthens the interval at the last moment.
            _warned = false;
            return;
        }

        if (Remaining == TimeSpan.Zero)
        {
            if (CanStartBreak())
            {
                Restart();
                BreakDue?.Invoke();
            }
        }
        else if (!_warned && CanStartBreak())
        {
            _warned = true;
            BreakApproaching?.Invoke();
        }
    }

    public void Restart()
    {
        _worked = TimeSpan.Zero;
        _warned = false;
    }
}
