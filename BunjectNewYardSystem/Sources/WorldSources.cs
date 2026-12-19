using BepInEx;
using Bunject.NewYardSystem.Levels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.Sources
{
  internal class WorldSources
  {
    private readonly BNYSPlugin plugin;
    private readonly WorldSourceList savedPaths;
    private readonly List<WorldSource> sources = new List<WorldSource>();

    public IReadOnlyList<WorldSource> All => sources;
    public IEnumerable<WorldSource> Added => sources.Where(s => !s.IsInstalled);
    public IEnumerable<BNYSWorld> Worlds => sources.SelectMany(s => s.Worlds);

    public WorldSources(BNYSPlugin plugin)
    {
      this.plugin = plugin;

      savedPaths = new WorldSourceList(Path.Combine(Paths.ConfigPath, "BNYS.WorldSources.json"));
    }

    public void Load()
    {
      var installed = new WorldSource(null);
      sources.Add(installed);
      Reload(installed);

      foreach (var path in savedPaths.Paths)
      {
        var source = new WorldSource(path);
        sources.Add(source);
        Reload(source);

        if (source.Problem != null)
          plugin.Logger.LogWarning($"World source has a problem ({source.Problem}), it stays listed in the BNYS menu.  ({path})");
      }
    }

    public bool TryAdd(string input, out WorldSource added, out string error)
    {
      added = null;
      error = null;

      // Explorer's "Copy as path" wraps it in quotes
      var path = input.Trim().Trim('"');

      try
      {
        path = Path.GetFullPath(path);
      }
      catch (Exception)
      {
        error = "That isn't a path.";
        return false;
      }

      if (path.Length > Path.GetPathRoot(path).Length)
        path = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

      if (string.Equals(Path.GetFileName(path), "config.json", StringComparison.OrdinalIgnoreCase))
        path = Path.GetDirectoryName(path);

      if (!File.Exists(path) && !Directory.Exists(path))
      {
        error = "Nothing found there.";
        return false;
      }

      var source = Added.FirstOrDefault(s => string.Equals(s.Path, path, StringComparison.OrdinalIgnoreCase));
      if (source != null && source.Problem == null)
      {
        error = "That's already in the list.";
        return false;
      }

      var isNew = source == null;
      if (isNew)
        source = new WorldSource(path);

      Reload(source);

      if (source.Worlds.Count == 0)
      {
        error = "No worlds found there.  The BepInEx log may say why.";
        return false;
      }

      if (isNew)
      {
        sources.Add(source);
        savedPaths.Paths.Add(path);
        savedPaths.Save();
      }

      plugin.Logger.LogInfo($"World source added with {source.Worlds.Count} worlds.  ({path})");
      added = source;
      return true;
    }

    public void Remove(WorldSource source)
    {
      sources.Remove(source);
      savedPaths.Paths.Remove(source.Path);
      savedPaths.Save();
    }

    private void Reload(WorldSource source)
    {
      source.Worlds.Clear();
      source.Problem = null;

      if (!source.IsInstalled && !File.Exists(source.Path) && !Directory.Exists(source.Path))
      {
        source.Problem = "not found";
        return;
      }

      var sourceName = source.Path ?? "installed";

      List<BNYSWorld> loaded;
      try
      {
        loaded = source.IsInstalled ? LoadInstalledWorlds() : LoadWorldsAt(source.Path);
      }
      catch (Exception e)
      {
        plugin.Logger.LogError($"World source couldn't be read.  ({sourceName})");
        plugin.Logger.LogError(e);
        loaded = new List<BNYSWorld>();
      }

      var clashes = 0;
      foreach (var world in loaded)
      {
        if (Worlds.Any(w => string.Equals(w.SaveKey, world.SaveKey, StringComparison.OrdinalIgnoreCase)))
        {
          clashes++;
          plugin.Logger.LogWarning($"SKIPPED: World '{world.Title}' has the same title and SaveVersion as a world already loaded, and would share its save.  ({sourceName})");
          continue;
        }

        if (Worlds.Any(w => string.Equals(w.Title, world.Title, StringComparison.OrdinalIgnoreCase)))
          plugin.Logger.LogWarning($"World '{world.Title}' has the same title as a world already loaded, but a different SaveVersion.  ({sourceName})");

        source.Worlds.Add(world);
      }

      source.Worlds.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Title, b.Title));

      if (!source.IsInstalled && source.Worlds.Count == 0)
        source.Problem = clashes > 0 ? "titles already loaded" : "no worlds loaded";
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

    private List<BNYSWorld> LoadWorldsAt(string path)
    {
      var worlds = new List<BNYSWorld>();
      var ownConfig = Path.Combine(path, "config.json");

      if (File.Exists(path))
      {
        worlds.Add(plugin.LoadArchiveWorld(path));
      }
      else if (File.Exists(ownConfig))
      {
        worlds.Add(plugin.LoadLocalWorld(ownConfig));
      }
      else
      {
        foreach (var directory in Directory.EnumerateDirectories(path))
        {
          var configFile = Path.Combine(directory, "config.json");
          if (File.Exists(configFile))
            worlds.Add(plugin.LoadLocalWorld(configFile));
        }

        foreach (var bnysFile in Directory.EnumerateFiles(path, "*.bnys"))
          worlds.Add(plugin.LoadArchiveWorld(bnysFile));
      }

      worlds.RemoveAll(w => w == null);
      return worlds;
    }
  }
}
