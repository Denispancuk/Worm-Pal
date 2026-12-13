using System.Windows;

namespace VibeCode_V2.Views;

public partial class PetNameWindow : Window
{
    public PetNameWindow()
    {
        InitializeComponent();
        NameInput.Focus();
    }

    public string PetName => NameInput.Text.Trim();

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(PetName))
        {
            DialogResult = true;
        }
    }
}
