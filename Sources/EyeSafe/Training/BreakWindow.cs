using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using EyeSafe.Core;
using Screen = System.Windows.Forms.Screen;

namespace EyeSafe.Training;

/// <summary>Covers one monitor completely. Can only be closed through <see cref="ForceClose"/>.</summary>
public sealed class BreakWindow : Window
{
    private readonly System.Drawing.Rectangle _bounds;
    private readonly CenterDoubleClick _doubleClick = new();
    private readonly DispatcherTimer _cursorTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private Point? _lastMouse;
    private bool _allowClose;

    public BreakWindow(Screen screen, FrameworkElement? content)
    {
        _bounds = screen.Bounds;

        Title = "EyeSafe break";
        ThemeMode = ThemeMode.None;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowInTaskbar = false;
        Topmost = true;
        Background = Brushes.Black;
        Cursor = Cursors.None;
        Content = content;

        _cursorTimer.Tick += (_, _) => HideCursor();
        SourceInitialized += (_, _) => Cover();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(Cover);
    }

    public event Action? ExitRequested;

    public nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>
    /// Places the window over the whole monitor, above everything else. Uses physical pixels
    /// because WPF units are ambiguous when monitors have different scaling.
    /// </summary>
    public void Cover()
    {
        if (Handle != 0)
        {
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST,
                _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        }
    }

    public void ForceClose()
    {
        _allowClose = true;
        _cursorTimer.Stop();
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !_allowClose;
        base.OnClosing(e);
    }

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        // e.Timestamp is when the click happened, so a slow frame cannot distort the measurement.
        var position = e.GetPosition(this);
        if (_doubleClick.Click(position.X, position.Y, ActualWidth, ActualHeight, e.Timestamp))
        {
            ExitRequested?.Invoke();
        }

        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        // WPF also raises this when content moves under a still pointer.
        var position = e.GetPosition(this);
        if (_lastMouse is { } last && last != position)
        {
            Cursor = Cursors.Arrow;
            _cursorTimer.Stop();
            _cursorTimer.Start();
        }

        _lastMouse = position;
        base.OnMouseMove(e);
    }

    private void HideCursor()
    {
        _cursorTimer.Stop();
        Cursor = Cursors.None;
    }
}
