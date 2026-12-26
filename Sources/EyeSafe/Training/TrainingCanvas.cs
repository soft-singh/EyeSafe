using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace EyeSafe.Training;

/// <summary>Draws the intro, the running exercise, its instruction and the progress bar.</summary>
public sealed class TrainingCanvas : FrameworkElement
{
    private const double FadeSeconds = 0.6;
    private const double InstructionSeconds = 4;

    private static readonly Typeface Regular = new("Segoe UI");
    private static readonly Typeface SemiBold = new(
        new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private static readonly Brush TextBrush = Brush(0xF1, 0xF5, 0xF9);
    private static readonly Brush MutedBrush = Brush(0x94, 0xA3, 0xB8);
    private static readonly Brush TrackBrush = Brush(0x1E, 0x29, 0x3B);
    private static readonly Brush FillBrush = Brush(0x2D, 0xD4, 0xBF);

    private readonly IReadOnlyList<Exercise> _exercises;
    private readonly ExerciseSequence _sequence;
    private readonly Stopwatch _clock;
    private readonly TimeSpan _duration;
    private readonly bool _showExitHint;

    public TrainingCanvas(
        IReadOnlyList<Exercise> exercises, ExerciseSequence sequence, Stopwatch clock, TimeSpan duration, bool showExitHint)
    {
        _exercises = exercises;
        _sequence = sequence;
        _clock = clock;
        _duration = duration;
        _showExitHint = showExitHint;
        IsHitTestVisible = false;

        Loaded += (_, _) => CompositionTarget.Rendering += OnFrame;
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnFrame;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 1 || ActualHeight < 1)
        {
            return;
        }

        var elapsed = _clock.Elapsed.TotalSeconds;
        _sequence.Update(elapsed);

        // The last fade covers the end of the break, even if an exercise was skipped into it.
        var phase = _sequence.PhaseSeconds;
        var left = Math.Min(_sequence.PhaseLength - phase, _duration.TotalSeconds - elapsed);
        var opacity = Math.Clamp(Math.Min(phase, left) / FadeSeconds, 0, 1);

        if (_sequence.InIntro)
        {
            dc.PushOpacity(opacity);
            DrawIntro(dc);
            dc.Pop();
        }
        else
        {
            var exercise = _exercises[_sequence.Exercise];
            var margin = Math.Min(ActualWidth, ActualHeight) * 0.03;

            // The bottom strip is normally kept free for the progress bar and the instruction.
            var bottom = exercise.UsesFullHeight ? ActualHeight - margin : ActualHeight * 0.9;
            var area = new Rect(margin, margin, ActualWidth - 2 * margin, bottom - margin);

            dc.PushOpacity(opacity);
            exercise.Draw(dc, area, phase);
            dc.Pop();

            dc.PushOpacity(opacity * Math.Clamp((InstructionSeconds - phase) / FadeSeconds, 0, 1));
            DrawText(dc, exercise.Instruction, ActualHeight * 0.915, 0.022, Regular, MutedBrush);
            dc.Pop();
        }

        DrawProgress(dc, elapsed);
    }

    private void DrawIntro(DrawingContext dc)
    {
        DrawText(dc, "Time to rest your eyes", ActualHeight * 0.40, 0.05, SemiBold, TextBrush);
        DrawText(dc, "Sit back, relax and blink often", ActualHeight * 0.48, 0.026, Regular, MutedBrush);

        if (_showExitHint)
        {
            DrawText(dc, "Space: next exercise      Very quick double-click in the centre: exit",
                ActualHeight * 0.88, 0.02, Regular, MutedBrush);
        }
    }

    private void DrawProgress(DrawingContext dc, double elapsed)
    {
        var width = ActualWidth * 0.3;
        var height = Math.Max(3, ActualHeight * 0.004);
        var track = new Rect((ActualWidth - width) / 2, ActualHeight * 0.965, width, height);
        var fraction = Math.Clamp(elapsed / _duration.TotalSeconds, 0, 1);

        dc.DrawRoundedRectangle(TrackBrush, null, track, height / 2, height / 2);
        dc.DrawRoundedRectangle(FillBrush, null,
            new Rect(track.TopLeft, new Size(width * fraction, height)), height / 2, height / 2);
    }

    /// <param name="dc">Target.</param>
    /// <param name="text">Text, centred horizontally.</param>
    /// <param name="top">Top edge.</param>
    /// <param name="scale">Font size as a fraction of the screen height.</param>
    /// <param name="typeface">Typeface.</param>
    /// <param name="brush">Colour.</param>
    private void DrawText(DrawingContext dc, string text, double top, double scale, Typeface typeface, Brush brush)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            typeface, Math.Max(12, ActualHeight * scale), brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(formatted, new Point((ActualWidth - formatted.Width) / 2, top));
    }

    private void OnFrame(object? sender, EventArgs e) => InvalidateVisual();

    private static SolidColorBrush Brush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
