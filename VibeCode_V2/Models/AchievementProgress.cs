namespace VibeCode_V2.Models;

public sealed record AchievementProgress(string Id, string Title, string Description, int Progress, int Goal, bool IsUnlocked, DateTimeOffset? UnlockedAt);
