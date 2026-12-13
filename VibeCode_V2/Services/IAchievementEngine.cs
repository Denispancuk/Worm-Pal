using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public interface IAchievementEngine
{
    IReadOnlyList<AchievementProgress> Evaluate(GameSnapshot state);
}
