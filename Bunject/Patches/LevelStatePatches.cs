using Bunject.Internal;
using Bunject.Rules;
using Characters.Bunny.Data;
using HarmonyLib;
using State;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bunject.Patches.LevelStatePatches
{
  [HarmonyPatch(typeof(LevelState), nameof(LevelState.HandleBunnyCapture))]
  internal class LevelStatePatch_HandleBunnyCapture
  {
    private static void Postfix(BunnyCaptureData bunnyCaptureData)
    {
      var capData = bunnyCaptureData;
      BunjectAPI.Forward.OnBunnyCapture(capData.BunnyIdentity, capData.IsHomeCapture);
    }
  }

  [HarmonyPatch(typeof(LevelState), nameof(LevelState.HandleLevelReset))]
  internal class LevelStatePatch_HandleLevelReset
  {
    private static void Postfix(LevelState __instance)
    {
      __instance.SetOutsiderCarrotEaten(false);
    }
  }

  [HarmonyPatch(typeof(LevelState), nameof(LevelState.ResetExitSpecificData))]
  internal class LevelStatePatch_ResetExitSpecificData
  {
    private static void Postfix(LevelState __instance)
    {
      var action = __instance.LevelEndState.LastPlayerAction;
      if (action == null)
        __instance.SetOutsiderCarrotEaten(false);
      else if (action.TryGetOutsiderCarrotEaten(out var eaten))
        __instance.SetOutsiderCarrotEaten(eaten);
    }
  }
}
