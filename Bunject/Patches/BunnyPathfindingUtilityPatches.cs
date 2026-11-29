using Bunject.Rules;
using Characters.Bunny;
using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Tiling.Behaviour;

namespace Bunject.Patches.BunnyPathfindingUtilityPatches
{
  // Since 1.1.x, a bunny at a fork in a tunnel won't trespass out of the level if the other option is safe to pursue.
  // 1.0.10 just obeyed normal left-right priority ordering rules - force-failing the "startTile is WallTile" check emulates that behavior.
  [HarmonyPatch]
  internal static class TunnelTrespassGuardPatch
  {
    private static IEnumerable<MethodBase> TargetMethods()
    {
      yield return AccessTools.Method(typeof(BunnyPathfindingUtility), nameof(BunnyPathfindingUtility.GetFleeingDirection));
      yield return AccessTools.Method(typeof(BunnyPathfindingUtility), nameof(BunnyPathfindingUtility.GetFleeingDirectionAtSpawnWithPaquerette));
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
      var mask = AccessTools.Method(typeof(TunnelTrespassGuardPatch), nameof(MaskWall));
      var count = 0;
      foreach (var instruction in instructions)
      {
        yield return instruction;
        if (instruction.opcode == OpCodes.Isinst && Equals(instruction.operand, typeof(WallTile)))
        {
          count++;
          yield return new CodeInstruction(OpCodes.Call, mask);
        }
      }

      if (count == 0)
        UnityEngine.Debug.LogWarning($"[Bunject] No tunnel guard found in {original.Name}; legacy pathfinding won't apply there.");
    }

    private static object MaskWall(object wallTile)
    {
      return GameRules.Compatibility == GameCompatibility.V1_0_10 ? null : wallTile;
    }
  }
}
