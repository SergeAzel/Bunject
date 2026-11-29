using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Bunject.Menu
{
  internal class MenuDisplay : MonoBehaviour
  {
    // TODO: Menu styling and make it auto-size based on internal content.  For now, this is acceptable :(
    private Rect windowRect = new Rect(20, 20, 0, 0);
    private List<IMenuSource> menuSources = null;
    private int activeMenu = 0;

    private const float guiScale = 2;
    private const float reservedHeight = 100;
    private readonly Dictionary<IMenuSource, Vector2> scrollPositions = new Dictionary<IMenuSource, Vector2>();
    private readonly Dictionary<IMenuSource, float> contentHeights = new Dictionary<IMenuSource, float>();

    private static Rect? shownRect;


    private void OnGUI()
    {
      float scaleX = guiScale;
      float scaleY = guiScale;
      Vector3 scale = new Vector3(scaleX, scaleY, 1.0f);

      // Apply the scaling matrix to all subsequent GUI calls
      GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, scale);

      menuSources = BunjectAPI.MenuOptions.ToList();
      if (menuSources.Count > 0)
      {
        activeMenu = activeMenu % menuSources.Count;

        var rect = GUILayout.Window(0, windowRect, RenderWindow, "Bunject", GUILayout.MinWidth(400), GUILayout.MinHeight(50));
        if (Event.current.type == EventType.Repaint)
          shownRect = rect;
      }
      else
      {
        shownRect = null;
      }
    }

    private void OnDisable()
    {
      shownRect = null;
    }

    internal static bool Covers(Vector2 screenPosition)
    {
      if (!shownRect.HasValue)
        return false;

      return shownRect.Value.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y) / guiScale);
    }

    private float AvailableHeight => Screen.height / guiScale - reservedHeight;

    private void RenderWindow(int windowId)
    {
      // Picked before the < > buttons, so a page switch waits for the next layout pass
      var source = menuSources[activeMenu];

      GUILayout.BeginVertical();
      GUILayout.BeginHorizontal();
      if (menuSources.Count > 1)
      {
        if (GUILayout.Button("<"))
        {
          activeMenu = (activeMenu + menuSources.Count - 1) % menuSources.Count;
        }
        GUILayout.Label(source.MenuTitle);

        if (GUILayout.Button(">"))
        {
          activeMenu = (activeMenu + 1) % menuSources.Count;
        }
      }
      GUILayout.EndHorizontal();

      scrollPositions.TryGetValue(source, out var scroll);
      contentHeights.TryGetValue(source, out var contentHeight);

      // Auto-sized windows shrink a scroll view to 32px, so it gets the page's height from the last repaint instead
      // A page ending in a label measures a few px short and showed a needless scrollbar (not sure why), hence the slack
      var height = Mathf.Min(contentHeight > 0 ? contentHeight + 6 : 0, AvailableHeight);
      scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(height));
      source.DrawMenuOptions();

      var end = GUILayoutUtility.GetRect(0, 0);
      if (Event.current.type == EventType.Repaint)
        contentHeights[source] = end.y;

      GUILayout.EndScrollView();

      // Before the first measurement the view is 0px tall and its scrollbar sits at the bottom
      if (height > 0)
        scrollPositions[source] = scroll;

      GUILayout.EndVertical();
    }
  }
}
