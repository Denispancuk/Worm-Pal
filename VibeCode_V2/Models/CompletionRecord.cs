namespace VibeCode_V2.Models;

public sealed record CompletionRecord(
    Guid HabitId,
    DateOnly Date,
    int GrantedExperience,
    int GrantedCoins,
    int StreakBonus,
    DateTimeOffset Timestamp,
    int DailyBonusExperience = 0,
    int DailyBonusCoins = 0);
