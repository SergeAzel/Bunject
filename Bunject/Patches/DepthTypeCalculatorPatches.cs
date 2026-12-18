using Bunburrows;
using Bunject.Internal;
using Characters.Bunny.Data;
using HarmonyLib;

namespace Bunject.Patches.DepthTypeCalculatorPatches
{
  [HarmonyPatch(typeof(DepthTypeCalculator), nameof(DepthTypeCalculator.GetDepthType))]
  internal class GetDepthTypePatch
  {
    private static bool Prefix(ref DepthType __result, int depth, Bunburrow bunburrow)
    {
      if (!bunburrow.IsCustomBunburrow())
        return true;

      var level = AssetsManager.LevelsLists[bunburrow.ToBunburrowName()][depth];
      if (level.IsHell)
        __result = level.IsTemple ? DepthType.HellTemple : DepthType.Hell;
      else
        __result = level.IsTemple ? DepthType.Temple : DepthType.Normal;
      return false;
    }
  }
}
