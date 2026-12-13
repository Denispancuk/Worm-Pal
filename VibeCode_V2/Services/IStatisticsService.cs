using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

public interface IStatisticsService
{
    StatisticsSnapshot Calculate(GameSnapshot state, int days);
}
