using System.Windows;
using EyeSafe.Core;
using EyeSafe.Training;

namespace EyeSafe.Views;

/// <summary>Preferences. Changes apply and save immediately.</summary>
public partial class SettingsWindow : Window
{
    private readonly App _app;

    public SettingsWindow(App app)
    {
        _app = app;
        InitializeComponent();

        // Fit small laptop screens.
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 40);

        Unit.ItemsSource = Enum.GetValues<DurationUnit>();
        Exercises.ItemsSource = ExerciseCatalog.All.Select(e => new ExerciseOption(e, app.Settings)).ToList();
        DataContext = app.Settings;

        app.StatusChanged += ShowStatus;
        Closed += (_, _) => app.StatusChanged -= ShowStatus;
        ShowStatus();
    }

    private void ShowStatus() => Status.Text = _app.StatusText;

    private void OnTakeBreak(object sender, RoutedEventArgs e) => _app.TakeBreak();

    private void OnAbout(object sender, RoutedEventArgs e) => _app.ShowAbout();

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private sealed class ExerciseOption(Exercise exercise, AppSettings settings)
    {
        public string Name => exercise.Name;

        public bool IsOn
        {
            get => !settings.DisabledExercises.Contains(exercise.Id);
            set => settings.DisabledExercises = value
                ? [.. settings.DisabledExercises.Where(id => id != exercise.Id)]
                : [.. settings.DisabledExercises, exercise.Id];
        }
    }
}
