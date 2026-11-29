using Bunject.Utility;
using System;

namespace Bunject.Rules
{
  public enum GameCompatibility
  {
    Current = 0,
    V1_0_10 = 1,
    V1_1_4 = Current,
  }

  internal class GameRulesData
  {
    public GameCompatibility Compatibility;
  }

  public static class GameRules
  {
    public static GameCompatibility ForVersion(string gameVersion)
    {
      if (string.IsNullOrWhiteSpace(gameVersion))
        return GameCompatibility.Current;

      var version = Version.Parse(gameVersion.Trim());
      if (version <= new Version(1, 0, 10))
        return GameCompatibility.V1_0_10;
      if (version <= new Version(1, 1, 4))
        return GameCompatibility.V1_1_4;
      return GameCompatibility.Current;
    }

    public static string ToVersionString(this GameCompatibility compatibility)
    {
      switch (compatibility)
      {
        case GameCompatibility.V1_0_10:
          return "1.0.10";
        default:
          return null;
      }
    }

    public static GameCompatibility Compatibility => GameManager.GeneralProgression.GetGameCompatibility();

    public static void SetGameCompatibility(this GeneralProgression progression, GameCompatibility compatibility)
    {
      progression.GetAttached<GameRulesData>().Compatibility = compatibility;
    }

    public static GameCompatibility GetGameCompatibility(this GeneralProgression progression)
    {
      return progression.TryGetAttached<GameRulesData>(out var data) ? data.Compatibility : GameCompatibility.Current;
    }
  }
}
