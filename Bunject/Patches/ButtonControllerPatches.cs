using Bunject.Menu;
using HarmonyLib;
using Misc;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.EventSystems;

namespace Bunject.Patches.ButtonControllerPatches
{
  // The Bunject window is IMGUI, so uGUI raycasts go straight through it to the title menu underneath
  // Exit still goes through, so a hovered button can let go
  [HarmonyPatch]
  internal class PointerEvents
  {
    private static IEnumerable<MethodBase> TargetMethods()
    {
      yield return AccessTools.Method(typeof(ButtonController), nameof(ButtonController.OnPointerEnter));
      yield return AccessTools.Method(typeof(ButtonController), nameof(ButtonController.OnPointerMove));
      yield return AccessTools.Method(typeof(ButtonController), nameof(ButtonController.OnPointerDown));
      yield return AccessTools.Method(typeof(ButtonController), nameof(ButtonController.OnPointerUp));
      yield return AccessTools.Method(typeof(ButtonController), nameof(ButtonController.OnPointerClick));
    }

    private static bool Prefix(PointerEventData eventData)
    {
      return eventData == null || !MenuDisplay.Covers(eventData.position);
    }
  }
}
