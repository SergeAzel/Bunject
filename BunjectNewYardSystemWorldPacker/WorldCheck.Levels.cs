using Bunject.NewYardSystem.Model;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    // Bunject.Difficulty.Contracts' MaxDifficulty, which references the game so can't be used here
    private const int MaxDifficulty = 10;

    private const int MinCoordinate = 0;
    private const int MaxXCoordinate = 14;
    private const int MaxYCoordinate = 8;

    private void CheckLevel(LevelMetadata level, JToken token, List<string> unknownFields, string where)
    {
      if (!string.IsNullOrEmpty(level.Style) && !BurrowStyles.TryParse(level.Style, out _))
        Warnings.Add($"Level {where} Style '{level.Style}' isn't a known style. It will look Pink.");

      foreach (var field in unknownFields)
        Warnings.Add($"Level {where} has unknown field '{field}', it will be safely ignored.");

      if (level.Difficulty < 0 || level.Difficulty > MaxDifficulty)
        Warnings.Add($"Level {where} Difficulty {level.Difficulty} is outside 0-{MaxDifficulty}. It will show as {Math.Clamp(level.Difficulty.Value, 0, MaxDifficulty)} stars.");

      CheckLevelCoordinates(token, where);
    }

    private void CheckLevelCoordinates(JToken token, string where)
    {
      CheckCoordinate(token["Teleport"], $"Level {where}");

      foreach (var coordinate in token.SelectTokens("Hints[*].Position"))
        CheckCoordinate(coordinate, $"Level {where}");

      foreach (var coordinate in token.SelectTokens("Dialogues[*].SpecificBunnyRelativePositions[*]"))
        CheckRelativeCoordinate(coordinate, $"Level {where}");
    }

    private void CheckCoordinate(JToken value, string where)
    {
      if (value == null || value.Type == JTokenType.Null)
        return;

      if (value is JArray pair && pair.Count == 2 && pair.All(v => v.Type == JTokenType.Integer))
      {
        var x = pair[0].Value<int>();
        var y = pair[1].Value<int>();

        if (x < MinCoordinate || x > MaxXCoordinate || y < MinCoordinate || y > MaxYCoordinate)
        {
          Problems.Add($"{where} {value.Path} {value.ToString(Formatting.None)} is out of bounds. Accepted coordinate range: [{MinCoordinate}, {MinCoordinate}] to [{MaxXCoordinate}, {MaxYCoordinate}].");
        }
      }
      else
      {
        Problems.Add($"{where} {value.Path} should be a coordinate like [3, 4], it has {value.ToString(Formatting.None)}.");
      }
    }

    private void CheckRelativeCoordinate(JToken value, string where)
    {
      if (value == null || value.Type == JTokenType.Null)
        return;

      if (!(value is JArray pair && pair.Count == 2 && pair.All(v => v.Type == JTokenType.Integer)))
      {
        Problems.Add($"{where} {value.Path} should be a coordinate like [3, 4], it has {value.ToString(Formatting.None)}.");
      }
    }
  }
}
