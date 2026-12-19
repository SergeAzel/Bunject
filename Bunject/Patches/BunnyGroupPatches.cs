using Achievements;
using Bunject.Levels;
using HarmonyLib;
using Levels;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace Bunject.Patches.BunnyGroupPatches
{
  // Every place the game sorts a captured bunny into regular/temple/hell by its home level's flags
  [HarmonyPatch]
  internal class BunnyGroupSortingPatch
  {
    private static IEnumerable<MethodBase> TargetMethods()
    {
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.GetBunniesCountByBunburrow));
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.GetTotalBunniesCount));
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.HasCaughtHellBunny));
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.HasCaughtTempleBunny));
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.HasEverCaughtHellBunny));
      yield return AccessTools.Method(typeof(GeneralProgression), nameof(GeneralProgression.HasEverCaughtTempleBunny));
      yield return AccessTools.Method(typeof(AchievementsManager), nameof(AchievementsManager.HandleBunnyCaught));
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
      var isHell = AccessTools.PropertyGetter(typeof(LevelObject), nameof(LevelObject.IsHell));
      var isTemple = AccessTools.PropertyGetter(typeof(LevelObject), nameof(LevelObject.IsTemple));
      var count = 0;
      foreach (var instruction in instructions)
      {
        if (instruction.Calls(isHell))
        {
          count++;
          yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BunnyGroupSortingPatch), nameof(IsHell)));
        }
        else if (instruction.Calls(isTemple))
        {
          count++;
          yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BunnyGroupSortingPatch), nameof(IsTemple)));
        }
        else
          yield return instruction;
      }

      if (count == 0)
        UnityEngine.Debug.LogWarning($"[Bunject] No hell/temple checks found in {original.Name}; bunny groups won't apply there.");
    }

    // No override: the level's own flag, so core levels behave as before
    private static bool IsHell(LevelObject level)
    {
      return level.TryGetBunnyGroup(out var group) ? group == BunnyGroup.Hell : level.IsHell;
    }

    private static bool IsTemple(LevelObject level)
    {
      return level.TryGetBunnyGroup(out var group) ? group == BunnyGroup.Temple : level.IsTemple;
    }
  }
}
