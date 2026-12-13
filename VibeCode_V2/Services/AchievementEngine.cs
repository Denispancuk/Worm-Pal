using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class AchievementEngine : IAchievementEngine
{
    private static readonly IReadOnlyList<AchievementDefinition> Definitions =
    [
        new("first-step", "Перший крок", "Виконайте першу справу", AchievementMetric.Completions, 1),
        new("five-done", "Ритм", "Виконайте 5 справ", AchievementMetric.Completions, 5),
        new("twenty-five-done", "Послідовність", "Виконайте 25 справ", AchievementMetric.Completions, 25),
        new("hundred-done", "Майстер плану", "Виконайте 100 справ", AchievementMetric.Completions, 100),
        new("full-day", "Повний день", "Виконайте всі справи за день", AchievementMetric.FullDays, 1),
        new("seven-full-days", "Сім сильних днів", "Завершіть 7 повних днів", AchievementMetric.FullDays, 7),
        new("thirty-full-days", "Місяць прогресу", "Завершіть 30 повних днів", AchievementMetric.FullDays, 30),
        new("three-streak", "Три дні поспіль", "Досягніть серії у 3 дні", AchievementMetric.Streak, 3),
        new("seven-streak", "Тижневий темп", "Досягніть серії у 7 днів", AchievementMetric.Streak, 7),
        new("thirty-streak", "Місячна серія", "Досягніть серії у 30 днів", AchievementMetric.Streak, 30),
        new("seven-active", "Активний тиждень", "Будьте активні 7 різних днів", AchievementMetric.ActiveDays, 7),
        new("ten-categories", "Різноманіття", "Виконайте справи у 5 категоріях", AchievementMetric.Categories, 5)
    ];

    public IReadOnlyList<AchievementProgress> Evaluate(GameSnapshot state)
    {
        var history = state.CompletionHistory ?? Array.Empty<CompletionRecord>();
        var metrics = new Dictionary<AchievementMetric, int>
        {
            [AchievementMetric.Completions] = history.Count,
            [AchievementMetric.FullDays] = history.Where(record => record.DailyBonusExperience > 0).Select(record => record.Date).Distinct().Count(),
            [AchievementMetric.Streak] = state.BestStreak,
            [AchievementMetric.ActiveDays] = history.Select(record => record.Date).Distinct().Count(),
            [AchievementMetric.Categories] = state.Tasks.Where(task => history.Any(record => record.HabitId == task.Id)).Select(task => task.Category).Distinct(StringComparer.OrdinalIgnoreCase).Count()
        };
        var unlocked = state.UnlockedAchievementIds ?? Array.Empty<string>();
        var unlockDates = state.AchievementUnlocks?.ToDictionary(item => item.Id, item => item.Timestamp, StringComparer.Ordinal) ?? new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        return Definitions.Select(definition =>
        {
            var progress = metrics[definition.Metric];
            var isUnlocked = unlocked.Contains(definition.Id, StringComparer.Ordinal);
            return new AchievementProgress(definition.Id, definition.Title, definition.Description, Math.Min(progress, definition.Goal), definition.Goal, isUnlocked, unlockDates.GetValueOrDefault(definition.Id));
        }).ToArray();
    }

    private sealed record AchievementDefinition(string Id, string Title, string Description, AchievementMetric Metric, int Goal);

    private enum AchievementMetric
    {
        Completions,
        FullDays,
        Streak,
        ActiveDays,
        Categories
    }
}
