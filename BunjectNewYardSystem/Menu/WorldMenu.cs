using Bunject.NewYardSystem.Levels;
using Bunject.NewYardSystem.Sources;
using System;
using System.Linq;
using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  internal class WorldMenu
  {
    private const int FilterThreshold = 8;

    public BNYSPlugin Plugin { get; }
    public PendingMenuChange Pending { get; } = new PendingMenuChange();
    public WorldRow Rows { get; }
    public string Status { get; set; }

    private readonly WorldList worldList;
    private readonly AddSourceBox addSource;
    private string filter = "";

    public WorldMenu(BNYSPlugin plugin)
    {
      Plugin = plugin;
      Rows = new WorldRow(this);
      addSource = new AddSourceBox(this);
      worldList = new WorldList(this);
    }

    public void Draw()
    {
      Pending.ApplyOnLayout();

      if (IsFilterShown)
      {
        GUILayout.BeginHorizontal();
        GUILayout.Label("Filter", GUILayout.ExpandWidth(false));
        filter = GUILayout.TextField(filter, GUILayout.MinWidth(0));
        GUILayout.EndHorizontal();
      }

      worldList.Draw();
      addSource.Draw();

      if (!string.IsNullOrEmpty(Status))
        GUILayout.Label(Status);
    }

    private bool IsFilterShown => Plugin.Worlds.Count() > FilterThreshold;

    public bool IsFiltering => IsFilterShown && !string.IsNullOrEmpty(filter);

    public bool MatchesFilter(BNYSWorld world)
    {
      return !IsFiltering || world.Title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public string NameOf(WorldSource source)
    {
      if (source.IsInstalled)
        return "Installed";

      return SourceNames.ShortName(source.Path, Plugin.Sources.Added.Select(s => s.Path));
    }
  }
}
