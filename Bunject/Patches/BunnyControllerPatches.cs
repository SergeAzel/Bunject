using Bunject.Rules;
using Characters.Bunny;
using HarmonyLib;

namespace Bunject.Patches.BunnyControllerPatches
{
  [HarmonyPatch(typeof(BunnyController), nameof(BunnyController.HandleCarrotInLevelEatenByBunnyOutsideTheLevel))]
  internal static class HandleCarrotInLevelEatenByBunnyOutsideTheLevelPatch
  {
    private static bool Prefix()
    {
      return GameRules.Compatibility != GameCompatibility.V1_0_10;
    }
  }
}
