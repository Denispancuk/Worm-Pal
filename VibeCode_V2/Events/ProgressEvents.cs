namespace VibeCode_V2.Events;

public sealed record HabitCompleted(Guid HabitId, DateOnly Date, int GrantedExperience, int GrantedCoins);
public sealed record HabitUncompleted(Guid HabitId, DateOnly Date, int ReversedExperience, int ReversedCoins);
public sealed record LevelChanged(int PreviousLevel, int CurrentLevel);
public sealed record ProgressReset(DateTimeOffset Timestamp);
public sealed record AchievementUnlocked(string AchievementId, DateTimeOffset Timestamp);
