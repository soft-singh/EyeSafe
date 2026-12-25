using System.Windows;

namespace EyeSafe.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"Version {App.Version}";
    }

    private void OnOk(object sender, RoutedEventArgs e) => Close();
}
