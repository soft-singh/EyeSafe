using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace EyeSafe.Core;

public enum DurationUnit
{
    Seconds,
    Minutes,
}

/// <summary>User preferences. Every setter clamps, so a hand-edited file cannot break the app.</summary>
public sealed class AppSettings : INotifyPropertyChanged
{
    private bool _enabled = true;
    private int _intervalMinutes = 30;
    private int _breakDurationValue = 1;
    private DurationUnit _breakDurationUnit = DurationUnit.Minutes;
    private bool _autoAway = true;
    private int _autoAwayMinutes = 5;
    private bool _startWithWindows = true;
    private bool _warnBeforeBreak = true;
    private bool _deferWhenFullScreen;
    private bool _showExitHint = true;
    private List<string> _disabledExercises = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

    public int IntervalMinutes { get => _intervalMinutes; set => Set(ref _intervalMinutes, Math.Clamp(value, 1, 480)); }

    // Declared before the value so that JSON files are read back in the order that clamps correctly.
    [JsonPropertyOrder(-1)]
    public DurationUnit BreakDurationUnit
    {
        get => _breakDurationUnit;
        set
        {
            if (!Enum.IsDefined(value))
            {
                return;
            }

            if (Set(ref _breakDurationUnit, value))
            {
                BreakDurationValue = _breakDurationValue;
            }
        }
    }

    public int BreakDurationValue
    {
        get => _breakDurationValue;
        set => Set(ref _breakDurationValue, _breakDurationUnit == DurationUnit.Seconds
            ? Math.Clamp(value, 5, 3600)
            : Math.Clamp(value, 1, 60));
    }

    /// <summary>Treat the user as away (and restart the interval) after a period without input.</summary>
    public bool AutoAway { get => _autoAway; set => Set(ref _autoAway, value); }

    public int AutoAwayMinutes { get => _autoAwayMinutes; set => Set(ref _autoAwayMinutes, Math.Clamp(value, 1, 120)); }

    public bool StartWithWindows { get => _startWithWindows; set => Set(ref _startWithWindows, value); }

    public bool WarnBeforeBreak { get => _warnBeforeBreak; set => Set(ref _warnBeforeBreak, value); }

    public bool DeferWhenFullScreen { get => _deferWhenFullScreen; set => Set(ref _deferWhenFullScreen, value); }

    public bool ShowExitHint { get => _showExitHint; set => Set(ref _showExitHint, value); }

    /// <summary>Ids of exercises the user switched off. Stored this way so new exercises default to on.</summary>
    public List<string> DisabledExercises { get => _disabledExercises; set => Set(ref _disabledExercises, value ?? []); }

    [JsonIgnore]
    public TimeSpan Interval => TimeSpan.FromMinutes(IntervalMinutes);

    [JsonIgnore]
    public TimeSpan BreakDuration => BreakDurationUnit == DurationUnit.Seconds
        ? TimeSpan.FromSeconds(BreakDurationValue)
        : TimeSpan.FromMinutes(BreakDurationValue);

    public void SetBreakDuration(int value, DurationUnit unit)
    {
        BreakDurationUnit = unit;
        BreakDurationValue = value;
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}
