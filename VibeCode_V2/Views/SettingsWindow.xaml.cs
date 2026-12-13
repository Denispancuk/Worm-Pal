using System.Windows;
using VibeCode_V2.Services;

namespace VibeCode_V2.Views;

public partial class SettingsWindow : Window
{
    private readonly IDialogService _dialogService;
    private readonly IProgressService _progressService;
    private bool _isResetting;

    public SettingsWindow(IDialogService dialogService, IProgressService progressService)
    {
        InitializeComponent();
        _dialogService = dialogService;
        _progressService = progressService;
    }

    private async void OnResetProgressClick(object sender, RoutedEventArgs e)
    {
        if (_isResetting || !await _dialogService.ConfirmProgressResetAsync())
        {
            return;
        }

        _isResetting = true;
        try
        {
            await _progressService.ResetAsync();
            var petName = await _dialogService.RequestPetNameAsync();
            if (!string.IsNullOrWhiteSpace(petName))
            {
                await _progressService.SetPetNameAsync(petName);
            }

            Close();
        }
        finally
        {
            _isResetting = false;
        }
    }
}
