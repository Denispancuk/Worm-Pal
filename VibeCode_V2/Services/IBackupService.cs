namespace VibeCode_V2.Services;

public interface IBackupService
{
    Task<string?> CreateBackupAsync(CancellationToken cancellationToken = default);
}
