namespace VibeCode_V2.Models;

public sealed record DailyCompletionStat(DateOnly Date, int Count);
public sealed record CategoryCompletionStat(string Category, int Count);
public sealed record StatisticsSnapshot(int TotalCompleted, int CurrentStreak, int BestStreak, int TotalExperience, int ActiveDays, IReadOnlyList<DailyCompletionStat> DailyCounts, IReadOnlyList<CategoryCompletionStat> CategoryCounts, IReadOnlyList<DailyCompletionStat> HeatmapCounts);
