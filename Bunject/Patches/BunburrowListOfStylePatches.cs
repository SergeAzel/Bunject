using Bunburrows;
using Bunject.Internal;
using Characters.Bunny.Data;
using HarmonyLib;
using Levels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Bunject.Patches.BunburrowsListOfStylesPatches
{
  [HarmonyPatch]
  class IndexerPatch
  {
    private static MethodBase TargetMethod()
    {
      return typeof(BunburrowsListOfStyles).GetProperties().First(pi => pi.GetIndexParameters().Length == 1).GetGetMethod();
    }

    private static BunburrowStyle Postfix(BunburrowStyle __result, Bunburrow bunburrow)
    {
      var bunb = bunburrow;
      if (bunb.IsCustomBunburrow())
        return BunburrowManager.Bunburrows.FirstOrDefault(bb => bb.ID == (int)bunb)?.ModBunburrow?.Style ?? __result;
      return __result;
    }
  }

  [HarmonyPatch(typeof(BunburrowsListOfStyles), nameof(BunburrowsListOfStyles.GetBunburrowStyleForBunnyIdentity))]
  class GetBunburrowStyleForBunnyIdentityPatch
  {
    private static BunburrowStyle Postfix(BunburrowStyle __result, BunnyIdentity bunnyIdentity)
    {
      if (bunnyIdentity.Bunburrow.IsCustomBunburrow())
        return AssetsManager.LevelsLists[bunnyIdentity.Bunburrow.ToBunburrowName()][bunnyIdentity.InitialDepth].BunburrowStyle;
      return __result;
    }
  }

  [HarmonyPatch(typeof(BunburrowsListOfStyles), nameof(BunburrowsListOfStyles.GetBunburrowStyleForLevelIdentity))]
  class GetBunburrowStyleForLevelIdentityPatch
  {
    private static BunburrowStyle Postfix(BunburrowStyle __result, LevelIdentity levelIdentity)
    {
      if (levelIdentity.Bunburrow.IsCustomBunburrow())
        return AssetsManager.LevelsLists[levelIdentity.Bunburrow.ToBunburrowName()][levelIdentity.Depth].BunburrowStyle;
      return __result;
    }
  }
}