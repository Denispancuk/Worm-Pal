using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public interface IProgressService
{
    GameSnapshot Current { get; }
    Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default);
    Task<ProgressActionResult> CompleteAsync(Guid habitId, CancellationToken cancellationToken = default);
    Task<ProgressActionResult> UndoAsync(Guid habitId, CancellationToken cancellationToken = default);
    Task<GameTask> AddHabitAsync(string title, string category, CancellationToken cancellationToken = default);
    Task<bool> UpdateHabitAsync(Guid habitId, string title, string category, CancellationToken cancellationToken = default);
    Task<bool> DeleteHabitAsync(Guid habitId, CancellationToken cancellationToken = default);
    Task SetPetNameAsync(string petName, CancellationToken cancellationToken = default);
    Task<ProgressActionResult> PurchaseItemAsync(string itemId, int price, int requiredLevel, CancellationToken cancellationToken = default);
    Task<bool> EquipItemAsync(string itemId, CancellationToken cancellationToken = default);
    Task<bool> UnequipItemAsync(string itemId, CancellationToken cancellationToken = default);
    Task<GameSnapshot> ResetAsync(CancellationToken cancellationToken = default);
}
