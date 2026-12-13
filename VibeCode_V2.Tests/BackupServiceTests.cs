using VibeCode_V2.Services;
using Xunit;

namespace VibeCode_V2.Tests;

public sealed class BackupServiceTests
{
    [Fact]
    public async Task BackupRotationKeepsOnlyFiveNewestFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), "HrobakDrug.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var savePath = Path.Combine(directory, "save.json");
        await File.WriteAllTextAsync(savePath, "{}");
        var service = new BackupService(savePath);

        try
        {
            for (var index = 0; index < 7; index++)
            {
                await service.CreateBackupAsync();
                await Task.Delay(5);
            }

            var backupFiles = Directory.GetFiles(Path.Combine(directory, "backups"), "save_*.json");
            Assert.Equal(5, backupFiles.Length);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
