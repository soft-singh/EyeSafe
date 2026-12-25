using System.Windows;

namespace EyeSafe.Core;

/// <summary>Recognises a quick double-click where both clicks land in the centre of the screen.</summary>
public sealed class CenterDoubleClick
{
    public static readonly TimeSpan MaxGap = TimeSpan.FromMilliseconds(400);

    /// <summary>Radius of the active circle as a fraction of the shorter screen side.</summary>
    public const double RadiusRatio = 0.15;

    private TimeSpan? _firstClick;

    public bool Click(Point position, Size screen, TimeSpan now)
    {
        var dx = position.X - screen.Width / 2;
        var dy = position.Y - screen.Height / 2;
        var radius = Math.Min(screen.Width, screen.Height) * RadiusRatio;

        if (dx * dx + dy * dy > radius * radius)
        {
            _firstClick = null;
            return false;
        }

        if (now - _firstClick <= MaxGap)
        {
            _firstClick = null;
            return true;
        }

        _firstClick = now;
        return false;
    }
}
