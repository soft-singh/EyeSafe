using EyeSafe.Training;
using Xunit;

namespace EyeSafe.Tests;

public class ExerciseSequenceTests
{
    [Theory]
    [InlineData(5, 1, 1)]
    [InlineData(20, 4, 1)]
    [InlineData(65, 5, 3)]
    [InlineData(605, 5, 30)]
    public void ExercisesFillTheBreakExactly(int duration, double intro, int exercises)
    {
        var sequence = new ExerciseSequence(11, 0, TimeSpan.FromSeconds(duration));
        Assert.Equal(intro, sequence.IntroSeconds, 6);
        sequence.Update(intro + 0.001);
        Assert.False(sequence.InIntro);
        Assert.Equal((duration - intro) / exercises, sequence.PhaseLength, 6);
        sequence.Update(duration - 0.001);
        Assert.Equal((exercises - 1) % 11, sequence.Exercise);
    }

    [Fact]
    public void SkipEndsIntroThenAdvancesAndWraps()
    {
        var sequence = new ExerciseSequence(3, 2, TimeSpan.FromMinutes(1));
        sequence.Skip(1);
        Assert.False(sequence.InIntro);
        Assert.Equal(2, sequence.Exercise);
        sequence.Skip(2);
        Assert.Equal(0, sequence.Exercise);
        sequence.Update(5);
        Assert.Equal(3, sequence.PhaseSeconds, 6);
    }
}
