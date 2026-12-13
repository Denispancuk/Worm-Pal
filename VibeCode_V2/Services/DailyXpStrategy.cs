namespace VibeCode_V2.Services;

public sealed class DailyXpStrategy : IXpStrategy
{
    public int Calculate(int completedTasks, int totalTasks, int streak)
    {
        if (completedTasks <= 0 || totalTasks <= 0)
        {
            return 0;
        }

        var streakBonus = Math.Min(streak, 7) * 2;
        var fullDayBonus = completedTasks == totalTasks ? 10 : 0;
        return checked(completedTasks * 10 + streakBonus + fullDayBonus);
    }
}
