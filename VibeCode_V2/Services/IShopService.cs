using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public interface IShopService
{
    IReadOnlyList<ShopItem> GetItems(GameSnapshot state);
    Task<ProgressActionResult> PurchaseAsync(string itemId, CancellationToken cancellationToken = default);
    Task<bool> EquipAsync(string itemId, CancellationToken cancellationToken = default);
    Task<bool> UnequipAsync(string itemId, CancellationToken cancellationToken = default);
}
