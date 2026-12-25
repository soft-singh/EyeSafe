namespace EyeSafe.Training;

/// <summary>
/// Splits a break into a short intro followed by equally long exercises.
/// Pure timing logic; <see cref="TrainingCanvas"/> does the drawing.
/// </summary>
public sealed class ExerciseSequence
{
    private const double TargetExerciseSeconds = 20;
    private const double MaxIntroSeconds = 5;

    private readonly int _exerciseCount;
    private readonly double _slot;
    private double _start;

    public ExerciseSequence(int exerciseCount, int firstExercise, TimeSpan breakDuration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(exerciseCount, 1);

        var total = breakDuration.TotalSeconds;
        _exerciseCount = exerciseCount;
        Exercise = firstExercise % exerciseCount;
        IntroSeconds = Math.Min(MaxIntroSeconds, total * 0.2);

        var training = total - IntroSeconds;
        _slot = training / Math.Max(1, Math.Round(training / TargetExerciseSeconds));
    }

    public double IntroSeconds { get; }

    public bool InIntro { get; private set; } = true;

    /// <summary>Index of the current exercise, or of the upcoming one during the intro.</summary>
    public int Exercise { get; private set; }

    /// <summary>Seconds since the current phase (intro or exercise) began.</summary>
    public double PhaseSeconds { get; private set; }

    /// <summary>Length of the current phase in seconds.</summary>
    public double PhaseLength => InIntro ? IntroSeconds : _slot;

    public void Update(double elapsedSeconds)
    {
        while (elapsedSeconds - _start >= PhaseLength)
        {
            Next(_start + PhaseLength);
        }

        PhaseSeconds = elapsedSeconds - _start;
    }

    public void Skip(double elapsedSeconds)
    {
        Next(elapsedSeconds);
        PhaseSeconds = 0;
    }

    private void Next(double start)
    {
        if (InIntro)
        {
            InIntro = false;
        }
        else
        {
            Exercise = (Exercise + 1) % _exerciseCount;
        }

        _start = start;
    }
}
