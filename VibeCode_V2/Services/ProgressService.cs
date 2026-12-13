using VibeCode_V2.Events;
using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class ProgressService : IProgressService
{
    private const int CurrentFormatVersion = 2;
    private readonly IGameService _gameService;
    private readonly IBackupService _backupService;
    private readonly IXpStrategy _xpStrategy;
    private readonly IAchievementEngine _achievementEngine;
    private readonly IEventAggregator _eventAggregator;
    private readonly SemaphoreSlim _mutex = new(1, 1);
    private bool _loaded;

    public ProgressService(IGameService gameService, IBackupService backupService, IXpStrategy xpStrategy, IAchievementEngine achievementEngine, IEventAggregator eventAggregator)
    {
        _gameService = gameService;
        _backupService = backupService;
        _xpStrategy = xpStrategy;
        _achievementEngine = achievementEngine;
        _eventAggregator = eventAggregator;
    }

    public GameSnapshot Current { get; private set; } = CreateDefault();

    public async Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            if (!_loaded)
            {
                Current = await _gameService.LoadAsync(cancellationToken);
                _loaded = true;
                var today = DateOnly.FromDateTime(DateTime.Today);
                if (today > Current.LastActiveDate)
                {
                    Current = Current with
                    {
                        Tasks = Current.Tasks.Select(task => task with { IsCompleted = false }).ToArray(),
                        Streak = CalculateCurrentStreak(Current.CompletionHistory!.Select(record => record.Date))
                    };
                    await _gameService.SaveAsync(Current, cancellationToken);
                }
            }

            return Current;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<ProgressActionResult> CompleteAsync(Guid habitId, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var taskIndex = FindTaskIndex(habitId);
            if (taskIndex < 0 || Current.Tasks[taskIndex].IsCompleted)
            {
                return new ProgressActionResult(false, "Справу вже виконано або її не знайдено.");
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var previousLevel = GetLevel(Current.Experience);
            var history = Current.CompletionHistory!.ToList();
            var streak = CalculateCurrentStreak(history.Select(record => record.Date).Append(today));
            var totalTasks = Math.Max(1, Current.Tasks.Count);
            var xp = _xpStrategy.Calculate(1, totalTasks, streak);
            var streakBonus = Math.Max(0, xp - 10);
            var coins = 2;
            var dailyBonusExperience = 0;
            var dailyBonusCoins = 0;
            var completedBefore = Current.Tasks.Count(task => task.IsCompleted);
            var completesDay = completedBefore + 1 == Current.Tasks.Count && Current.Tasks.Count > 0;
            if (completesDay)
            {
                dailyBonusExperience = 10;
                dailyBonusCoins = 5;
                xp += dailyBonusExperience;
                coins += dailyBonusCoins;
            }

            var completion = new CompletionRecord(habitId, today, xp, coins, streakBonus, DateTimeOffset.Now, dailyBonusExperience, dailyBonusCoins);
            history.Add(completion);
            var tasks = Current.Tasks.ToArray();
            tasks[taskIndex] = tasks[taskIndex] with { IsCompleted = true };
            Current = Current with
            {
                FormatVersion = CurrentFormatVersion,
                Tasks = tasks,
                Experience = checked(Current.Experience + xp),
                Coins = checked(Current.Coins + coins),
                LastActiveDate = today,
                Streak = CalculateCurrentStreak(history.Select(record => record.Date)),
                BestStreak = Math.Max(Current.BestStreak, CalculateBestStreak(history.Select(record => record.Date))),
                CompletionHistory = history
            };

            var unlockedIds = (Current.UnlockedAchievementIds ?? Array.Empty<string>()).ToHashSet(StringComparer.Ordinal);
            var newlyUnlocked = _achievementEngine.Evaluate(Current)
                .Where(achievement => achievement.Progress >= achievement.Goal && unlockedIds.Add(achievement.Id))
                .Select(achievement => achievement.Id)
                .ToArray();
            var unlockTimestamp = DateTimeOffset.Now;
            var unlocks = (Current.AchievementUnlocks ?? Array.Empty<AchievementUnlock>()).ToList();
            unlocks.AddRange(newlyUnlocked.Select(id => new AchievementUnlock(id, unlockTimestamp)));
            Current = Current with { UnlockedAchievementIds = unlockedIds.ToArray(), AchievementUnlocks = unlocks };

            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new HabitCompleted(habitId, today, xp, coins));
            foreach (var achievementId in newlyUnlocked)
            {
                _eventAggregator.Publish(new AchievementUnlocked(achievementId, unlockTimestamp));
            }
            PublishLevelChange(previousLevel);
            return new ProgressActionResult(true, "Справу виконано.", xp, coins);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<ProgressActionResult> UndoAsync(Guid habitId, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var taskIndex = FindTaskIndex(habitId);
            var today = DateOnly.FromDateTime(DateTime.Today);
            var history = Current.CompletionHistory!.ToList();
            var completionIndex = history.FindLastIndex(record => record.HabitId == habitId && record.Date == today);
            if (taskIndex < 0 || !Current.Tasks[taskIndex].IsCompleted || completionIndex < 0)
            {
                return new ProgressActionResult(false, "Виконання цієї справи не знайдено.");
            }

            var target = history[completionIndex];
            var bonusIndex = history.FindLastIndex(record => record.Date == today && (record.DailyBonusExperience > 0 || record.DailyBonusCoins > 0));
            var bonusRecord = bonusIndex >= 0 ? history[bonusIndex] : null;
            var reversedExperience = target.GrantedExperience;
            var reversedCoins = target.GrantedCoins;
            if (bonusRecord is not null && bonusIndex != completionIndex)
            {
                reversedExperience += bonusRecord.DailyBonusExperience;
                reversedCoins += bonusRecord.DailyBonusCoins;
            }

            if (Current.Coins < reversedCoins)
            {
                return new ProgressActionResult(false, "Неможливо скасувати: монети вже витрачено");
            }

            var previousLevel = GetLevel(Current.Experience);
            history.RemoveAt(completionIndex);
            if (bonusRecord is not null && bonusIndex != completionIndex)
            {
                var adjustedBonusIndex = bonusIndex > completionIndex ? bonusIndex - 1 : bonusIndex;
                history[adjustedBonusIndex] = bonusRecord with
                {
                    GrantedExperience = Math.Max(0, bonusRecord.GrantedExperience - bonusRecord.DailyBonusExperience),
                    GrantedCoins = Math.Max(0, bonusRecord.GrantedCoins - bonusRecord.DailyBonusCoins),
                    DailyBonusExperience = 0,
                    DailyBonusCoins = 0
                };
            }

            var tasks = Current.Tasks.ToArray();
            tasks[taskIndex] = tasks[taskIndex] with { IsCompleted = false };
            var currentStreak = CalculateCurrentStreak(history.Select(record => record.Date));
            Current = Current with
            {
                Tasks = tasks,
                Experience = Math.Max(0, Current.Experience - reversedExperience),
                Coins = Current.Coins - reversedCoins,
                Streak = currentStreak,
                BestStreak = Math.Max(Current.BestStreak, CalculateBestStreak(history.Select(record => record.Date))),
                CompletionHistory = history
            };

            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new HabitUncompleted(habitId, today, reversedExperience, reversedCoins));
            PublishLevelChange(previousLevel);
            return new ProgressActionResult(true, "Виконання скасовано.", reversedExperience, reversedCoins);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<GameTask> AddHabitAsync(string title, string category, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var task = new GameTask(Guid.NewGuid(), title.Trim(), string.IsNullOrWhiteSpace(category) ? "Особисте" : category.Trim(), false);
            Current = Current with { Tasks = Current.Tasks.Append(task).ToArray() };
            await _gameService.SaveAsync(Current, cancellationToken);
            return task;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<bool> UpdateHabitAsync(Guid habitId, string title, string category, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var index = FindTaskIndex(habitId);
            if (index < 0)
            {
                return false;
            }

            var tasks = Current.Tasks.ToArray();
            tasks[index] = tasks[index] with { Title = title.Trim(), Category = string.IsNullOrWhiteSpace(category) ? "Особисте" : category.Trim() };
            Current = Current with { Tasks = tasks };
            await _gameService.SaveAsync(Current, cancellationToken);
            return true;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<bool> DeleteHabitAsync(Guid habitId, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var index = FindTaskIndex(habitId);
            if (index < 0)
            {
                return false;
            }

            var tasks = Current.Tasks.Where(task => task.Id != habitId).ToArray();
            Current = Current with { Tasks = tasks };
            await _gameService.SaveAsync(Current, cancellationToken);
            return true;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task SetPetNameAsync(string petName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(petName);
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            Current = Current with { PetName = petName.Trim() };
            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new PetNameChanged(Current.PetName));
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<ProgressActionResult> PurchaseItemAsync(string itemId, int price, int requiredLevel, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            if (GetLevel(Current.Experience) < requiredLevel)
            {
                return new ProgressActionResult(false, $"Потрібен рівень {requiredLevel}.");
            }

            if (Current.Inventory!.Contains(itemId, StringComparer.Ordinal))
            {
                return new ProgressActionResult(false, "Предмет уже придбано.");
            }

            if (Current.Coins < price)
            {
                return new ProgressActionResult(false, "Недостатньо монет.");
            }

            Current = Current with { Coins = Current.Coins - price, Inventory = Current.Inventory.Append(itemId).ToArray() };
            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new ShopChanged(itemId, Current.Coins, true, false));
            return new ProgressActionResult(true, "Предмет придбано.", 0, -price);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<bool> EquipItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            if (!Current.Inventory!.Contains(itemId, StringComparer.Ordinal))
            {
                return false;
            }

            Current = Current with { EquippedItems = Current.EquippedItems!.Append(itemId).Distinct(StringComparer.Ordinal).ToArray() };
            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new ShopChanged(itemId, Current.Coins, false, true));
            return true;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<bool> UnequipItemAsync(string itemId, CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            var equipped = Current.EquippedItems!.Where(id => !string.Equals(id, itemId, StringComparison.Ordinal)).ToArray();
            if (equipped.Length == Current.EquippedItems.Count)
            {
                return false;
            }

            Current = Current with { EquippedItems = equipped };
            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new ShopChanged(itemId, Current.Coins, false, false));
            return true;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<GameSnapshot> ResetAsync(CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync(cancellationToken);
        await _mutex.WaitAsync(cancellationToken);
        try
        {
            await _backupService.CreateBackupAsync(cancellationToken);
            Current = CreateDefault() with { Theme = Current.Theme, SoundEnabled = Current.SoundEnabled };
            await _gameService.SaveAsync(Current, cancellationToken);
            _eventAggregator.Publish(new ProgressReset(DateTimeOffset.Now));
            return Current;
        }
        finally
        {
            _mutex.Release();
        }
    }

    private async Task EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        if (!_loaded)
        {
            await LoadAsync(cancellationToken);
        }
    }

    private int FindTaskIndex(Guid habitId)
    {
        for (var index = 0; index < Current.Tasks.Count; index++)
        {
            if (Current.Tasks[index].Id == habitId)
            {
                return index;
            }
        }

        return -1;
    }

    private void PublishLevelChange(int previousLevel)
    {
        var currentLevel = GetLevel(Current.Experience);
        if (previousLevel != currentLevel)
        {
            _eventAggregator.Publish(new LevelChanged(previousLevel, currentLevel));
        }
    }

    private static int GetLevel(int experience) => experience switch
    {
        < 100 => 1,
        < 300 => 2,
        < 600 => 3,
        < 1000 => 4,
        _ => 5
    };

    private static int CalculateCurrentStreak(IEnumerable<DateOnly> dates)
    {
        var orderedDates = dates.Distinct().OrderByDescending(date => date).ToArray();
        if (orderedDates.Length == 0)
        {
            return 0;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var expected = orderedDates[0] == today ? today : today.AddDays(-1);
        if (orderedDates[0] != expected)
        {
            return 0;
        }

        var streak = 0;
        foreach (var date in orderedDates)
        {
            if (date != expected)
            {
                break;
            }

            streak++;
            expected = expected.AddDays(-1);
        }

        return streak;
    }

    private static int CalculateBestStreak(IEnumerable<DateOnly> dates)
    {
        var orderedDates = dates.Distinct().OrderBy(date => date).ToArray();
        var best = 0;
        var current = 0;
        DateOnly? previous = null;
        foreach (var date in orderedDates)
        {
            current = previous is not null && date.DayNumber - previous.Value.DayNumber == 1 ? current + 1 : 1;
            best = Math.Max(best, current);
            previous = date;
        }

        return best;
    }

    private static GameSnapshot CreateDefault() => new(
        CurrentFormatVersion,
        [
            new GameTask(Guid.NewGuid(), "Зробити зарядку", "Здоров’я", false),
            new GameTask(Guid.NewGuid(), "Прочитати 10 сторінок", "Навчання", false),
            new GameTask(Guid.NewGuid(), "Навести лад на столі", "Дім", false),
            new GameTask(Guid.NewGuid(), "Випити води", "Здоров’я", false),
            new GameTask(Guid.NewGuid(), "Написати близькій людині", "Стосунки", false)
        ],
        0,
        0,
        DateOnly.FromDateTime(DateTime.Today),
        0,
        Array.Empty<CompletionRecord>(),
        Array.Empty<string>(),
        Array.Empty<string>(),
        Array.Empty<string>(),
        0);
}
