using VibeCode_V2.Events;
using VibeCode_V2.Models;
using VibeCode_V2.Services;
using Xunit;

namespace VibeCode_V2.Tests;

public sealed class ProgressServiceTests
{
    [Fact]
    public async Task UndoRestoresExperienceAndCoinsExactly()
    {
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", false);
        var game = new MemoryGameService(CreateSnapshot([habit]));
        var progress = CreateProgressService(game);
        await progress.LoadAsync();
        var completed = await progress.CompleteAsync(habit.Id);
        var experienceAfterComplete = progress.Current.Experience;
        var coinsAfterComplete = progress.Current.Coins;

        var undone = await progress.UndoAsync(habit.Id);

        Assert.True(completed.Success);
        Assert.True(undone.Success);
        Assert.Equal(0, progress.Current.Experience);
        Assert.Equal(0, progress.Current.Coins);
        Assert.Equal(experienceAfterComplete, undone.GrantedExperience);
        Assert.Equal(coinsAfterComplete, undone.GrantedCoins);
    }

    [Fact]
    public async Task UndoCanMoveBackAcrossLevelBoundary()
    {
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", false);
        var game = new MemoryGameService(CreateSnapshot([habit]) with { Experience = 90 });
        var progress = CreateProgressService(game);
        await progress.LoadAsync();
        await progress.CompleteAsync(habit.Id);

        Assert.True(progress.Current.Experience >= 100);

        var undone = await progress.UndoAsync(habit.Id);

        Assert.True(undone.Success);
        Assert.Equal(90, progress.Current.Experience);
    }

    [Fact]
    public async Task UndoIsBlockedWhenGrantedCoinsHaveBeenSpent()
    {
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", false);
        var game = new MemoryGameService(CreateSnapshot([habit]));
        var progress = CreateProgressService(game);
        await progress.LoadAsync();
        await progress.CompleteAsync(habit.Id);
        game.State = game.State with { Coins = 0 };
        var reloaded = CreateProgressService(game);
        await reloaded.LoadAsync();

        var result = await reloaded.UndoAsync(habit.Id);

        Assert.False(result.Success);
        Assert.Equal("Неможливо скасувати: монети вже витрачено", result.Message);
        Assert.True(reloaded.Current.Tasks[0].IsCompleted);
    }

    [Fact]
    public async Task RepeatedCompletionAndUndoCyclesHaveZeroNetGain()
    {
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", false);
        var game = new MemoryGameService(CreateSnapshot([habit]));
        var progress = CreateProgressService(game);
        await progress.LoadAsync();

        for (var index = 0; index < 5; index++)
        {
            Assert.True((await progress.CompleteAsync(habit.Id)).Success);
            Assert.True((await progress.UndoAsync(habit.Id)).Success);
        }

        Assert.Equal(0, progress.Current.Experience);
        Assert.Equal(0, progress.Current.Coins);
        Assert.Empty(progress.Current.CompletionHistory!);
    }

    [Fact]
    public async Task UndoRecalculatesStreakFromRemainingCompletionDates()
    {
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", false);
        var previousRecord = new CompletionRecord(Guid.NewGuid(), yesterday, 10, 2, 0, DateTimeOffset.Now.AddDays(-1));
        var initial = CreateSnapshot([habit]) with { CompletionHistory = [previousRecord], LastActiveDate = yesterday, Streak = 1 };
        var progress = CreateProgressService(new MemoryGameService(initial));
        await progress.LoadAsync();
        await progress.CompleteAsync(habit.Id);

        Assert.Equal(2, progress.Current.Streak);
        await progress.UndoAsync(habit.Id);

        Assert.Equal(1, progress.Current.Streak);
    }

    [Fact]
    public async Task ResetRestoresDefaultsAndCreatesBackup()
    {
        var habit = new GameTask(Guid.NewGuid(), "Читання", "Навчання", true);
        var existing = CreateSnapshot([habit]) with { Experience = 120, Coins = 20, Inventory = ["hat"] };
        var backup = new RecordingBackupService();
        var progress = new ProgressService(new MemoryGameService(existing), backup, new DailyXpStrategy(), new AchievementEngine(), new EventAggregator());
        await progress.LoadAsync();

        var state = await progress.ResetAsync();

        Assert.Equal(1, backup.CreatedCount);
        Assert.Equal(5, state.Tasks.Count);
        Assert.Equal(0, state.Experience);
        Assert.Equal(0, state.Coins);
        Assert.Empty(state.CompletionHistory!);
        Assert.Empty(state.Inventory!);
    }

    private static ProgressService CreateProgressService(MemoryGameService game) =>
        new(game, new RecordingBackupService(), new DailyXpStrategy(), new AchievementEngine(), new EventAggregator());

    private static GameSnapshot CreateSnapshot(IReadOnlyList<GameTask> tasks) => new(
        2,
        tasks,
        0,
        0,
        DateOnly.FromDateTime(DateTime.Today),
        0,
        Array.Empty<CompletionRecord>(),
        Array.Empty<string>(),
        Array.Empty<string>(),
        Array.Empty<string>());

    private sealed class MemoryGameService(GameSnapshot state) : IGameService
    {
        public GameSnapshot State { get; set; } = state;

        public Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(State);

        public Task SaveAsync(GameSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            State = snapshot;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingBackupService : IBackupService
    {
        public int CreatedCount { get; private set; }

        public Task<string?> CreateBackupAsync(CancellationToken cancellationToken = default)
        {
            CreatedCount++;
            return Task.FromResult<string?>(null);
        }
    }
}
