using System.Windows;
using System.Windows.Media;

namespace EyeSafe.Training;

public static class ExerciseCatalog
{
    private static readonly Point TopLeft = new(0, 0);
    private static readonly Point TopRight = new(1, 0);
    private static readonly Point BottomLeft = new(0, 1);
    private static readonly Point BottomRight = new(1, 1);

    /// <summary>Order in which exercises follow one another.</summary>
    public static IReadOnlyList<Exercise> All { get; } =
    [
        new GridExercise(),
        new JumpExercise("jump-vertical", "Vertical jumps", "Jump your gaze up and down to the cross",
            [TopLeft, BottomLeft, TopRight, BottomRight]),
        new PathExercise("circle-cw", "Circle, clockwise", "Follow the dot without moving your head", 7, Circle),
        new JumpExercise("jump-horizontal", "Horizontal jumps", "Jump your gaze from side to side to the cross",
            [TopLeft, TopRight, BottomLeft, BottomRight]),
        new PathExercise("border-cw", "Screen edge, clockwise", "Follow the dot around the edge of the screen", 11, Border),
        new BlinkExercise(),
        new JumpExercise("jump-diagonal", "Diagonal jumps", "Jump your gaze across the screen to the cross",
            [TopLeft, BottomRight, TopRight, BottomLeft]),
        new PathExercise("circle-ccw", "Circle, counter-clockwise", "Follow the dot without moving your head", 7,
            p => Circle(1 - p)),
        new FocusExercise(),
        new PathExercise("border-ccw", "Screen edge, counter-clockwise", "Follow the dot around the edge of the screen", 11,
            p => Border(1 - p)),
        new PathExercise("figure-eight", "Figure eight", "Trace the figure eight with your eyes", 9, FigureEight),
    ];

    private static Point Circle(double p)
    {
        var angle = 2 * Math.PI * (p - 0.25);
        return new Point(0.5 + 0.5 * Math.Cos(angle), 0.5 + 0.5 * Math.Sin(angle));
    }

    private static Point Border(double p)
    {
        var side = p * 4 % 4;
        var along = side % 1;
        return (int)side switch
        {
            0 => new Point(along, 0),
            1 => new Point(1, along),
            2 => new Point(1 - along, 1),
            _ => new Point(0, 1 - along),
        };
    }

    private static Point FigureEight(double p)
    {
        var angle = 2 * Math.PI * p;
        return new Point(0.5 + 0.5 * Math.Sin(angle), 0.5 + 0.4 * Math.Sin(2 * angle));
    }
}

/// <summary>A grid that zooms towards the viewer, slowly swaps light and dark, and recedes.</summary>
public sealed class GridExercise()
    : Exercise("grid", "Zooming grid", "Relax and look at the whole grid at once")
{
    private const int Cells = 8;
    private const double Zoom = 3;
    private const double Hold = 9;
    private const double Period = Zoom + Hold + Zoom;

    public override void Draw(DrawingContext dc, Rect area, double t)
    {
        t %= Period;
        var scale = Smooth(t / Zoom) * Smooth((Period - t) / Zoom);
        var size = Unit(area) * (0.1 + 0.9 * scale);

        // Deliberately slow (under one swap every 2 s): fast flashing could trigger photosensitive seizures.
        var inverted = t > Zoom && t < Zoom + Hold ? Wave(t - Zoom, Hold / 2) : 0;

        var origin = new Point(area.X + (area.Width - size) / 2, area.Y + (area.Height - size) / 2);
        var gap = size / (Cells * 4 + 1);

        dc.PushOpacity(1 - inverted);
        dc.DrawRectangle(Light, null, new Rect(origin, new Size(size, size)));
        dc.Pop();

        for (var row = 0; row < Cells; row++)
        {
            for (var column = 0; column < Cells; column++)
            {
                var cell = new Rect(
                    origin.X + gap * (1 + column * 4), origin.Y + gap * (1 + row * 4), gap * 3, gap * 3);
                dc.DrawRectangle(Brushes.Black, null, cell);
                dc.PushOpacity(inverted);
                dc.DrawRectangle(Accent, null, cell);
                dc.Pop();
            }
        }
    }
}

/// <summary>A cross that appears in one corner after another (saccades).</summary>
public sealed class JumpExercise(string id, string name, string instruction, Point[] stops)
    : Exercise(id, name, instruction)
{
    private const double Dwell = 1.6;

    // Only the corners are used, so all four can sit at the same distance from the screen edge.
    public override bool UsesFullHeight => true;

    public override void Draw(DrawingContext dc, Rect area, double t)
    {
        var stop = stops[(int)(t / Dwell) % stops.Length];
        var phase = t % Dwell / Dwell;
        var arm = Unit(area) * 0.045;
        var thickness = arm * 0.28;
        var center = new Point(
            area.X + arm + stop.X * (area.Width - 2 * arm),
            area.Y + arm + stop.Y * (area.Height - 2 * arm));

        dc.PushOpacity(Smooth(phase / 0.12) * Smooth((1 - phase) / 0.2));
        dc.DrawRoundedRectangle(Accent, null,
            new Rect(center.X - arm, center.Y - thickness / 2, 2 * arm, thickness), thickness / 2, thickness / 2);
        dc.DrawRoundedRectangle(Accent, null,
            new Rect(center.X - thickness / 2, center.Y - arm, thickness, 2 * arm), thickness / 2, thickness / 2);
        dc.Pop();
    }
}

/// <summary>A dot with a fading tail that travels along a path (smooth pursuit).</summary>
public sealed class PathExercise(string id, string name, string instruction, double period, Func<double, Point> path)
    : Exercise(id, name, instruction)
{
    private const int TailLength = 18;
    private const double TailStep = 0.025;

    public override void Draw(DrawingContext dc, Rect area, double t)
    {
        var radius = Unit(area) * 0.022;

        for (var i = TailLength; i > 0; i--)
        {
            var past = t - i * TailStep;
            if (past < 0)
            {
                continue;
            }

            var strength = 1 - (double)i / (TailLength + 1);
            dc.PushOpacity(strength * 0.25);
            dc.DrawEllipse(Accent, null, At(past), radius * strength, radius * strength);
            dc.Pop();
        }

        var head = At(t);
        dc.DrawEllipse(Accent, null, head, radius, radius);
        dc.DrawEllipse(Light, null, head, radius * 0.5, radius * 0.5);

        Point At(double time)
        {
            var p = path(time / period % 1);
            return new Point(
                area.X + radius + p.X * (area.Width - 2 * radius),
                area.Y + radius + p.Y * (area.Height - 2 * radius));
        }
    }
}

/// <summary>A target that grows and shrinks as if moving nearer and farther (accommodation).</summary>
public sealed class FocusExercise()
    : Exercise("near-far", "Near and far focus", "Keep the centre in focus as it moves closer and away")
{
    private const int Rings = 4;

    public override void Draw(DrawingContext dc, Rect area, double t)
    {
        var center = new Point(area.X + area.Width / 2, area.Y + area.Height / 2);
        var outer = Unit(area) * (0.04 + 0.42 * Wave(t, 8));

        for (var i = Rings; i > 0; i--)
        {
            // Rings spread more towards the outside, which reads as depth.
            var depth = (double)i / Rings;
            var radius = outer * depth * depth;
            dc.PushOpacity(1 - 0.7 * depth);
            dc.DrawEllipse(null, new Pen(Accent, Math.Max(1.5, outer * 0.02)), center, radius, radius);
            dc.Pop();
        }

        var dot = Math.Max(4, outer * 0.035);
        dc.DrawEllipse(Light, null, center, dot, dot);
    }
}

/// <summary>An eye that closes and opens to pace slow, complete blinks.</summary>
public sealed class BlinkExercise()
    : Exercise("blink", "Slow blinking", "Blink slowly and fully together with the eye")
{
    private const double Period = 4;

    public override void Draw(DrawingContext dc, Rect area, double t)
    {
        // Open, close over 0.8 s, stay closed 0.7 s, reopen over 0.8 s.
        var phase = t % Period;
        var open = 1 - Smooth((phase - 1.7) / 0.8) * (1 - Smooth((phase - 3.2) / 0.8));

        var center = new Point(area.X + area.Width / 2, area.Y + area.Height / 2);
        var half = Unit(area) * 0.28;
        var lid = half * 1.1 * (2 * open - 1);
        var lower = half * 1.1;

        // Lids are quadratic curves: closed means the upper lid lies on the lower one.
        var eye = new StreamGeometry();
        using (var context = eye.Open())
        {
            context.BeginFigure(new Point(center.X - half, center.Y), isFilled: true, isClosed: true);
            context.QuadraticBezierTo(new Point(center.X, center.Y - lid), new Point(center.X + half, center.Y), true, true);
            context.QuadraticBezierTo(new Point(center.X, center.Y + lower), new Point(center.X - half, center.Y), true, true);
        }

        eye.Freeze();

        dc.PushClip(eye);
        dc.DrawEllipse(Accent, null, center, half * 0.42, half * 0.42);
        dc.DrawEllipse(Brushes.Black, null, center, half * 0.2, half * 0.2);
        dc.DrawEllipse(Light, null, new Point(center.X + half * 0.13, center.Y - half * 0.13), half * 0.06, half * 0.06);
        dc.Pop();

        dc.DrawGeometry(null, new Pen(Light, half * 0.035) { LineJoin = PenLineJoin.Round }, eye);
    }
}
