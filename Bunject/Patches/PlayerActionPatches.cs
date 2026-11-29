using Bunject.Rules;
using HarmonyLib;
using State;

namespace Bunject.Patches.PlayerActionPatches
{
  [HarmonyPatch(typeof(PlayerAction), MethodType.Constructor)]
  internal static class ConstructorPatch
  {
    private static void Postfix(PlayerAction __instance)
    {
      var state = GameManager.LevelStates?.CurrentLevelState;
      if (state != null && GameRules.Compatibility == GameCompatibility.V1_0_10)
        __instance.SnapshotOutsiderCarrotEaten(state);
    }
  }

  [HarmonyPatch(typeof(PlayerAction), nameof(PlayerAction.Undo))]
  internal static class UndoPatch
  {
    private static void Postfix(PlayerAction __instance)
    {
      if (__instance.TryGetOutsiderCarrotEaten(out var eaten))
        GameManager.LevelStates.CurrentLevelState.SetOutsiderCarrotEaten(eaten);
    }
  }
}
