using System.Text.Json.Serialization;
using VibeCode_V2.Models;

namespace VibeCode_V2.Services;

[JsonSerializable(typeof(GameSnapshot))]
[JsonSerializable(typeof(GameTask[]))]
[JsonSerializable(typeof(CompletionRecord[]))]
[JsonSerializable(typeof(AchievementUnlock[]))]
internal partial class GameJsonContext : JsonSerializerContext
{
}
