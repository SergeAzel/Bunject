using Bunject.Internal;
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

      if ((ToDepthFilter(__instance.GetDepthType()) & depthFilter) == 0)
      {
        __result = false;
        return false;
      }

      useSpecificDepth = true;
      depth = __instance.InitialDepth;
      return true;
    }

    private static DepthFilter ToDepthFilter(DepthType depthType)
    {
      switch (depthType)
      {
        case DepthType.Temple:
          return DepthFilter.Temple;
        case DepthType.Hell:
        case DepthType.HellTemple:
          return DepthFilter.Hell;
        default:
          return DepthFilter.Regular;
      }
    }
  }
}
