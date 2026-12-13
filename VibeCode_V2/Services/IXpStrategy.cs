namespace VibeCode_V2.Services;

public interface IXpStrategy
{
    int Calculate(int completedTasks, int totalTasks, int streak);
}
