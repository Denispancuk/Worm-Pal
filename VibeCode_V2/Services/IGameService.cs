using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public interface IGameService
{
    Task<GameSnapshot> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(GameSnapshot snapshot, CancellationToken cancellationToken = default);
}
