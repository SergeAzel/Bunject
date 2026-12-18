using Bunject.NewYardSystem.Model;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    private const int MaxDifficulty = 10;

    private const int MinCoordinate = 0;
    private const int MaxXCoordinate = 14;
    private const int MaxYCoordinate = 8;

    private bool CheckLevel(string diskDir, int depth)
    {
      var where = $"{Path.GetFileName(diskDir)}/{depth}";

      var jsonPath = Path.Combine(diskDir, $"{depth}.json");
      var levelPath = Path.Combine(diskDir, $"{depth}.level");

      LevelMetadata level = null;

      if (File.Exists(jsonPath))
      {
        Entries.Add(new PackEntry { Name = $"{where}.json", Path = jsonPath });

        level = Read<LevelMetadata>(jsonPath, $"{where}.json", out var token, out var unknownFields);
        if (level != null)
          CheckLevelMetadata(level, token, unknownFields, where);
      }

      if (File.Exists(levelPath))
        Entries.Add(new PackEntry { Name = $"{where}.level", Path = levelPath });

      // BNYS only reads the .level file when the .json has no Content
      var content = !string.IsNullOrEmpty(level?.Content) ? level.Content
        : File.Exists(levelPath) ? File.ReadAllText(levelPath)
        : null;

      if (content == null)
        return false;

      CheckPillarLimits(level, content, where);
      return true;
    }

    private void CheckLevelMetadata(LevelMetadata level, JToken token, List<string> unknownFields, string where)
    {
      if (!string.IsNullOrEmpty(level.Style) && !BurrowStyles.TryParse(level.Style, out _))
        Warnings.Add($"Level {where} Style '{level.Style}' isn't a known style. It will look Pink.");

      foreach (var field in unknownFields)
        Warnings.Add($"Level {where} has unknown field '{field}', it will be safely ignored.");

      if (level.Difficulty < 0 || level.Difficulty > MaxDifficulty)
        Warnings.Add($"Level {where} Difficulty {level.Difficulty} is outside 0-{MaxDifficulty}. It will show as {Math.Clamp(level.Difficulty.Value, 0, MaxDifficulty)} stars.");

      CheckLevelCoordinates(token, where);
    }

    private void CheckPillarLimits(LevelMetadata level, string content, string where)
    {
      var tiles = content.Split(new[] { ',', '\r', '\n' }).Select(tile => tile.Trim()).ToList();
      var hasBunniesPillar = tiles.Contains("P0");
      var hasBabiesPillar = tiles.Contains("P1");
      var hasHomeCapturesPillar = tiles.Contains("P2");
      var hasHoles = tiles.Contains("A");

      if (!hasBunniesPillar && !hasBabiesPillar && !hasHomeCapturesPillar)
      {
        if (hasHoles)
          Warnings.Add($"Level {where} has A tiles but no pillars, so they will never open.");
        return;
      }

      if (!hasHoles)
        Warnings.Add($"Level {where} has pillars but no A tiles, so filling them won't open anything.");

      var limits = level?.Pillars;
      if (limits == null)
      {
        Warnings.Add($"Level {where} has pillars but doesn't set Pillars. Please set Pillars values for the relevant pillars (Bunnies, Babies, and/or HomeCaptures).");
        return;
      }

      if (hasBunniesPillar && limits.Bunnies <= 0)
        Warnings.Add($"Level {where} has a Bunnies Pillar (P0) but does not set a positive bunnies requirement, please set Pillars.Bunnies to 1 or more.");
      if (hasBabiesPillar && limits.Babies <= 0)
        Warnings.Add($"Level {where} has a Babies Pillar (P1) but does not set a positive babies requirement, please set Pillars.Babies to 1 or more.");
      if (hasHomeCapturesPillar && limits.HomeCaptures <= 0)
        Warnings.Add($"Level {where} has a Home Captures Pillar (P2) but does not set a positive home captures requirement, please set Pillars.HomeCaptures to 1 or more.");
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
