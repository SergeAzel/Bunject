using Bunject.Rules;
using Characters.Bunny.Data;
using HarmonyLib;
using Tiling.Behaviour;

namespace Bunject.Patches.BunnyActionResolverPatches
{
  [HarmonyPatch(typeof(BunnyActionResolver), nameof(BunnyActionResolver.ConsumeCarrot))]
  internal static class ConsumeCarrotPatch
  {
    private static void Prefix(BunnyIdentity bunnyIdentity, FloorTile carrotTile)
    {
      if (!carrotTile.HoldsACarrot || GameRules.Compatibility != GameCompatibility.V1_0_10)
        return;

      var state = GameManager.LevelStates.CurrentLevelState;
      if (bunnyIdentity.Bunburrow != state.LevelIdentity.Bunburrow || bunnyIdentity.InitialDepth != state.LevelIdentity.Depth)
        state.SetOutsiderCarrotEaten(true);
    }
  }
}
