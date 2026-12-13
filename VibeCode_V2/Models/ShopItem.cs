namespace VibeCode_V2.Models;

public sealed record ShopItem(string Id, string Name, string Category, int Price, int RequiredLevel, bool IsOwned, bool IsEquipped, bool IsLevelUnlocked = true)
{
    public string ActionLabel => !IsOwned ? "Купити" : IsEquipped ? "Зняти" : "Одягнути";
    public string ActionTooltip => IsOwned ? ActionLabel : RequiredLevel > 1 ? $"Потрібен рівень {RequiredLevel}" : $"Ціна: {Price} монет";
    public bool CanPurchase => IsOwned || IsLevelUnlocked;
}
