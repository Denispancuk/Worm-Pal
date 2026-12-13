using System.Windows;

namespace VibeCode_V2.Views;

public partial class ResetConfirmationWindow : Window
{
    public ResetConfirmationWindow()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => CancelButton.Focus();

    private void OnConfirmationTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        ConfirmButton.IsEnabled = string.Equals(ConfirmationText.Text, "— »Õ”“»", StringComparison.Ordinal);
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (ConfirmButton.IsEnabled)
        {
            DialogResult = true;
        }
    }
}
