using VibeCode_V2.Models;
using VibeCode_V2.Services;
using Xunit;

namespace VibeCode_V2.Tests;

public sealed class StatisticsServiceTests
{
    [Fact]
    public void CalculateBuildsDailyCategoryAndSummaryTotalsFromHistory()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", true);
        var history = new[]
        {
            new CompletionRecord(habit.Id, today, 10, 2, 0, DateTimeOffset.Now),
            new CompletionRecord(habit.Id, today.AddDays(-1), 12, 2, 2, DateTimeOffset.Now.AddDays(-1))
        };
        var state = new GameSnapshot(2, [habit], 22, 4, today, 2, history, [], [], [], 2);

        var result = new StatisticsService().Calculate(state, 30);

        Assert.Equal(2, result.TotalCompleted);
        Assert.Equal(2, result.ActiveDays);
        Assert.Equal(1, result.DailyCounts[^1].Count);
        Assert.Equal("Навчання", Assert.Single(result.CategoryCounts).Category);
        Assert.Equal(84, result.HeatmapCounts.Count);
    }
}
