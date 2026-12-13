using VibeCode_V2.Events;
using VibeCode_V2.Models;
using VibeCode_V2.Services;
using Xunit;

namespace VibeCode_V2.Tests;

public sealed class ShopServiceTests
{
    [Fact]
    public async Task PurchasePersistsCoinsAndInventory()
    {
        var game = new MemoryGameService(new GameSnapshot(2, [], 0, 100, DateOnly.FromDateTime(DateTime.Today), 0, [], [], [], []));
        var progress = new ProgressService(game, new MemoryBackupService(), new DailyXpStrategy(), new AchievementEngine(), new EventAggregator());
        await progress.LoadAsync();
        var shop = new ShopService(progress);

        var result = await shop.PurchaseAsync("hat-knit");

        Assert.True(result.Success);
        Assert.Equal(80, progress.Current.Coins);
        Assert.Contains("hat-knit", progress.Current.Inventory!);
    }

    [Fact]
    public async Task CatalogContainsFourItemsPerCategoryAndLevelLocks()
    {
        var state = new GameSnapshot(2, [], 0, 1000, DateOnly.FromDateTime(DateTime.Today), 0, [], [], [], []);
        var game = new MemoryGameService(state);
        var progress = new ProgressService(game, new MemoryBackupService(), new DailyXpStrategy(), new AchievementEngine(), new EventAggregator());
        var shop = new ShopService(progress);
        await progress.LoadAsync();
        var items = shop.GetItems(progress.Current);

        Assert.Equal(16, items.Count);
        Assert.All(items.GroupBy(item => item.Category), category => Assert.Equal(4, category.Count()));
        Assert.Contains(shop.GetItems(progress.Current with { Experience = 0 }), item => item.RequiredLevel > 1 && !item.IsLevelUnlocked);
    }

    private sealed class MemoryGameService(GameSnapshot state) : IGameService
    {
        public GameSnapshot State { get; private set; } = state;
        public Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(State);
        public Task SaveAsync(GameSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            State = snapshot;
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryBackupService : IBackupService
    {
        public Task<string?> CreateBackupAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }
}
