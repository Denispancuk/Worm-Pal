namespace VibeCode_V2.Services;

using VibeCode_V2.Models;

public interface IDialogService
{
    Task ShowSettingsAsync(CancellationToken cancellationToken = default);
    Task<bool> ConfirmProgressResetAsync(CancellationToken cancellationToken = default);
    Task<string?> RequestPetNameAsync(CancellationToken cancellationToken = default);
    Task<(string Title, string Category)?> EditHabitAsync(GameTask task, IReadOnlyList<string> categories, CancellationToken cancellationToken = default);
}
