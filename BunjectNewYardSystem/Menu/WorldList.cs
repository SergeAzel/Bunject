using Bunject.NewYardSystem.Sources;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  internal class WorldList
  {
    private readonly WorldMenu menu;
    private readonly HashSet<WorldSource> collapsedSources = new HashSet<WorldSource>();
    private WorldSource pendingRemoval;
    private GUIStyle headerStyle;

    public WorldList(WorldMenu menu)
    {
      this.menu = menu;
    }

    public void Draw()
    {
      var sources = menu.Plugin.Sources;

      if (!sources.Added.Any())
      {
        foreach (var world in sources.Worlds.Where(menu.MatchesFilter))
          menu.Rows.Draw(world);
        return;
      }

      foreach (var source in sources.All.ToList())
      {
        if (source.IsInstalled && source.Worlds.Count == 0)
          continue;

        DrawSource(source);
      }
    }

    private void DrawSource(WorldSource source)
    {
      var shown = source.Worlds.Where(menu.MatchesFilter).ToList();
      if (menu.IsFiltering && shown.Count == 0)
        return;

      if (pendingRemoval == source)
        DrawRemoveConfirmation(source);
      else
        DrawHeader(source);

      if ((collapsedSources.Contains(source) && !menu.IsFiltering) || shown.Count == 0)
        return;

      GUILayout.BeginHorizontal();
      GUILayout.Space(16);
      GUILayout.BeginVertical();
      foreach (var world in shown)
        menu.Rows.Draw(world);
      GUILayout.EndVertical();
      GUILayout.EndHorizontal();
    }

    private void DrawHeader(WorldSource source)
    {
      if (headerStyle == null)
        headerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

      GUILayout.BeginHorizontal();

      var collapsed = collapsedSources.Contains(source);
      if (GUILayout.Button(collapsed ? "+" : "-", GUILayout.Width(25)))
      {
        menu.Pending.Set(() =>
        {
          if (!collapsedSources.Remove(source))
            collapsedSources.Add(source);
        });
      }

      var name = menu.NameOf(source);
      if (source.Problem != null)
      {
        GUI.enabled = false;
        GUILayout.Label($"{name} ({source.Problem})", headerStyle, GUILayout.ExpandWidth(true));
        GUI.enabled = true;
      }
      else
      {
        GUILayout.Label(name, headerStyle, GUILayout.ExpandWidth(true));
      }

      if (!source.IsInstalled && GUILayout.Button("x", GUILayout.Width(25)))
        menu.Pending.Set(() => pendingRemoval = source);

      GUILayout.EndHorizontal();
    }

    private void DrawRemoveConfirmation(WorldSource source)
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label($"Remove {menu.NameOf(source)}?  Saves are kept.", GUILayout.ExpandWidth(true));

      if (GUILayout.Button("Yes", GUILayout.Width(60)))
        menu.Pending.Set(() => Remove(source));

      if (GUILayout.Button("No", GUILayout.Width(60)))
        menu.Pending.Set(() => pendingRemoval = null);

      GUILayout.EndHorizontal();
    }

    private void Remove(WorldSource source)
    {
      menu.Status = $"Removed {menu.NameOf(source)}.  Saves are kept.";

      menu.Plugin.Sources.Remove(source);
      menu.Rows.ForgetRemovedWorlds();
      collapsedSources.Remove(source);
      pendingRemoval = null;
    }
  }
}
