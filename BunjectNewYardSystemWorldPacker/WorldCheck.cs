using Bunject.NewYardSystem.Model;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    public const string ConfigFile = @"config.json";

    public string WorldPath { get; private set; }
    public string ConfigPath => Path.Combine(WorldPath, ConfigFile);
    public CustomWorld World { get; private set; }
    public string Author => string.IsNullOrEmpty(World?.Author) ? "Bunknown Author" : World.Author;
    public List<string> Problems { get; } = new List<string>();
    public List<string> Warnings { get; } = new List<string>();

    public List<PackEntry> Entries { get; } = new List<PackEntry>();

    private WorldCheck(string worldPath)
    {
      WorldPath = Path.GetFullPath(worldPath);
    }

    public static WorldCheck Run(string worldPath)
    {
      var check = new WorldCheck(worldPath);
      check.CheckAll();
      return check;
    }

    private void CheckAll()
    {
      if (!ReadConfig(out var token))
        return;

      CheckSurfaceCoordinates(token);
      CheckWorld();
      if (IsWebWorld)
        return;

      foreach (var burrow in World.Burrows)
        BurrowCheck.Run(this, burrow);
    }

    private bool ReadConfig(out JToken token)
    {
      token = null;

      if (!Directory.Exists(WorldPath))
      {
        Problems.Add($"Directory not found: {WorldPath}");
        return false;
      }

      if (!File.Exists(ConfigPath))
      {
        Problems.Add($"No config.json in {WorldPath}.  Point at the world's folder, the one that holds config.json.");
        return false;
      }

      World = Read<CustomWorld>(ConfigPath, ConfigFile, out token, out var unknownFields);
      if (World == null)
        return false;

      foreach (var field in unknownFields)
        Warnings.Add($"config.json has unknown field '{field}', it will be safely ignored.");

      return true;
    }

    private void CheckSurfaceCoordinates(JToken token)
    {
      foreach (var coordinate in token.SelectTokens("SurfaceEntries[*].Coordinates.*"))
      {
        if (coordinate is JObject surface)
        {
          CheckCoordinate(surface["Hole"], ConfigFile);
          CheckCoordinate(surface["Sign"], ConfigFile);
        }
        else
          CheckCoordinate(coordinate, ConfigFile);
      }
      foreach (var coordinate in token.SelectTokens("SurfaceEntries[*].ReleasePath.*[*]"))
        CheckCoordinate(coordinate, ConfigFile);
    }

    private void CheckWorld()
    {
      if (string.IsNullOrEmpty(World.Title))
        Problems.Add("config.json has no Title. Please set it once, then leave it unchanged.");
      else
        CheckTitle(World.Title);

      if (string.IsNullOrEmpty(World.Author))
        Warnings.Add($"config.json has no Author. The package and the in-game credits page will say '{Author}'.");

      if (string.IsNullOrEmpty(World.Description))
        Warnings.Add("config.json has no Description. One will be generated for it.");

      if (World.SaveVersion < 0)
        Problems.Add("SaveVersion is negative. Use 0, or a positive number that goes up each time an update should start players on a fresh save.");

      if (!World.Enabled)
        Problems.Add("World has \"Enabled\": false, please change this to true before packaging.");

      if (IsWebWorld)
      {
        CheckProxyUrl();
        return;
      }

      CheckBurrowList();

      foreach (var name in Duplicates(World.Burrows.Select(b => b.Name)))
        Problems.Add($"Burrow name '{name}' is used more than once.");
    }

    private bool IsWebWorld => !string.IsNullOrEmpty(World.ProxyURL);

    private void CheckProxyUrl()
    {
      World.Burrows = World.Burrows ?? new List<Burrow>();

      if (!Uri.TryCreate(World.ProxyURL, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
      {
        Problems.Add($"ProxyURL '{World.ProxyURL}' isn't a web address.");
        return;
      }

      Warnings.Add($"World uses ProxyURL. Its config and levels load from '{World.ProxyURL}', so the package will only have config.json.");
    }

    private void CheckBurrowList()
    {
      World.Burrows = World.Burrows?.Where(b => b != null).ToList() ?? new List<Burrow>();

      if (World.Burrows.Count == 0)
        Problems.Add("config.json has no Burrows.");

      else if (!World.Burrows.Any(b => b.HasSurfaceEntry && b.Depth > 0))
        Problems.Add("No burrow has \"HasSurfaceEntry\": true and a Depth of at least 1.");
    }

    private void CheckTitle(string title)
    {
      if (title.Any(char.IsControl))
        Problems.Add("Title has a tab, line break or other control character in it.");

      else if (title != title.Trim())
        Problems.Add("Title starts or ends with a space. Saves and burrow IDs are keyed on the exact Title, so remove it.");

      var outsideTags = Regex.Replace(title, "<[^>]*>", "");
      if (outsideTags.Contains('/') || outsideTags.Contains('\\'))
        Problems.Add("Title contains a '/' or '\\' in it, which are not allowed.");

      if (title.Contains('<') || title.Contains('>'))
        Warnings.Add("Title has a '<' or '>' in it, which risks issues with how the game handles the title or save files. Recommend removing them.");
    }

    private static IEnumerable<string> Duplicates(IEnumerable<string> values) =>
      values.Where(v => !string.IsNullOrEmpty(v)).GroupBy(v => v).Where(g => g.Count() > 1).Select(g => g.Key);
  }
}
