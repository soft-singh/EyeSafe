using EyeSafe.Core;
using Xunit;

namespace EyeSafe.Tests;

public class CenterDoubleClickTests
{
    private readonly CenterDoubleClick _detector = new();

    private bool Click(int time, double x = 960, double y = 540) => _detector.Click(x, y, 1920, 1080, time);

    [Theory]
    [InlineData(80, true)]
    [InlineData(150, true)]
    [InlineData(151, false)]
    [InlineData(250, false)]
    public void OnlyVeryQuickDoubleClickCounts(int gap, bool expected)
    {
        Assert.False(Click(1000));
        Assert.Equal(expected, Click(1000 + gap));
    }

    [Fact]
    public void BothClicksMustBeInTheCentre()
    {
        Assert.False(Click(1000));
        Assert.False(Click(1050, x: 300));
        Assert.False(Click(1100));
        Assert.True(Click(1180));
    }

    [Fact]
    public void WorksWhenTheTimestampWraps()
    {
        Assert.False(Click(int.MaxValue - 10));
        Assert.True(Click(int.MinValue + 50));
    }
}
