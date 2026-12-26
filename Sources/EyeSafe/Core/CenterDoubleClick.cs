namespace EyeSafe.Core;

/// <summary>Recognises a very quick double-click where both clicks land in the centre of the screen.</summary>
public sealed class CenterDoubleClick
{
    /// <summary>
    /// Longest time between the two clicks. Deliberately much shorter than the Windows default
    /// (500 ms), so that a double-click at normal speed does not end a break.
    /// </summary>
    public const int MaxGapMilliseconds = 150;

    /// <summary>Radius of the active circle as a fraction of the shorter screen side.</summary>
    public const double RadiusRatio = 0.15;

    private int? _firstClick;

    /// <param name="x">Horizontal position.</param>
    /// <param name="y">Vertical position.</param>
    /// <param name="width">Screen width.</param>
    /// <param name="height">Screen height.</param>
    /// <param name="timestamp">Time of the click as reported by Windows, in milliseconds. May wrap around.</param>
    /// <returns>True when this click completes the double-click.</returns>
    public bool Click(double x, double y, double width, double height, int timestamp)
    {
        var dx = x - width / 2;
        var dy = y - height / 2;
        var radius = Math.Min(width, height) * RadiusRatio;

        if (dx * dx + dy * dy > radius * radius)
        {
            _firstClick = null;
            return false;
        }

        if (_firstClick is { } first && unchecked((uint)(timestamp - first)) <= MaxGapMilliseconds)
        {
            _firstClick = null;
            return true;
        }

        _firstClick = timestamp;
        return false;
    }
}
