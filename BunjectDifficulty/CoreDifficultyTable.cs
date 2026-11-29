using BepInEx.Logging;
using Bunburrows;
using Levels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Bunject.Difficulty
{
  public class CoreDifficultyTable
  {
    private const string FileName = "CoreDifficulty.json";

    private readonly Dictionary<string, int> table;

    private CoreDifficultyTable(Dictionary<string, int> table)
    {
      this.table = table;
    }

    public int Get(LevelIdentity identity)
    {
      return table.TryGetValue($"{identity.Bunburrow.ToIndicator()}-{identity.Depth}", out var value) ? value : 0;
    }

    public static CoreDifficultyTable Load(ManualLogSource log)
    {
      var path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), FileName);
      try
      {
        if (!File.Exists(path))
        {
          log.LogWarning($"No {FileName} found at {path}; core levels will show no difficulty.");
          return Empty();
        }

        var table = JsonConvert.DeserializeObject<Dictionary<string, int>>(File.ReadAllText(path));
        if (table == null)
          return Empty();

        log.LogInfo("Loaded core difficulty table from " + path);
        return new CoreDifficultyTable(new Dictionary<string, int>(table, StringComparer.OrdinalIgnoreCase));
      }
      catch (Exception e)
      {
        log.LogError("Failed to load core difficulty table: " + e);
        return Empty();
      }
    }

    private static CoreDifficultyTable Empty()
    {
      return new CoreDifficultyTable(new Dictionary<string, int>());
    }
  }
}
