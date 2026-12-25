using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace EyeSafe.Views;

/// <summary>Whole-number input with step buttons. The bound setting is responsible for clamping.</summary>
public partial class NumberBox : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(int), typeof(NumberBox),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((NumberBox)d).ShowValue()));

    public NumberBox()
    {
        InitializeComponent();
        ShowValue();
    }

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private void ShowValue() => Input.Text = Value.ToString();

    private void Commit(int value)
    {
        SetCurrentValue(ValueProperty, value);

        // Pick up the clamped value.
        BindingOperations.GetBindingExpression(this, ValueProperty)?.UpdateTarget();
        ShowValue();
    }

    private void CommitText() => Commit(int.TryParse(Input.Text, out var value) ? value : Value);

    private void Step(int change)
    {
        CommitText();
        Commit(Value + change);
    }

    private void OnDecrease(object sender, RoutedEventArgs e) => Step(-1);

    private void OnIncrease(object sender, RoutedEventArgs e) => Step(1);

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e) => CommitText();

    private void OnTextInput(object sender, TextCompositionEventArgs e) => e.Handled = !e.Text.All(char.IsAsciiDigit);

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                CommitText();
                e.Handled = true;
                break;
            case Key.Up:
                Step(1);
                e.Handled = true;
                break;
            case Key.Down:
                Step(-1);
                e.Handled = true;
                break;
        }
    }
}
