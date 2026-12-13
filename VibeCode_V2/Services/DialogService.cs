using System.Windows;
using VibeCode_V2.Views;
using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class DialogService : IDialogService
{
    private readonly IProgressService _progressService;

    public DialogService(IProgressService progressService)
    {
        _progressService = progressService;
    }

    public Task ShowSettingsAsync(CancellationToken cancellationToken = default)
    {
        var owner = Application.Current.MainWindow;
        var window = new SettingsWindow(this, _progressService) { Owner = owner };
        window.ShowDialog();
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmProgressResetAsync(CancellationToken cancellationToken = default)
    {
        var window = new ResetConfirmationWindow { Owner = Application.Current.Windows.OfType<SettingsWindow>().FirstOrDefault() ?? Application.Current.MainWindow };
        return Task.FromResult(window.ShowDialog() == true);
    }

    public Task<string?> RequestPetNameAsync(CancellationToken cancellationToken = default)
    {
        var window = new PetNameWindow { Owner = Application.Current.Windows.OfType<SettingsWindow>().FirstOrDefault() ?? Application.Current.MainWindow };
        return Task.FromResult(window.ShowDialog() == true ? window.PetName : null);
    }

    public Task<(string Title, string Category)?> EditHabitAsync(GameTask task, IReadOnlyList<string> categories, CancellationToken cancellationToken = default)
    {
        var window = new EditHabitWindow(task, categories) { Owner = Application.Current.MainWindow };
        return Task.FromResult<(string Title, string Category)?>(window.ShowDialog() == true ? (window.HabitTitle, window.HabitCategory) : null);
    }
}
