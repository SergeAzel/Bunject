using Bunject.NewYardSystem.Levels;
using System.Linq;
using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  internal class WorldRow
  {
    private readonly WorldMenu menu;
    private BNYSWorld pendingDeletion;

    public WorldRow(WorldMenu menu)
    {
      this.menu = menu;
    }

    public void Draw(BNYSWorld world)
    {
      if (pendingDeletion == world)
      {
        DrawDeleteConfirmation(world);
        return;
      }

      GUILayout.BeginHorizontal();
      GUILayout.Label(world.Title, GUILayout.ExpandWidth(true));

      if (GUILayout.Button("Load", GUILayout.Width(100)))
        menu.Plugin.LoadWorld(world);

      if (GUILayout.Button("Delete", GUILayout.Width(100)))
        pendingDeletion = world;

      GUILayout.EndHorizontal();
    }

    public void ForgetRemovedWorlds()
    {
      if (pendingDeletion != null && !menu.Plugin.Worlds.Contains(pendingDeletion))
        pendingDeletion = null;
    }

    private void DrawDeleteConfirmation(BNYSWorld world)
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label("Delete save?", GUILayout.ExpandWidth(true));

      if (GUILayout.Button("Yes", GUILayout.Width(100)))
      {
        menu.Plugin.DeleteWorldSave(world);
        pendingDeletion = null;
      }

      if (GUILayout.Button("No", GUILayout.Width(100)))
        pendingDeletion = null;

      GUILayout.EndHorizontal();
    }
  }
}
