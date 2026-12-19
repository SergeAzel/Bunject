using Bunject.Difficulty;
using Bunject.Dialogue;
using Bunject.Levels;
using Bunject.NewYardSystem.Model;
using Dialogue;
using Levels;
using Misc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Bunject.NewYardSystem.Levels
{
  public class BNYSLevelsList : ModLevelsList
  {
    public BNYSPlugin Bnys { get; set; }
    public BNYSModBunburrowBase ModBunburrow { get; set; }
    public bool PermitReloading { get; set; } = true;
    public bool DelayReloading { get; set; } = false;
    
    public new BNYSLevelObject this[int depth]
    {
      get { return base[depth] as BNYSLevelObject; }
      set { base[depth] = value; }
    }

    public override LevelObject LoadLevel(int depth, LoadingContext loadingContext)
    {
      if (depth > 0 && depth <= MaximumDepth)
      {
        var level = this[depth];
        if (level == null)
        {
          level = ScriptableObject.CreateInstance<BNYSLevelObject>();
          // Store off the ever-important burrow names and such
          level.BunburrowName = ModBunburrow.BurrowModel.Name;
          level.Depth = depth;

          ReloadLevel(depth, level);

          this[depth] = level;
        }
        else if (PermitReloading && level.ShouldReload && loadingContext == LoadingContext.LevelTransition)
        {
          ReloadLevel(depth, level);
        }

        return level;
      }
      else
      {
        Bnys.Logger.LogWarning($"{ModBunburrow.Name}: Depth requested, {depth}, exceeds burrow depth of {MaximumDepth}");
        return null;
      }
    }

    // Repopulates the levelObject from file contents
    private void ReloadLevel(int depth, BNYSLevelObject levelObject)
    {
      var metadata = ModBunburrow.LoadLevel(depth);

      levelObject.ShouldReload = PermitReloading && (ModBunburrow.World.Config.LiveReloading || metadata.LiveReloading);
      levelObject.LastReloadTime = DateTime.Now;
      levelObject.DelayReload = DelayReloading;

      PopulateLevel(levelObject, metadata, depth);
    }

    private LevelMetadata CreateDefaultLevelMetadata()
    {
      return new LevelMetadata()
      {
        Name = "Failed Level Load",
        LiveReloading = true,
        IsHell = false,
        IsTemple = false,
        Tools = new LevelTools()
      };
    }

    private void PopulateLevel(BNYSLevelObject levelObject, LevelMetadata levelConfig, int depth)
    {
      levelObject.name = $"Level {ModBunburrow.Name} - {levelConfig.Name}";

      levelObject.CustomNameKey = levelConfig.Name;
      levelObject.BunburrowStyle = BNYSPlugin.ResolveStyle(levelConfig.Style);

      if (levelConfig.Tools is LevelTools tools)
      {
        levelObject.NumberOfTraps = tools.Traps;
        levelObject.NumberOfPickaxes = tools.Pickaxes;
        levelObject.NumberOfCarrots = tools.Carrots;
        levelObject.NumberOfShovels = tools.Shovels;
      }
      levelObject.IsTemple = levelConfig.IsTemple;
      levelObject.IsHell = levelConfig.IsHell;
      levelObject.SetDifficulty(levelConfig.Difficulty);
      levelObject.SetPillarLimits(ToPillarLimits(levelConfig.Pillars));
      levelObject.SetBunnyGroup(ToBunnyGroup(levelConfig.BunnyGroup));

      levelObject.Content = levelConfig.Content;

      if (levelConfig.Hints is List<LevelHint> hints)
        levelObject.Solutions = hints.Select(hint =>
        {
          var solution = new Solution();
          var t = HarmonyLib.Traverse.Create(solution);
          t.Field<Vector2Int>("position").Value = new Vector2Int(hint.PositionX, hint.PositionY);
          t.Field<Misc.Direction>("orientation").Value = (Misc.Direction)hint.Orientation;
          return solution;
        }).ToList();

      levelObject.TeleportPosition = ToTeleportPosition(levelConfig);

      levelObject.Dialogues = new List<DialogueObject>();
      levelObject.OphelineDialogues = new List<NPCDialogueObject>();
      levelObject.HerbeDialogues = new List<NPCDialogueObject>();

      if (levelConfig.Dialogues != null)
      {
        levelObject.Dialogues = levelConfig.Dialogues.ConvertAll(dialogue => (DialogueObject)ToCustomDialogueObject(dialogue));
      }

      if (levelConfig.OphelineDialogues != null)
      {
        levelObject.OphelineDialogues = levelConfig.OphelineDialogues.ConvertAll(ToNPCDialogueObject);
      }

      if (levelConfig.HerbeDialogues != null)
      {
        levelObject.HerbeDialogues = levelConfig.HerbeDialogues.ConvertAll(ToNPCDialogueObject);
      }
    }

    private static Bunject.Levels.BunnyGroup? ToBunnyGroup(string name)
    {
      if (!BunnyGroups.TryParse(name, out var group))
        return null;

      return (Bunject.Levels.BunnyGroup)group;
    }

    private static Bunject.Levels.PillarLimits ToPillarLimits(Model.PillarLimits limits)
    {
      if (limits == null)
        return null;

      return new Bunject.Levels.PillarLimits { Bunnies = limits.Bunnies, Babies = limits.Babies, HomeCaptures = limits.HomeCaptures };
    }

    private static Vector2Int ToTeleportPosition(LevelMetadata levelConfig)
    {
      if (levelConfig.TeleportX.HasValue && levelConfig.TeleportY.HasValue)
        return new Vector2Int(levelConfig.TeleportX.Value, levelConfig.TeleportY.Value);
      return new Vector2Int(-1, -1);
    }

    // Need this ugly workaround so CustomDialogueObjects can be instantiated properly
    private static CustomDialogueObject ToCustomDialogueObject(LevelDialogue dialogue)
    {
      var result = ScriptableObject.CreateInstance<CustomDialogueObject>();
      result.name = "BNYS::" + dialogue.Name;
      result.DialogueLines = ToDialogueLines(dialogue.Lines);
      result.RequiresBunnyToPassBeforePlaying = dialogue.RequiresBunnyToPassBeforePlaying;
      result.RequiresNoBunnyCaptureThisLevel = dialogue.RequiresNoBunnyCaptureThisLevel;
      result.RequiresSpecificEntryDirection = dialogue.RequiresSpecificEntryDirection;
      result.SpecificEntryDirection = (Misc.Direction)dialogue.SpecificEntryDirection;
      result.RequiresBunnyAtSpecificRelativePosition = dialogue.RequiresBunnyAtSpecificRelativePosition;
      result.SpecificBunnyRelativePositions = new List<Vector2Int>();
      if (dialogue.SpecificBunnyRelativePositions != null)
      {
        foreach (var position in dialogue.SpecificBunnyRelativePositions)
        {
          if (position.Length > 1)
            result.SpecificBunnyRelativePositions.Add(new Vector2Int(position[0], position[1]));
        }
      }
      result.ShouldForceTurnPaqueretteAtStart = dialogue.ShouldForceTurnPaqueretteAtStart;
      result.ForceTurnPaqueretteDirection = (Misc.Direction)dialogue.ForceTurnPaqueretteDirection;

      // Force ShouldOnlyPlayOnce on all dialogues with tools, it can lead to unexpected behaviour otherwise
      // i.e. infinite tools
      result.ShouldPlayOnlyOncePerSave = dialogue.ShouldOnlyPlayOnce || GivesTools(result.DialogueLines);
      return result;
    }

    private static List<DialogueLine> ToDialogueLines(List<LevelDialogueLine> lines)
    {
      if (lines == null)
        return new List<DialogueLine>();
      return lines.ConvertAll(ToDialogueLine);
    }

    private static DialogueLine ToDialogueLine(LevelDialogueLine line)
    {
      return new CustomDialogueLine() { Headshot = line.Headshot, Content = line.Content, Tools = ToDialogueTools(line.Tools) };
    }

    private static bool GivesTools(IEnumerable<DialogueLine> lines)
    {
      return lines.OfType<CustomDialogueLine>().Any(line => line.Tools.HasAny);
    }

    private static DialogueTools ToDialogueTools(LevelTools tools)
    {
      if (tools == null)
        return new DialogueTools();
      return new DialogueTools() { Traps = tools.Traps, Pickaxes = tools.Pickaxes, Shovels = tools.Shovels, Carrots = tools.Carrots };
    }

    private static NPCDialogueObject ToNPCDialogueObject(LevelNPCDialogue dialogue)
    {
      var result = ScriptableObject.CreateInstance<NPCDialogueObject>();
      result.name = "BNYS::" + dialogue.Name;
      result.DialogueLines = ToDialogueLines(dialogue.Lines);
      result.RequiredCaptures = dialogue.RequiredCaptures;
      result.RequiredBabies = dialogue.RequiredBabies;
      result.RequiredHomeCaptures = dialogue.RequiredHomeCaptures;

      // Again, force ShouldOnlyPlayOnce on all dialogues with tools
      result.ShouldOnlyPlayOnce = dialogue.ShouldOnlyPlayOnce || GivesTools(result.DialogueLines);
      return result;
    }
  }
}