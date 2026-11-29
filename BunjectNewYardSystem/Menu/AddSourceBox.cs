using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  internal class AddSourceBox
  {
    private readonly WorldMenu menu;
    private string input = "";

    public AddSourceBox(WorldMenu menu)
    {
      this.menu = menu;
    }

    public void Draw()
    {
      GUILayout.Label("Add a world or a folder of worlds:");
      GUILayout.BeginHorizontal();

      // MinWidth(0) stops a long path widening the page
      input = GUILayout.TextField(input, GUILayout.MinWidth(0), GUILayout.ExpandWidth(true));

      if (GUILayout.Button("Add", GUILayout.Width(100)))
        menu.Pending.Set(Add);

      GUILayout.EndHorizontal();
    }

    private void Add()
    {
      if (input.Trim().Trim('"').Length == 0)
        return;

      if (!menu.Plugin.Sources.TryAdd(input, out var source, out var error))
      {
        menu.Status = error;
        return;
      }

      input = "";
      menu.Status = $"Added {source.Worlds.Count} worlds from {menu.NameOf(source)}.";
    }
  }
}
