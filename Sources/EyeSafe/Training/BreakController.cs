using System.Diagnostics;
using System.Windows.Threading;
using EyeSafe.Core;
using Microsoft.Win32;
using Screen = System.Windows.Forms.Screen;

namespace EyeSafe.Training;

/// <summary>Runs a break: covers every monitor, blocks the keyboard and ends on time.</summary>
public sealed class BreakController(AppSettings settings)
{
    private readonly List<BreakWindow> _windows = [];
    private DispatcherTimer? _timer;
    private KeyboardBlocker? _keyboard;
    private Stopwatch _clock = new();
    private TimeSpan _duration;
    private IReadOnlyList<Exercise> _exercises = [];
    private ExerciseSequence? _sequence;
    private int _nextExercise;

    public event Action? Ended;

    public bool IsRunning { get; private set; }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        IsRunning = true;
        _duration = settings.BreakDuration;
        _exercises = SelectExercises();
        _sequence = new ExerciseSequence(_exercises.Count, _nextExercise, _duration);
        _clock = Stopwatch.StartNew();

        _keyboard = new KeyboardBlocker();
        _keyboard.SpacePressed += OnSpace;
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;

        OpenWindows();

        _timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        _timer?.Stop();
        _keyboard?.Dispose();
        _keyboard = null;

        // Continue with a new exercise next time, so short breaks do not always show the same one.
        _nextExercise = _sequence!.Exercise + 1;

        CloseWindows();
        Ended?.Invoke();
    }

    private IReadOnlyList<Exercise> SelectExercises()
    {
        var enabled = ExerciseCatalog.All.Where(e => !settings.DisabledExercises.Contains(e.Id)).ToList();
        return enabled.Count > 0 ? enabled : ExerciseCatalog.All;
    }

    private void OpenWindows()
    {
        foreach (var screen in Screen.AllScreens)
        {
            // Eyes can only follow one target: the other monitors just go dark.
            var canvas = screen.Primary
                ? new TrainingCanvas(_exercises, _sequence!, _clock, _duration, settings.ShowExitHint)
                : null;
            var window = new BreakWindow(screen, canvas);
            window.ExitRequested += Stop;
            _windows.Add(window);
            window.Show();
            window.Cover();

            if (screen.Primary)
            {
                NativeMethods.ForceForeground(window.Handle);
            }
        }
    }

    private void CloseWindows()
    {
        foreach (var window in _windows)
        {
            window.ForceClose();
        }

        _windows.Clear();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_clock.Elapsed >= _duration)
        {
            Stop();
            return;
        }

        // Another program may have opened a window on top; take the screen back.
        var foreground = NativeMethods.GetForegroundWindow();
        if (_windows.Count > 0 && _windows.TrueForAll(w => w.Handle != foreground))
        {
            _windows.ForEach(w => w.Cover());
            NativeMethods.ForceForeground(_windows[0].Handle);
        }
    }

    private void OnSpace() => _sequence?.Skip(_clock.Elapsed.TotalSeconds);

    private void OnDisplaysChanged(object? sender, EventArgs e) =>
        App.Current.Dispatcher.BeginInvoke(() =>
        {
            if (IsRunning)
            {
                CloseWindows();
                OpenWindows();
            }
        });
}
