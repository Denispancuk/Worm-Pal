using System.Text.Json;
using VibeCode_V2.Models;
using VibeCode_V2.Services;
using Xunit;

namespace VibeCode_V2.Tests;

public sealed class GameServiceMigrationTests
{
    [Fact]
    public async Task LegacyCompletedTasksMigrateToCompletionRecordsWithoutChangingBalances()
    {
        var directory = Path.Combine(Path.GetTempPath(), "HrobakDrug.Migration.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var savePath = Path.Combine(directory, "save.json");
        var tasks = new[]
        {
            new GameTask(Guid.NewGuid(), "Читання", "Навчання", true),
            new GameTask(Guid.NewGuid(), "Прогулянка", "Здоров’я", true)
        };
        var legacy = new GameSnapshot(1, tasks, 25, 5, DateOnly.FromDateTime(DateTime.Today), 2);
        await File.WriteAllTextAsync(savePath, JsonSerializer.Serialize(legacy));

        try
        {
            var migrated = await new GameService(savePath).LoadAsync();

            Assert.Equal(2, migrated.FormatVersion);
            Assert.Equal(2, migrated.CompletionHistory!.Count);
            Assert.Equal(25, migrated.CompletionHistory.Sum(record => record.GrantedExperience));
            Assert.Equal(5, migrated.CompletionHistory.Sum(record => record.GrantedCoins));
            Assert.Equal(25, migrated.Experience);
            Assert.Equal(5, migrated.Coins);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
