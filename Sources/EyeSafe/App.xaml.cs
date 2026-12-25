using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using EyeSafe.Core;
using EyeSafe.Training;
using EyeSafe.Views;
using Microsoft.Win32;

namespace EyeSafe;

public partial class App : Application
{
    /// <summary>Start in the tray without showing the settings window. Used at Windows start-up.</summary>
    public const string SilentArgument = "--silent";

    /// <summary>Start a break immediately.</summary>
    public const string BreakArgument = "--break";

    private const string InstanceName = @"Local\EyeSafe-7E0B6C8D-52B1-4D52-9A6F-3C0C8F1D7A11";

    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private Mutex? _instance;
    private EventWaitHandle? _showSignal;
    private EventWaitHandle? _breakSignal;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private AboutWindow? _aboutWindow;

    public static new App Current => (App)Application.Current;

    public static string Version =>
        Assembly.GetExecutingAssembly().GetName().Version is { } v ? $"{v.Major}.{v.Minor}" : "";

    public AppSettings Settings { get; private set; } = new();

    public BreakScheduler Scheduler { get; private set; } = null!;

    public BreakController Breaks { get; private set; } = null!;

    /// <summary>Raised every second and whenever the state changes.</summary>
    public event Action? StatusChanged;

    public string StatusText => Breaks.IsRunning ? "Break in progress" : Scheduler.State switch
    {
        SchedulerState.Disabled => "Breaks are turned off",
        SchedulerState.Away => "You are away: timer restarted",
        _ when Scheduler.Remaining == TimeSpan.Zero => "Break waits for the full-screen app to close",
        _ => $"Next break in {Scheduler.Remaining:h\\:mm\\:ss}",
    };

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-Show");
        _breakSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + "-Break");
        _instance = new Mutex(true, InstanceName, out var isFirst);

        var startBreak = e.Args.Contains(BreakArgument);
        var silent = e.Args.Contains(SilentArgument);

        if (!isFirst)
        {
            // Hand over to the instance that is already in the tray.
            if (startBreak)
            {
                _breakSignal.Set();
            }
            else if (!silent)
            {
                _showSignal.Set();
            }

            Shutdown();
            return;
        }

        Settings = _store.Load();
        Scheduler = new BreakScheduler(Settings)
        {
            CanStartBreak = () => !Settings.DeferWhenFullScreen || !NativeMethods.IsFullScreenAppRunning(),
        };
        Breaks = new BreakController(Settings);
        _tray = new TrayIcon(this);

        Scheduler.BreakDue += Breaks.Start;
        Scheduler.BreakApproaching += OnBreakApproaching;
        Breaks.Ended += OnBreakEnded;
        Settings.PropertyChanged += OnSettingChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;

        AutoStart.Apply(Settings.StartWithWindows);
        Listen(_showSignal, ShowSettings);
        Listen(_breakSignal, TakeBreak);

        _timer.Tick += (_, _) => OnTimer();
        _timer.Start();
        OnTimer();

        if (startBreak)
        {
            TakeBreak();
        }
        else if (!silent)
        {
            ShowSettings();
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        // Never hold up sign-out or shutdown.
        Breaks?.Stop();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _tray?.Dispose();
        base.OnExit(e);
    }

    public void TakeBreak()
    {
        Scheduler.Restart();
        Breaks.Start();
        StatusChanged?.Invoke();
    }

    public void RestartTimer()
    {
        Scheduler.Restart();
        StatusChanged?.Invoke();
    }

    public void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(this);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }

        Present(_settingsWindow);
    }

    public void ShowAbout()
    {
        if (_aboutWindow is null)
        {
            _aboutWindow = new AboutWindow();
            _aboutWindow.Closed += (_, _) => _aboutWindow = null;
        }

        Present(_aboutWindow);
    }

    private static void Present(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    private void Listen(EventWaitHandle signal, Action action) =>
        ThreadPool.RegisterWaitForSingleObject(
            signal, (_, _) => Dispatcher.BeginInvoke(action), null, Timeout.Infinite, executeOnlyOnce: false);

    private void OnTimer()
    {
        if (!Breaks.IsRunning)
        {
            Scheduler.Tick(_clock.Elapsed, NativeMethods.GetIdleTime());
        }

        StatusChanged?.Invoke();
    }

    private void OnBreakApproaching()
    {
        if (Settings.WarnBeforeBreak)
        {
            _tray?.ShowMessage("Break coming up", "Your eye break starts in a few seconds.");
        }
    }

    private void OnBreakEnded()
    {
        // The break itself is not working time.
        Scheduler.Tick(_clock.Elapsed, TimeSpan.Zero);
        Scheduler.Restart();
        StatusChanged?.Invoke();
    }

    private void OnSettingChanged(object? sender, PropertyChangedEventArgs e)
    {
        _store.Save(Settings);

        if (e.PropertyName == nameof(AppSettings.StartWithWindows))
        {
            AutoStart.Apply(Settings.StartWithWindows);
        }
        else if (e.PropertyName == nameof(AppSettings.Enabled))
        {
            OnTimer();
        }
    }

    // SystemEvents may call back on another thread.
    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) => Dispatcher.BeginInvoke(ResetAfterAbsence);

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode != PowerModes.StatusChange)
        {
            Dispatcher.BeginInvoke(ResetAfterAbsence);
        }
    }

    private void ResetAfterAbsence()
    {
        Breaks.Stop();
        RestartTimer();
    }
}
