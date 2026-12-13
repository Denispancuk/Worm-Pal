namespace VibeCode_V2.Events;

public sealed record ShopChanged(string ItemId, int Coins, bool Purchased, bool Equipped);
