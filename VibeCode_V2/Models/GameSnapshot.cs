namespace VibeCode_V2.Models;

public sealed record GameSnapshot(
    int FormatVersion,
    IReadOnlyList<GameTask> Tasks,
    int Experience,
    int Coins,
    DateOnly LastActiveDate,
    int Streak,
    IReadOnlyList<CompletionRecord>? CompletionHistory = null,
    IReadOnlyList<string>? UnlockedAchievementIds = null,
    IReadOnlyList<string>? Inventory = null,
    IReadOnlyList<string>? EquippedItems = null,
    int BestStreak = 0,
    string Theme = "Night",
    bool SoundEnabled = true,
    string? PetName = null,
    IReadOnlyList<AchievementUnlock>? AchievementUnlocks = null);
