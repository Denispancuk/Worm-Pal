using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class StatisticsService : IStatisticsService
{
    public StatisticsSnapshot Calculate(GameSnapshot state, int days)
    {
        if (days is not (7 or 30 or 90))
        {
            throw new ArgumentOutOfRangeException(nameof(days));
        }

        var history = state.CompletionHistory ?? Array.Empty<CompletionRecord>();
        var start = DateOnly.FromDateTime(DateTime.Today).AddDays(-(days - 1));
        var recentHistory = history.Where(record => record.Date >= start).ToArray();
        var dailyCounts = Enumerable.Range(0, days)
            .Select(offset =>
            {
                var date = start.AddDays(offset);
                return new DailyCompletionStat(date, recentHistory.Count(record => record.Date == date));
            })
            .ToArray();
        var heatmapStart = DateOnly.FromDateTime(DateTime.Today).AddDays(-83);
        var heatmapCounts = Enumerable.Range(0, 84)
            .Select(offset =>
            {
                var date = heatmapStart.AddDays(offset);
                return new DailyCompletionStat(date, history.Count(record => record.Date == date));
            })
            .ToArray();
        var categories = state.Tasks.ToDictionary(task => task.Id, task => task.Category);
        var categoryCounts = recentHistory
            .GroupBy(record => categories.GetValueOrDefault(record.HabitId, "²םרו"), StringComparer.OrdinalIgnoreCase)
            .Select(group => new CategoryCompletionStat(group.Key, group.Count()))
            .OrderByDescending(item => item.Count)
            .ToArray();

        return new StatisticsSnapshot(
            history.Count,
            state.Streak,
            state.BestStreak,
            state.Experience,
            history.Select(record => record.Date).Distinct().Count(),
            dailyCounts,
            categoryCounts,
            heatmapCounts);
    }
}
