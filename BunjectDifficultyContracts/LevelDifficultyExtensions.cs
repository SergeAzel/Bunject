using Bunject.Levels;
using Levels;
using System;

namespace Bunject.Difficulty
{
  public static class LevelDifficultyExtensions
  {
    public const int MaxDifficulty = 10;
    private const string PropertyKey = "sergedev.bunject.difficulty";

    public static void SetDifficulty(this LevelObject level, int? difficulty)
    {
      level.SetProperty(PropertyKey, Math.Max(0, Math.Min(MaxDifficulty, difficulty ?? 0)));
    }

    public static int GetDifficulty(this LevelObject level)
    {
      return level.TryGetProperty<int>(PropertyKey, out var difficulty) ? difficulty : 0;
    }
  }
}
