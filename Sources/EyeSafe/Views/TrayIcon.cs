using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using EyeSafe.Core;
using Forms = System.Windows.Forms;

namespace EyeSafe.Views;

/// <summary>The notification-area icon and its menu.</summary>
public sealed class TrayIcon : IDisposable
{
    private static readonly int[] IntervalPresets = [15, 20, 30, 45, 60, 90, 120];

    private static readonly (int Value, DurationUnit Unit)[] DurationPresets =
    [
        (20, DurationUnit.Seconds), (30, DurationUnit.Seconds),
        (1, DurationUnit.Minutes), (2, DurationUnit.Minutes), (3, DurationUnit.Minutes),
        (5, DurationUnit.Minutes), (10, DurationUnit.Minutes),
    ];

    private readonly App _app;
    private readonly Forms.NotifyIcon _icon;
    private readonly System.Drawing.Icon _onIcon = LoadIcon("EyeSafe.ico");
    private readonly System.Drawing.Icon _offIcon = LoadIcon("EyeSafeOff.ico");
    private ContextMenu? _menu;

    public TrayIcon(App app)
    {
        _app = app;
        _icon = new Forms.NotifyIcon { Icon = _onIcon, Text = "EyeSafe", Visible = true };
        _icon.MouseUp += OnMouseUp;
        _icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                _app.ShowSettings();
            }
        };
        _app.StatusChanged += Refresh;
    }

    public void ShowMessage(string title, string text) => _icon.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.None);

    public void Dispose()
    {
        _app.StatusChanged -= Refresh;
        _icon.Visible = false;
        _icon.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
    }

    private static System.Drawing.Icon LoadIcon(string name)
    {
        using var stream = Application.GetResourceStream(new Uri($"pack://application:,,,/Assets/{name}")).Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private void Refresh()
    {
        var icon = _app.Settings.Enabled ? _onIcon : _offIcon;
        if (!ReferenceEquals(_icon.Icon, icon))
        {
            _icon.Icon = icon;
        }

        _icon.Text = $"EyeSafe\n{_app.StatusText}";
    }

    private void OnMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button != Forms.MouseButtons.Right || _app.Breaks.IsRunning)
        {
            return;
        }

        _menu = BuildMenu();
        _menu.Placement = PlacementMode.MousePoint;
        _menu.Opened += (_, _) =>
        {
            // Without the foreground the menu would stay open when clicking elsewhere.
            if (PresentationSource.FromVisual(_menu) is HwndSource source)
            {
                NativeMethods.BringToForeground(source.Handle);
            }
        };
        _menu.IsOpen = true;
    }

    private ContextMenu BuildMenu()
    {
        var settings = _app.Settings;

        var interval = Item("Interval between breaks", "\uE823");
        foreach (var minutes in IntervalPresets)
        {
            interval.Items.Add(Choice($"{minutes} minutes", settings.IntervalMinutes == minutes,
                () => settings.IntervalMinutes = minutes));
        }

        var duration = Item("Break duration", "\uE916");
        foreach (var (value, unit) in DurationPresets)
        {
            var name = unit == DurationUnit.Seconds ? "seconds" : value == 1 ? "minute" : "minutes";
            var isCurrent = settings.BreakDuration ==
                (unit == DurationUnit.Seconds ? TimeSpan.FromSeconds(value) : TimeSpan.FromMinutes(value));
            duration.Items.Add(Choice($"{value} {name}", isCurrent, () => settings.SetBreakDuration(value, unit)));
        }

        var takeBreak = Item("Take a break now", "\uE7B3", _app.TakeBreak);
        takeBreak.FontWeight = FontWeights.SemiBold;

        return new ContextMenu
        {
            Items =
            {
                new MenuItem { Header = _app.StatusText, IsEnabled = false },
                new Separator(),
                takeBreak,
                Item("Restart timer", "\uE72C", _app.RestartTimer),
                settings.Enabled
                    ? Item("Turn breaks off", "\uE769", () => settings.Enabled = false)
                    : Item("Turn breaks on", "\uE768", () => settings.Enabled = true),
                new Separator(),
                interval,
                duration,
                Item("Settings", "\uE713", _app.ShowSettings),
                Item("About", "\uE946", _app.ShowAbout),
                new Separator(),
                Item("Exit", "\uE7E8", _app.Shutdown),
            },
        };
    }

    private static MenuItem Choice(string header, bool isCurrent, Action select) =>
        Item(header, isCurrent ? "\uE73E" : null, select);

    private static MenuItem Item(string header, string? glyph, Action? click = null)
    {
        var item = new MenuItem { Header = header };
        if (glyph is not null)
        {
            item.Icon = new TextBlock
            {
                Text = glyph,
                FontFamily = (FontFamily)Application.Current.FindResource("IconFont"),
                FontSize = 14,
                FontWeight = FontWeights.Normal,
            };
        }

        if (click is not null)
        {
            item.Click += (_, _) => click();
        }

        return item;
    }
}
