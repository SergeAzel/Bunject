using Bunject.NewYardSystem.Model;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  internal class BurrowCheck
  {
    public WorldCheck World { get; }
    public Burrow Burrow { get; }
    public string Label { get; }
    public string DiskDir { get; private set; }
    public List<LevelCheck> Levels { get; } = new List<LevelCheck>();

    private BurrowCheck(WorldCheck world, Burrow burrow)
    {
      World = world;
      Burrow = burrow;
      Label = $"Burrow '{burrow.Name}'";
    }

    public static BurrowCheck Run(WorldCheck world, Burrow burrow)
    {
      var check = new BurrowCheck(world, burrow);
      check.CheckAll();
      return check;
    }

    private void CheckAll()
    {
      if (!CheckSettings())
        return;

      CheckLinks();

      if (Burrow.Depth == 0)
        return;

      DiskDir = FindLevelDirectory();
      if (DiskDir != null)
        CheckLevels();
    }

    private bool CheckSettings()
    {
      if (string.IsNullOrEmpty(Burrow.Name))
        World.Problems.Add("config.json has a burrow with no Name.");

      if (string.IsNullOrEmpty(Burrow.Indicator))
        World.Problems.Add($"{Label} has no Indicator (the short label shown on the map and level titles, e.g. \"Indicator\": \"K\").");

      if (Burrow.Depth < 0)
      {
        World.Problems.Add($"{Label} needs a Depth of 0 or more, it has {Burrow.Depth}.");
        return false;
      }

      if (!string.IsNullOrEmpty(Burrow.Style) && !BurrowStyles.TryParse(Burrow.Style, out _))
        World.Warnings.Add($"{Label} Style '{Burrow.Style}' isn't a known style. It will look Pink.");

      return true;
    }

    private void CheckLinks()
    {
      var burrowNames = World.World.Burrows.Select(b => b.Name).Where(n => !string.IsNullOrEmpty(n)).ToList();
      foreach (var link in new[] { Burrow.Links?.Left, Burrow.Links?.Up, Burrow.Links?.Right, Burrow.Links?.Down }.Distinct())
      {
        if (!string.IsNullOrEmpty(link) && !burrowNames.Contains(link))
          World.Warnings.Add($"{Label} links to unknown burrow '{link}'.");
      }
    }

    private string FindLevelDirectory()
    {
      var dir = Burrow.Directory;
      if (string.IsNullOrEmpty(dir))
      {
        World.Problems.Add($"{Label} has no Directory field in the json.");
        return null;
      }

      if (dir.Contains('/') || dir.Contains('\\') || dir == "." || dir == "..")
      {
        World.Problems.Add($"{Label} Directory '{dir}' contains invalid characters; it must be a valid directory name.");
        return null;
      }

      var diskDir = Path.Combine(World.WorldPath, dir);
      if (!Directory.Exists(diskDir))
      {
        World.Problems.Add($"{Label} Directory '{dir}' doesn't exist. Expected a directory at {diskDir}");
        return null;
      }

      return diskDir;
    }

    private void CheckLevels()
    {
      for (var depth = 1; depth <= Burrow.Depth; depth++)
        Levels.Add(LevelCheck.Run(this, depth));

      var missingLevel = Levels.Where(level => !level.Exists).Select(level => level.Depth).ToList();
      if (missingLevel.Count > 0)
        World.Warnings.Add($"{Label} has Depth {Burrow.Depth} but directory '{Burrow.Directory}' has no level file for depth {string.Join(", ", missingLevel)}, and will not load correctly if entered.");
      else
        CheckBunnyCounts();
    }

    private void CheckBunnyCounts()
    {
      var counted = Levels.GroupBy(level => level.Group).ToDictionary(g => g.Key, g => g.Sum(level => level.BunnyCount));

      CheckBunnyCount("UpperBunnyCount", Burrow.UpperBunnyCount, counted, BunnyGroup.Regular);
      CheckBunnyCount("TempleBunnyCount", Burrow.TempleBunnyCount, counted, BunnyGroup.Temple);
      CheckBunnyCount("HellBunnyCount", Burrow.HellBunnyCount, counted, BunnyGroup.Hell);
    }

    private void CheckBunnyCount(string field, int configured, Dictionary<BunnyGroup, int> counted, BunnyGroup group)
    {
      counted.TryGetValue(group, out var count);
      if (configured != count)
        World.Warnings.Add($"{Label} {field} is {configured} but its levels have {count} bunnies in that group.");
    }
  }
}
