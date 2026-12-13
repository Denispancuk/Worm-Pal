using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class ShopService : IShopService
{
    private static readonly IReadOnlyList<ShopCatalogItem> Catalog =
    [
        new("hat-knit", "В’язана шапка", "Капелюхи", 20, 1),
        new("hat-beret", "Берет", "Капелюхи", 35, 2),
        new("hat-crown", "Корона", "Капелюхи", 80, 4),
        new("hat-halo", "Аура", "Капелюхи", 120, 5),
        new("glasses-round", "Круглі окуляри", "Окуляри", 25, 1),
        new("glasses-square", "Квадратні окуляри", "Окуляри", 35, 2),
        new("glasses-star", "Зіркові окуляри", "Окуляри", 55, 3),
        new("glasses-gold", "Золоті окуляри", "Окуляри", 85, 4),
        new("scarf-blue", "Синій шарф", "Шарфи", 20, 1),
        new("scarf-red", "Червоний шарф", "Шарфи", 30, 2),
        new("scarf-wool", "Вовняний шарф", "Шарфи", 45, 3),
        new("scarf-silk", "Шовковий шарф", "Шарфи", 75, 4),
        new("color-lilac", "Лавандовий колір", "Кольори", 30, 1),
        new("color-sky", "Небесний колір", "Кольори", 40, 2),
        new("color-rose", "Рожевий колір", "Кольори", 60, 3),
        new("color-gold", "Золотий колір", "Кольори", 100, 5)
    ];

    private readonly IProgressService _progressService;

    public ShopService(IProgressService progressService)
    {
        _progressService = progressService;
    }

    public IReadOnlyList<ShopItem> GetItems(GameSnapshot state)
    {
        var inventory = state.Inventory ?? Array.Empty<string>();
        var equipped = state.EquippedItems ?? Array.Empty<string>();
        var level = GetLevel(state.Experience);
        return Catalog.Select(item => new ShopItem(item.Id, item.Name, item.Category, item.Price, item.RequiredLevel, inventory.Contains(item.Id), equipped.Contains(item.Id), level >= item.RequiredLevel)).ToArray();
    }

    public Task<ProgressActionResult> PurchaseAsync(string itemId, CancellationToken cancellationToken = default)
    {
        var item = Find(itemId);
        return _progressService.PurchaseItemAsync(item.Id, item.Price, item.RequiredLevel, cancellationToken);
    }

    public Task<bool> EquipAsync(string itemId, CancellationToken cancellationToken = default)
    {
        Find(itemId);
        return _progressService.EquipItemAsync(itemId, cancellationToken);
    }

    public Task<bool> UnequipAsync(string itemId, CancellationToken cancellationToken = default)
    {
        Find(itemId);
        return _progressService.UnequipItemAsync(itemId, cancellationToken);
    }

    private static ShopCatalogItem Find(string itemId) => Catalog.FirstOrDefault(item => item.Id == itemId)
        ?? throw new KeyNotFoundException("Предмет крамниці не знайдено.");

    private static int GetLevel(int experience) => experience switch
    {
        < 100 => 1,
        < 300 => 2,
        < 600 => 3,
        < 1000 => 4,
        _ => 5
    };

    private sealed record ShopCatalogItem(string Id, string Name, string Category, int Price, int RequiredLevel);
}
