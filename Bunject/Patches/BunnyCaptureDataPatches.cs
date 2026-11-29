using Bunject.Rules;
using Characters.Bunny.Data;
using HarmonyLib;

namespace Bunject.Patches.BunnyCaptureDataPatches
{
  [HarmonyPatch(typeof(BunnyCaptureData), MethodType.Constructor, typeof(BunnyIdentity), typeof(bool))]
  internal static class ConstructorPatch
  {
    private static readonly AccessTools.StructFieldRef<BunnyCaptureData, bool> isHomeCapture =
      AccessTools.StructFieldRefAccess<BunnyCaptureData, bool>(nameof(BunnyCaptureData.IsHomeCapture));

    private static readonly AccessTools.StructFieldRef<BunnyCaptureData, bool> failsAtCaptureOnly =
      AccessTools.StructFieldRefAccess<BunnyCaptureData, bool>(nameof(BunnyCaptureData.DoesHomeCaptureFailAtCaptureOnly));

    private static void Postfix(ref BunnyCaptureData __instance)
    {
      if (!__instance.IsHomeCapture || GameRules.Compatibility != GameCompatibility.V1_0_10)
        return;

      if (!GameManager.LevelStates.CurrentLevelState.IsOutsiderCarrotEaten())
        return;

      isHomeCapture(ref __instance) = false;
      failsAtCaptureOnly(ref __instance) = true;
    }
  }
}
