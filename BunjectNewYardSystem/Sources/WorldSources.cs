using Bunject.NewYardSystem.Levels;
using System;
using System.Collections.Generic;
using System.IO;

namespace Bunject.NewYardSystem.Sources
{
  internal class WorldSources
  {
    private readonly BNYSPlugin plugin;
    private readonly List<BNYSWorld> worlds = new List<BNYSWorld>();

    public IEnumerable<BNYSWorld> Worlds => worlds;

    public WorldSources(BNYSPlugin plugin)
    {
      this.plugin = plugin;
    }

    public void Load()
    {
      try
      {
        worlds.AddRange(LoadInstalledWorlds());
      }
      catch (Exception e)
      {
        plugin.Logger.LogError("World source couldn't be read.  (installed)");
        plugin.Logger.LogError(e);
      }
    }

    private List<BNYSWorld> LoadInstalledWorlds()
    {
      var worlds = new List<BNYSWorld>();

      // loop through all subfolders of our root
      if (Directory.Exists(BNYSPlugin.inlineDirectory))
      {
        foreach (var directory in Directory.EnumerateDirectories(BNYSPlugin.inlineDirectory))
        {
          var configFile = Path.Combine(directory, "config.json");
          if (File.Exists(configFile))
            worlds.Add(plugin.LoadLocalWorld(configFile));
        }
      }

      // loop through all other plugins installed
      foreach (var directory in Directory.EnumerateDirectories(BNYSPlugin.pluginsDirectory))
      {
        foreach (var bnysFile in Directory.EnumerateFiles(directory, "*.bnys"))
          worlds.Add(plugin.LoadArchiveWorld(bnysFile));
      }

      worlds.RemoveAll(w => w == null);
      return worlds;
    }
  }
}
