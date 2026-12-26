using System.Windows;
using System.Windows.Media;

namespace EyeSafe.Training;

/// <summary>One eye exercise, drawn as a pure function of time.</summary>
public abstract class Exercise(string id, string name, string instruction)
{
    /// <summary>Stable key used in the settings file.</summary>
    public string Id { get; } = id;

    public string Name { get; } = name;

    public string Instruction { get; } = instruction;

    /// <summary>
    /// True when the exercise may draw down to the bottom edge. It must then keep clear of the
    /// progress bar and instruction, which sit in the middle of the bottom strip.
    /// </summary>
    public virtual bool UsesFullHeight => false;

    /// <param name="dc">Target.</param>
    /// <param name="area">Region the exercise may use.</param>
    /// <param name="t">Seconds since the exercise began.</param>
    public abstract void Draw(DrawingContext dc, Rect area, double t);

    protected static readonly Brush Accent = Frozen(Color.FromRgb(0x5E, 0xEA, 0xD4));
    protected static readonly Brush Light = Frozen(Color.FromRgb(0xE6, 0xFF, 0xFA));

    protected static double Unit(Rect area) => Math.Min(area.Width, area.Height);

    protected static double Smooth(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    /// <summary>0 → 1 → 0 over one period.</summary>
    protected static double Wave(double t, double period) => 0.5 - 0.5 * Math.Cos(2 * Math.PI * t / period);

    protected static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
