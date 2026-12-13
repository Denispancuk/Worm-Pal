using System.IO;

namespace VibeCode_V2.Services;

public sealed class BackupService : IBackupService
{
    private readonly string _savePath;

    public BackupService() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HrobakDrug", "save.json"))
    {
    }

    public BackupService(string savePath)
    {
        _savePath = savePath;
    }

    public async Task<string?> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_savePath))
        {
            return null;
        }

        var backupDirectory = Path.Combine(Path.GetDirectoryName(_savePath)!, "backups");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, $"save_{DateTime.Now:yyyyMMdd_HHmmss_fff}.json");
        await using (var source = File.OpenRead(_savePath))
        await using (var destination = new FileStream(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
        {
            await source.CopyToAsync(destination, cancellationToken);
            await destination.FlushAsync(cancellationToken);
        }

        var backups = Directory.EnumerateFiles(backupDirectory, "save_*.json")
            .OrderByDescending(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();
        foreach (var oldBackup in backups.Skip(5))
        {
            File.Delete(oldBackup);
        }

        return backupPath;
    }
}
