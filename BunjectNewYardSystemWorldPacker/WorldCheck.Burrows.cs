using Bunject.NewYardSystem.Model;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    private void CheckBurrow(Burrow burrow)
    {
      var label = $"Burrow '{burrow.Name}'";
      if (!CheckBurrowSettings(burrow, label))
        return;

      CheckLinks(burrow, label);

      if (burrow.Depth == 0)
        return;

      var diskDir = FindLevelDirectory(burrow, label);
      if (diskDir != null)
        CheckLevels(burrow, label, diskDir);
    }

    private bool CheckBurrowSettings(Burrow burrow, string label)
    {
      if (string.IsNullOrEmpty(burrow.Name))
        Problems.Add("config.json has a burrow with no Name.");

      if (string.IsNullOrEmpty(burrow.Indicator))
        Problems.Add($"{label} has no Indicator (the short label shown on the map and level titles, e.g. \"Indicator\": \"K\").");

      if (burrow.Depth < 0)
      {
        Problems.Add($"{label} needs a Depth of 0 or more, it has {burrow.Depth}.");
        return false;
      }

      if (!string.IsNullOrEmpty(burrow.Style) && !BurrowStyles.TryParse(burrow.Style, out _))
        Warnings.Add($"{label} Style '{burrow.Style}' isn't a known style. It will look Pink.");

      return true;
    }

    private void CheckLinks(Burrow burrow, string label)
    {
      var burrowNames = World.Burrows.Select(b => b.Name).Where(n => !string.IsNullOrEmpty(n)).ToList();
      foreach (var link in new[] { burrow.Links?.Left, burrow.Links?.Up, burrow.Links?.Right, burrow.Links?.Down }.Distinct())
      {
        if (!string.IsNullOrEmpty(link) && !burrowNames.Contains(link))
          Warnings.Add($"{label} links to unknown burrow '{link}'.");
      }
    }

    private string FindLevelDirectory(Burrow burrow, string label)
    {
      var dir = burrow.Directory;
      if (string.IsNullOrEmpty(dir))
      {
        Problems.Add($"{label} has no Directory field in the json.");
        return null;
      }

      if (dir.Contains('/') || dir.Contains('\\') || dir == "." || dir == "..")
      {
        Problems.Add($"{label} Directory '{dir}' contains invalid characters; it must be a valid directory name.");
        return null;
      }

      var diskDir = Path.Combine(WorldPath, dir);
      if (!Directory.Exists(diskDir))
      {
        Problems.Add($"{label} Directory '{dir}' doesn't exist. Expected a directory at {diskDir}");
        return null;
      }

      return diskDir;
    }

    private void CheckLevels(Burrow burrow, string label, string diskDir)
    {
      var dir = burrow.Directory;
      var missingLevel = new List<int>();

      for (var depth = 1; depth <= burrow.Depth; depth++)
      {
        if (!TryAddLevel(dir, diskDir, depth))
          missingLevel.Add(depth);
      }

      if (missingLevel.Count > 0)
        Warnings.Add($"{label} has Depth {burrow.Depth} but directory '{dir}' has no level file for depth {string.Join(", ", missingLevel)}, and will not load correctly if entered.");
    }

    private bool TryAddLevel(string dir, string diskDir, int depth)
    {
      var jsonFile = Path.Combine(diskDir, $"{depth}.json");
      var levelFile = Path.Combine(diskDir, $"{depth}.level");
      var hasInlineContent = false;

      if (File.Exists(jsonFile))
      {
        Entries.Add(new PackEntry { Name = $"{dir}/{depth}.json", Path = jsonFile });

        var level = Read<LevelMetadata>(jsonFile, $"{dir}/{depth}.json", out var token, out var unknownFields);
        if (level != null)
        {
          hasInlineContent = !string.IsNullOrEmpty(level.Content);
          CheckLevel(level, token, unknownFields, $"{dir}/{depth}");
        }
      }

      if (File.Exists(levelFile))
      {
        Entries.Add(new PackEntry { Name = $"{dir}/{depth}.level", Path = levelFile });
        return true;
      }
      return hasInlineContent;
    }
  }
}
