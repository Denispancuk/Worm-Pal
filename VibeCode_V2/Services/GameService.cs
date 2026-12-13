using System.IO;
using System.Text.Json;
using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public sealed class GameService : IGameService
{
    private const int CurrentFormatVersion = 2;
    private readonly string _savePath;
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public GameService() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HrobakDrug", "save.json"))
    {
    }

    public GameService(string savePath)
    {
        _savePath = savePath;
    }

    public async Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_savePath))
        {
            return CreateNewGame();
        }

        try
        {
            await using var stream = File.OpenRead(_savePath);
            var snapshot = await JsonSerializer.DeserializeAsync(stream, GameJsonContext.Default.GameSnapshot, cancellationToken);
            return snapshot is null ? CreateNewGame() : Migrate(snapshot);
        }
        catch (JsonException)
        {
            var backupPath = _savePath + ".bak";
            if (File.Exists(backupPath))
            {
                try
                {
                    await using var backup = File.OpenRead(backupPath);
                    var recovered = await JsonSerializer.DeserializeAsync(backup, GameJsonContext.Default.GameSnapshot, cancellationToken);
                    if (recovered is not null)
                    {
                        return Migrate(recovered);
                    }
                }
                catch (JsonException)
                {
                }
            }

            return CreateNewGame();
        }
    }

    public async Task SaveAsync(GameSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        await _saveLock.WaitAsync(cancellationToken);
        try
        {
            var directory = Path.GetDirectoryName(_savePath)!;
            Directory.CreateDirectory(directory);
            var temporaryPath = _savePath + ".tmp";
            await using (var stream = File.Create(temporaryPath))
            {
                var normalized = snapshot with
                {
                    FormatVersion = CurrentFormatVersion,
                    CompletionHistory = snapshot.CompletionHistory ?? Array.Empty<CompletionRecord>(),
                    UnlockedAchievementIds = snapshot.UnlockedAchievementIds ?? Array.Empty<string>(),
                    Inventory = snapshot.Inventory ?? Array.Empty<string>(),
                    EquippedItems = snapshot.EquippedItems ?? Array.Empty<string>(),
                    AchievementUnlocks = snapshot.AchievementUnlocks ?? Array.Empty<AchievementUnlock>()
                };
                await JsonSerializer.SerializeAsync(stream, normalized, GameJsonContext.Default.GameSnapshot, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            if (File.Exists(_savePath))
            {
                File.Copy(_savePath, _savePath + ".bak", true);
                File.Move(temporaryPath, _savePath, true);
            }
            else
            {
                File.Move(temporaryPath, _savePath);
            }
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private static GameSnapshot Migrate(GameSnapshot snapshot)
    {
        var tasks = snapshot.Tasks ?? Array.Empty<GameTask>();
        var history = snapshot.CompletionHistory ?? BuildLegacyHistory(snapshot, tasks);
        return snapshot with
        {
            FormatVersion = CurrentFormatVersion,
            Tasks = tasks,
            Experience = Math.Max(0, snapshot.Experience),
            Coins = Math.Max(0, snapshot.Coins),
            Streak = Math.Max(0, snapshot.Streak),
            BestStreak = Math.Max(snapshot.BestStreak, snapshot.Streak),
            CompletionHistory = history,
            UnlockedAchievementIds = snapshot.UnlockedAchievementIds ?? Array.Empty<string>(),
            Inventory = snapshot.Inventory ?? Array.Empty<string>(),
            EquippedItems = snapshot.EquippedItems ?? Array.Empty<string>(),
            AchievementUnlocks = snapshot.AchievementUnlocks ?? Array.Empty<AchievementUnlock>()
        };
    }

    private static IReadOnlyList<CompletionRecord> BuildLegacyHistory(GameSnapshot snapshot, IReadOnlyList<GameTask> tasks)
    {
        var completedTasks = tasks.Where(task => task.IsCompleted).ToArray();
        if (completedTasks.Length == 0)
        {
            return Array.Empty<CompletionRecord>();
        }

        var experiencePerTask = Math.Max(0, snapshot.Experience) / completedTasks.Length;
        var experienceRemainder = Math.Max(0, snapshot.Experience) % completedTasks.Length;
        var coinsPerTask = Math.Max(0, snapshot.Coins) / completedTasks.Length;
        var coinsRemainder = Math.Max(0, snapshot.Coins) % completedTasks.Length;
        return completedTasks.Select((task, index) => new CompletionRecord(
            task.Id,
            snapshot.LastActiveDate,
            experiencePerTask + (index < experienceRemainder ? 1 : 0),
            coinsPerTask + (index < coinsRemainder ? 1 : 0),
            0,
            new DateTimeOffset(snapshot.LastActiveDate.ToDateTime(TimeOnly.MinValue), TimeZoneInfo.Local.GetUtcOffset(snapshot.LastActiveDate.ToDateTime(TimeOnly.MinValue))))).ToArray();
    }

    private static GameSnapshot CreateNewGame() => new(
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
        0);
}
