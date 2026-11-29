using Bunburrows;
using Bunject.Internal;
using Bunject.Levels;
using HarmonyLib;
using Levels;
using Newtonsoft.Json;
using Saving.Architecture;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Tiling.Behaviour;
using UnityEngine;

namespace Bunject.Patches.GameManagerPatches
{
  // Correct the burrow provided by dialogues to the HandleDialogueEvent proc
  [HarmonyPatch(typeof(GameManager), nameof(GameManager.HandleDialogueEvent))]
  class HandleDialogueEventPatches
  {
    private static void Prefix(string eventKey, ref Bunburrows.Bunburrow? bunburrowInfo)
    {
      if (eventKey == "release")
      {
        bunburrowInfo = PaqueretteActionResolverPatches.HandleTalkButtonPressPatches.targetBurrow;
        PaqueretteActionResolverPatches.HandleTalkButtonPressPatches.targetBurrow = null;
      }
    }
  }

  [HarmonyPatch(typeof(GameManager), nameof(GameManager.HandleRappelling))]
  class HandleRappellingPatches
  {
    static MethodInfo StartLevelTransition = typeof(GameManager).GetMethod("StartLevelTransition", BindingFlags.NonPublic | BindingFlags.Static);

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
      int state = 0;
      foreach (var instruction in instructions)
      {
        switch (state)
        {
          case 0:
            // only replace second transition
            if (instruction.Calls(StartLevelTransition))
              state++;
            break;
          case 1:
            if (instruction.Calls(StartLevelTransition))
            {
              yield return CodeInstruction.Call(typeof(HandleRappellingPatches), nameof(HandleRappellingPatches.StartLevelRappellingTransition));
              state++;
              continue;
            }
            break;
        }
        yield return instruction;
      }
    }



    // signature must match StartLevelTransition
    private static void StartLevelRappellingTransition(LevelObject surfaceLevel, LevelTransitionType levelTransitionType, LevelIdentity levelIdentity, LevelIdentity? elevatorTargetLevelIdentity)
    {
      // get previous bunburrow
      Bunburrows.Bunburrow previous = Traverse.Create<GameManager>().Field<Bunburrows.Bunburrow>("previousBunburrow").Value;

      var targetSurfaceLevel = BunjectAPI.Forward.LoadBurrowSurfaceLevel(AssetsManager.LevelsLists[previous.ToBunburrowName()].name, surfaceLevel);

      // slow but not like its called every frame
      StartLevelTransition.Invoke(null, new object[] { targetSurfaceLevel, levelTransitionType, levelIdentity, elevatorTargetLevelIdentity });
    }
  }

  [HarmonyPatch(typeof(GameManager), "StartLevelTransition")]
  class StartLevelTransitionPatches
  {
    private static void Prefix(ref LevelObject levelObject, LevelIdentity levelIdentity)
    {
    }
  }

  [HarmonyPatch(typeof(GameManager), "GeneralProgression", MethodType.Setter)]
  class SetGeneralProgressionPatches
  {
    private static void Prefix(GeneralProgression value)
    {
      BunjectAPI.Forward.OnProgressionLoaded(value);
    }
  }


  [HarmonyPatch(typeof(GameManager), nameof(GameManager.HandleSurfaceElevatorUse))]
  internal class HandleSurfaceElevatorUsePatch
  {
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
    {
      var codes = new List<CodeInstruction>(instructions);
      var TryGetValue = AccessTools.Method(typeof(IReadOnlyDictionary<string, LevelIdentity>), nameof(IReadOnlyDictionary<string, LevelIdentity>.TryGetValue));
      var index = codes.FindIndex(x => x.Calls(TryGetValue));
      if (index >= 0 && index + 2 < codes.Count && codes[index + 1].Branches(out _))
      {
        Label l = il.DefineLabel();
        codes.Insert(index + 2, new CodeInstruction(OpCodes.Nop).WithLabels(l));
        codes.InsertRange(index + 1, new List<CodeInstruction>()
        {
          new CodeInstruction(OpCodes.Brtrue, l),
          new CodeInstruction(OpCodes.Ldarg_0),
          new CodeInstruction(OpCodes.Ldloca, 0),
          new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(HandleSurfaceElevatorUsePatch), nameof(HandleSurfaceElevatorUsePatch.Infix))),
        });
      }
      return codes;
    }

    private static bool Infix(string elevatorName, out LevelIdentity level)
    {
      return ElevatorManager.IsElevatorUnlock(elevatorName, out level);
    }
  }
  
  [HarmonyPatch(typeof(GameManager), "Init")]
  internal class Init
  {
    public static System.Collections.IEnumerator Postfix(System.Collections.IEnumerator __result)
    {

      while (__result.MoveNext())
      {
        var item = __result.Current;
        yield return item;
      }
      yield return ElevatorManager.ExtractElevatorProgression();
      
      // Load character headshots for dialogues
      Bunject.Dialogue.HeadshotManager.GetAllHeadshots();
    }
  }

  [HarmonyPatch(typeof(GameManager), "InstantiateBunburrowEntrySigns")]
  internal class InstantiateBunburrowEntrySignsPatch
  {
    internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator il)
    {
      var tileLevelData_LeftTile = AccessTools.PropertyGetter(typeof(TileLevelData), nameof(TileLevelData.LeftTile));
      int state = 0;
      foreach (var code in instructions)
      {
        yield return code;
        switch (state)
        {
          case 0:
            if (code.Calls(tileLevelData_LeftTile))
            {
              state = 1;
            }
            break;
          case 1:
            if (code.IsStloc())
            {
              yield return new CodeInstruction(OpCodes.Ldloc_2);
              yield return new CodeInstruction(OpCodes.Ldloc_3);
              yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(InstantiateBunburrowEntrySignsPatch), nameof(GetSignTile)));
              yield return new CodeInstruction(OpCodes.Stloc_3);
              state = 2;
            }
            break;
        }
      }
    }

    private static FloorTile GetSignTile(BunburrowEntryTile currentHole, FloorTile otherwise)
    {
      FloorTile res = otherwise;
      if (currentHole.Bunburrow is Bunburrow b && b.IsCustomBunburrow() && b.GetModBunburrow() is IModBunburrow modBurrow)
      {
        if (!modBurrow.HasSign)
        {
          // Override... prevent sign?
          res = null;
        }
        else if (!modBurrow.HasEntrance)
        {
          // If sign with no entrance.. replace entry hole with sign?
          res = currentHole;
        }
        else if (modBurrow.OverrideSignCoordinate() is Vector2Int coordinate)
        {
          // If it doesn't cast as FloorTile, implicit failure.
          res = LevelBuilderExtensions.GetTileInListByCoordinates(GameManager.CurrentLevel.Tiles.ToList(), coordinate.y, coordinate.x) as FloorTile ?? res;
        }
      }
      return res;
    }
  }

  [HarmonyPatch(typeof(GameManager), "LoadLevel")]
  internal class LoadLevelPatches
  {
    public static void Prefix(ref LevelObject levelObject, LevelIdentity levelIdentity, LevelTransitionType levelTransitionType)
    {
      var levelIdent = levelIdentity;

      // If i'm being honest, I dont recall at all what the intention of this block is
      if (levelTransitionType != LevelTransitionType.Elevator)
      {
        //Attempt to find this level's mod list
        if (levelIdent.Bunburrow.IsCustomBunburrow())
        {
          var modBunburrow = levelIdent.Bunburrow.GetModBunburrow();
          if (modBunburrow != null && modBunburrow.GetLevels() is LevelsList levelsList)
          {
            var previousState = CurrentLoadingContext.Value;
            try
            {
              CurrentLoadingContext.Value = LoadingContext.LevelTransition;
              // Forcefully reload the level with the "LevelTransition" context - signifying that paquerette is entering this level
              levelObject = levelsList[levelIdent.Depth];
            }
            finally
            {
              CurrentLoadingContext.Value = previousState;
            }
          }
        }
      }

      // Give one last chance for plugins to modify level details
      levelObject = BunjectAPI.Forward.OnLevelLoad(levelObject, levelIdent);
    }
  }

  [HarmonyPatch(typeof(GameManager), nameof(LoadLevelAtUndo))]
  internal class LoadLevelAtUndo
  {
    public static void Prefix(ref LevelObject levelObject, LevelIdentity levelIdentity)
    {
      // Give one last chance for plugins to modify level details
      levelObject = BunjectAPI.Forward.OnLevelLoad(levelObject, levelIdentity);
    }
  }

  [HarmonyPatch(typeof(GameManager), nameof(LoadLevelFromSave))]
  internal class LoadLevelFromSave
  {
    public static void Prefix(ref LevelObject levelObject, ref LevelTransitionType levelTransitionType, LevelIdentity levelIdentity)
    {
      levelObject = BunjectAPI.Forward.OnLevelLoad(levelObject, levelIdentity);

      // Address a rare or improbable scenario where a save file gets corrupted without a required field
      var startState = GameManager.LevelStates.CurrentLevelState.LevelStartState;
      if (!startState.InitialPaquerettePosition.HasValue && levelTransitionType != LevelTransitionType.Forced
        && (levelTransitionType == LevelTransitionType.Side || (levelTransitionType == LevelTransitionType.Up && !levelObject.IsSurface)))
        levelTransitionType = LevelTransitionType.Forced;
    }
  }
}
