using Bunburrows;
using Bunject.Internal;
using Bunject.Levels;
using Characters.Bunny.Data;
using Computer.Opheline.Filters.Depth;
using HarmonyLib;

namespace Bunject.Patches.BunnyIdentityPatches
{
  [HarmonyPatch(typeof(BunnyIdentity), nameof(BunnyIdentity.MatchAgainstFilters))]
  internal class MatchAgainstFiltersPatch
  {
    private static bool Prefix(ref BunnyIdentity __instance, ref bool __result, DepthFilter depthFilter, ref bool useSpecificDepth, ref int depth)
    {
      if (!__instance.Bunburrow.IsCustomBunburrow() || useSpecificDepth)
        return true;

      var level = AssetsManager.LevelsLists[__instance.Bunburrow.ToBunburrowName()][__instance.InitialDepth];
      if ((ToDepthFilter(level.GetBunnyGroup()) & depthFilter) == 0)
      {
        __result = false;
        return false;
      }

      useSpecificDepth = true;
      depth = __instance.InitialDepth;
      return true;
    }

    private static DepthFilter ToDepthFilter(BunnyGroup group)
    {
      switch (group)
      {
        case BunnyGroup.Temple:
          return DepthFilter.Temple;
        case BunnyGroup.Hell:
          return DepthFilter.Hell;
        default:
          return DepthFilter.Regular;
      }
    }
  }
}
