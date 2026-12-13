namespace VibeCode_V2.Services;

public sealed record ProgressActionResult(bool Success, string Message, int GrantedExperience = 0, int GrantedCoins = 0);
