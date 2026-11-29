using Bunject.NewYardSystem.Levels;
using System;
using System.Linq;
using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  internal class WorldMenu
  {
    private const int FilterThreshold = 8;

    public BNYSPlugin Plugin { get; }
    public WorldRow Rows { get; }

    private string filter = "";

    public WorldMenu(BNYSPlugin plugin)
    {
      Plugin = plugin;
      Rows = new WorldRow(this);
    }

    public void Draw()
    {
      if (IsFilterShown)
      {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Filter", GUILayout.ExpandWidth(false));
        filter = GUILayout.TextField(filter, GUILayout.MinWidth(0));
        GUILayout.EndHorizontal();
      }

      foreach (var world in Plugin.Worlds.Where(MatchesFilter))
        Rows.Draw(world);
    }

    private bool IsFilterShown => Plugin.Worlds.Count() > FilterThreshold;

    public bool IsFiltering => IsFilterShown && !string.IsNullOrEmpty(filter);

    public bool MatchesFilter(BNYSWorld world)
    {
      return !IsFiltering || world.Title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
    }
  }
}
