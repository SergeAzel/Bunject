using Bunject.NewYardSystem.Model;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  internal class LevelCheck
  {
    private const int MaxDifficulty = 10;

    private WorldCheck World => Burrow.World;

    public BurrowCheck Burrow { get; }
    public int Depth { get; }
    public string Where { get; }
    public string JsonPath { get; }
    public string LevelPath { get; }

    public LevelMetadata Metadata { get; private set; }
    public List<string> Tiles { get; private set; }

    public bool Exists => Tiles != null;
    public BunnyGroup Group => BunnyGroups.Resolve(Metadata?.BunnyGroup, Metadata?.IsHell == true, Metadata?.IsTemple == true);
    public int BunnyCount => Tiles?.Count(tile => tile.StartsWith("B")) ?? 0;

    private LevelCheck(BurrowCheck burrow, int depth)
    {
      Burrow = burrow;
      Depth = depth;
      Where = $"{Path.GetFileName(burrow.DiskDir)}/{depth}";
      JsonPath = Path.Combine(burrow.DiskDir, $"{depth}.json");
      LevelPath = Path.Combine(burrow.DiskDir, $"{depth}.level");
    }

    public static LevelCheck Run(BurrowCheck burrow, int depth)
    {
      var check = new LevelCheck(burrow, depth);
      check.CheckAll();
      return check;
    }

    private void CheckAll()
    {
      if (File.Exists(JsonPath))
      {
        World.Entries.Add(new PackEntry { Name = $"{Where}.json", Path = JsonPath });

        Metadata = World.Read<LevelMetadata>(JsonPath, $"{Where}.json", out var token, out var unknownFields);
        if (Metadata != null)
          CheckMetadata(token, unknownFields);
      }

      if (File.Exists(LevelPath))
        World.Entries.Add(new PackEntry { Name = $"{Where}.level", Path = LevelPath });

      // BNYS only reads the .level file when the .json has no Content
      var content = !string.IsNullOrEmpty(Metadata?.Content) ? Metadata.Content
        : File.Exists(LevelPath) ? File.ReadAllText(LevelPath)
        : null;

      if (content == null)
        return;

      Tiles = content.Split(new[] { ',', '\r', '\n' }).Select(tile => tile.Trim()).ToList();
      CheckPillarLimits();
    }

    private void CheckMetadata(JToken token, List<string> unknownFields)
    {
      if (!string.IsNullOrEmpty(Metadata.Style) && !BurrowStyles.TryParse(Metadata.Style, out _))
        World.Warnings.Add($"Level {Where} Style '{Metadata.Style}' isn't a known style. It will look Pink.");

      foreach (var field in unknownFields)
        World.Warnings.Add($"Level {Where} has unknown field '{field}', it will be safely ignored.");

      if (Metadata.Difficulty < 0 || Metadata.Difficulty > MaxDifficulty)
        World.Warnings.Add($"Level {Where} Difficulty {Metadata.Difficulty} is outside 0-{MaxDifficulty}. It will show as {Math.Clamp(Metadata.Difficulty.Value, 0, MaxDifficulty)} stars.");

      if (Metadata.BunnyGroup != null && !BunnyGroups.TryParse(Metadata.BunnyGroup, out _))
        World.Problems.Add($"Level {Where} BunnyGroup '{Metadata.BunnyGroup}' isn't a known group. Use {string.Join(", ", Enum.GetNames(typeof(BunnyGroup)))}.");

      CheckCoordinates(token);
    }

    private void CheckPillarLimits()
    {
      var hasBunniesPillar = Tiles.Contains("P0");
      var hasBabiesPillar = Tiles.Contains("P1");
      var hasHomeCapturesPillar = Tiles.Contains("P2");
      var hasHoles = Tiles.Contains("A");

      if (!hasBunniesPillar && !hasBabiesPillar && !hasHomeCapturesPillar)
      {
        if (hasHoles)
          World.Warnings.Add($"Level {Where} has A tiles but no pillars, so they will never open.");
        return;
      }

      if (!hasHoles)
        World.Warnings.Add($"Level {Where} has pillars but no A tiles, so filling them won't open anything.");

      var limits = Metadata?.Pillars;
      if (limits == null)
      {
        World.Warnings.Add($"Level {Where} has pillars but doesn't set Pillars. Please set Pillars values for the relevant pillars (Bunnies, Babies, and/or HomeCaptures).");
        return;
      }

      if (hasBunniesPillar && limits.Bunnies <= 0)
        World.Warnings.Add($"Level {Where} has a Bunnies Pillar (P0) but does not set a positive bunnies requirement, please set Pillars.Bunnies to 1 or more.");
      if (hasBabiesPillar && limits.Babies <= 0)
        World.Warnings.Add($"Level {Where} has a Babies Pillar (P1) but does not set a positive babies requirement, please set Pillars.Babies to 1 or more.");
      if (hasHomeCapturesPillar && limits.HomeCaptures <= 0)
        World.Warnings.Add($"Level {Where} has a Home Captures Pillar (P2) but does not set a positive home captures requirement, please set Pillars.HomeCaptures to 1 or more.");
    }

    private void CheckCoordinates(JToken token)
    {
      World.CheckCoordinate(token["Teleport"], $"Level {Where}");

      foreach (var coordinate in token.SelectTokens("Hints[*].Position"))
        World.CheckCoordinate(coordinate, $"Level {Where}");

      foreach (var coordinate in token.SelectTokens("Dialogues[*].SpecificBunnyRelativePositions[*]"))
        World.CheckRelativeCoordinate(coordinate, $"Level {Where}");
    }
  }
}
