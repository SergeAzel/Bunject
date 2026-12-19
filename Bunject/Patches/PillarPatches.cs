using Bunject.Dialogue;
using Bunject.Levels;
using Characters;
using Dialogue;
using HarmonyLib;
using Levels;
using Misc.EndPillars;
using State;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tiling.Behaviour;
using UnityEngine;

namespace Bunject.Patches.PillarPatches
{
  internal class PillarHoleTile : ExitTile
  {
    public PillarHoleTile(Vector2Int position) : base(position) { }
  }

  internal static class PillarLocks
  {
    private const string HolesPositionsField = "holesPositions";

    public static bool TryGetLimits(out PillarLimits limits)
    {
      limits = null;
      return GameManager.CurrentLevel?.BaseData is LevelObject level && level.TryGetPillarLimits(out limits);
    }

    public static bool IsFull(EndPillar pillar, PillarLimits limits)
    {
      return GetFill(pillar, limits) >= 1f;
    }

    public static float GetFill(EndPillar pillar, PillarLimits limits)
    {
      var limit = limits.GetLimit(pillar);
      return limit <= 0 ? 1f : (float)GetCount(pillar) / limit;
    }

    public static int GetCount(EndPillar pillar)
    {
      var (bunnies, homeCaptures, babies) = GameManager.GeneralProgression.GetPillarsProgress();
      return pillar == EndPillar.Baby ? babies : pillar == EndPillar.Home ? homeCaptures : bunnies;
    }

    public static bool TryGetFacedPillar(out EndPillar pillar, out int remaining)
    {
      pillar = EndPillar.Bunny;
      remaining = 0;
      var paquerette = GameManager.PaqueretteController;
      if (!(paquerette?.CurrentTile?.GetAdjacentTile(paquerette.FacedDirection) is PillarTile tile) || !TryGetLimits(out var limits))
        return false;

      pillar = EndPillarExtensions.FromIDToEndPillar(tile.PillarID);
      remaining = limits.GetLimit(pillar) - GetCount(pillar);
      return true;
    }

    public static void OpenHolesIfFull()
    {
      if (!TryGetLimits(out var limits))
        return;

      var allFull = GameManager.CurrentLevel.PillarTiles.Count > 0
        && GameManager.CurrentLevel.PillarTiles.All(tile => IsFull(EndPillarExtensions.FromIDToEndPillar(tile.PillarID), limits));

      foreach (var tile in GameManager.CurrentLevel.Tiles.ToList())
      {
        var hole = tile as PillarHoleTile;
        if (allFull && tile is AbyssTile lockedHole)
          hole = OpenHole(lockedHole);
        if (hole != null)
          AddHolePosition(hole.Position);
      }
    }

    private static PillarHoleTile OpenHole(AbyssTile lockedHole)
    {
      var hole = new PillarHoleTile(lockedHole.Position);
      GameManager.CurrentLevel.ReplaceTileInMap(lockedHole, hole);

      if (GameManager.PaqueretteController.CurrentTile == lockedHole)
        GameManager.PaqueretteController.ForceChangeCurrentTile(hole);
      foreach (var bunny in GameManager.BunniesInLevel)
        if (bunny.CurrentTile == lockedHole)
          bunny.ForceChangeCurrentTile(hole);

      hole.UpdateHoleSprite();
      return hole;
    }

    public static void AddHolePosition(Vector2Int position)
    {
      var positions = Traverse.Create(GameManager.LevelStates.CurrentLevelState).Field<List<Vector2Int>>(HolesPositionsField).Value;
      if (!positions.Contains(position))
        positions.Add(position);
    }

    public static bool IsOnPillarsExitTile()
    {
      return GameManager.PaqueretteController.CurrentTile is AbyssTile;
    }
  }

  internal static class PillarSprites
  {
    private const string SheetResource = "Bunject.Pillars.png";
    private const int CellWidth = 16;
    private const int CellHeight = 48;
    // Rows of Pillars.png; the game's own pillars are drawn in sheet 8
    private const int FirstSheet = 1;
    private const int LastSheet = 7;

    private static readonly Dictionary<(int, int), Sprite> sprites = new Dictionary<(int, int), Sprite>();
    private static Texture2D sheet;

    // Column of Pillars.png that holds the game's sprite of this name, or -1
    private static int GetSpritesheetColumn(string spriteName)
    {
      switch (spriteName)
      {
        case "pillar_bun": return 0;
        case "pillar_bun_light": return 1;
        case "pillar_baby": return 2;
        case "pillar_baby_light": return 3;
        case "pillar_home": return 4;
        case "pillar_home_light": return 5;
        case "pillar_background": return 6;
        case "pillar_fill": return 7;
        default: return -1;
      }
    }

    public static Sprite Match(Sprite sprite)
    {
      // Column corresponds to sprite, row to style
      var column = GetSpritesheetColumn(sprite.name);
      var row = GameManager.CurrentLevel.BaseData.BunburrowStyle.SpriteSheetsID;

      if (column < 0 || row < FirstSheet || row > LastSheet)
        return sprite;

      if (!sprites.TryGetValue((column, row), out var matched))
      {
        if (sheet == null)
          sheet = LoadSheet();

        var size = sprite.rect.size;
        var cell = new Rect(column * CellWidth, sheet.height - row * CellHeight, size.x, size.y);
        matched = Sprite.Create(sheet, cell, sprite.pivot / size, sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, sprite.border);
        matched.name = sprite.name;
        sprites[(column, row)] = matched;
      }
      return matched;
    }

    private static Texture2D LoadSheet()
    {
      using (var stream = typeof(PillarSprites).Assembly.GetManifestResourceStream(SheetResource))
      using (var bytes = new MemoryStream())
      {
        stream.CopyTo(bytes);
        var texture = new Texture2D(2, 2) { filterMode = FilterMode.Point };
        texture.LoadImage(bytes.ToArray());
        return texture;
      }
    }
  }

  [HarmonyPatch(typeof(EndPillarController), "UpdatePillar")]
  internal class UpdatePillarPatch
  {
    private const float GaugeHeight = 2f;
    private const int SortingOrderPerRow = 100;

    private static bool Prefix(TileLevelData ___tile, EndPillar ___endPillar, SpriteRenderer ___pillarSpriteRenderer, SpriteRenderer ___gaugeSpriteRenderer, SpriteRenderer ___backgroundSpriteRenderer)
    {
      if (!PillarLocks.TryGetLimits(out var limits))
        return true;

      var fill = PillarLocks.GetFill(___endPillar, limits);
      ___pillarSpriteRenderer.sprite = PillarSprites.Match(AssetsManager.EndPillarsSprites.GetSprite(___endPillar, fill >= 1f));
      ___gaugeSpriteRenderer.sprite = PillarSprites.Match(___gaugeSpriteRenderer.sprite);
      ___backgroundSpriteRenderer.sprite = PillarSprites.Match(___backgroundSpriteRenderer.sprite);
      ___gaugeSpriteRenderer.size = new Vector2(___gaugeSpriteRenderer.size.x, Mathf.Clamp(fill * GaugeHeight, 0f, GaugeHeight));

      var sortingOrder = -___tile.Position.y * SortingOrderPerRow;
      ___pillarSpriteRenderer.sortingOrder = sortingOrder + 2;
      ___gaugeSpriteRenderer.sortingOrder = sortingOrder + 1;
      ___backgroundSpriteRenderer.sortingOrder = sortingOrder;

      PillarLocks.OpenHolesIfFull();
      return false;
    }
  }

  [HarmonyPatch(typeof(PaqueretteActionResolver), nameof(PaqueretteActionResolver.HandleShovelButtonPress))]
  internal class HandleShovelButtonPressPatch
  {
    private static bool Prefix() => !PillarLocks.IsOnPillarsExitTile();
  }

  [HarmonyPatch(typeof(PaqueretteActionResolver), nameof(PaqueretteActionResolver.HandleTrapButtonPress))]
  internal class HandleTrapButtonPressPatch
  {
    private static bool Prefix() => !PillarLocks.IsOnPillarsExitTile();
  }

  [HarmonyPatch(typeof(PaqueretteActionResolver), nameof(PaqueretteActionResolver.HandleCarrotButtonPress))]
  internal class HandleCarrotButtonPressPatch
  {
    private static bool Prefix() => !PillarLocks.IsOnPillarsExitTile();
  }

  [HarmonyPatch]
  internal class CanUseItemOnPillarExitPatch
  {
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
      yield return AccessTools.PropertyGetter(typeof(PaqueretteController), nameof(PaqueretteController.CanUseTrap));
      yield return AccessTools.PropertyGetter(typeof(PaqueretteController), nameof(PaqueretteController.CanUseCarrot));
      yield return AccessTools.PropertyGetter(typeof(PaqueretteController), nameof(PaqueretteController.CanUseShovel));
      yield return AccessTools.PropertyGetter(typeof(PaqueretteController), nameof(PaqueretteController.CanUseGoldenShovel));
    }

    private static void Postfix(ref bool __result)
    {
      if (__result && PillarLocks.IsOnPillarsExitTile())
        __result = false;
    }
  }

  [HarmonyPatch(typeof(PaqueretteController), nameof(PaqueretteController.CanTalk), MethodType.Getter)]
  internal class CanTalkToPillarPatch
  {
    private static void Postfix(ref bool __result)
    {
      if (!__result && PillarLocks.TryGetFacedPillar(out _, out _))
        __result = true;
    }
  }

  [HarmonyPatch(typeof(PaqueretteActionResolver), nameof(PaqueretteActionResolver.HandleTalkButtonPress))]
  internal class HandleTalkToPillarPatch
  {
    private const string DialogueName = "Bunject::PillarNeeds";

    private static bool Prefix()
    {
      if (!PillarLocks.TryGetFacedPillar(out var pillar, out var remaining))
        return true;

      DisplayDialogueLine(GetHeadshot(remaining), GetText(pillar, remaining));

      return false;
    }

    private static string GetHeadshot(int remaining)
    {
      return remaining > 1 ? HeadshotManager.PaqueretteThinking : HeadshotManager.PaqueretteHappy;
    }

    private static string GetText(EndPillar pillar, int remaining) => (pillar, remaining) switch
    {
      (_, var left) when left <= 0 => "Got enough for this one!",
      (EndPillar.Bunny, 1) => "Just one bunny left!",
      (EndPillar.Baby, 1) => "Just need one more baby!",
      (EndPillar.Home, 1) => "One more home capture to go!",
      _ => $"I need {remaining} more {PillarKindText(pillar)}!",
    };

    private static string PillarKindText(EndPillar pillar) => pillar switch
    {
      EndPillar.Bunny => "bunnies",
      EndPillar.Baby => "babies",
      EndPillar.Home => "home captures",
      _ => "of nothing?"
    };

    private static void DisplayDialogueLine(string headshot, string text)
    {
      var dialogue = ScriptableObject.CreateInstance<CustomDialogueObject>();
      dialogue.name = DialogueName;
      dialogue.DialogueLines = new List<DialogueLine>
      {
        new CustomDialogueLine { Headshot = headshot, Content = text }
      };
      GameManager.UIController.DisplayDialogue(dialogue, GameManager.CurrentLevel.BaseData.BunburrowStyle);
      GameManager.UIController.CheckItemIconsEnablingConditions();
    }
  }
}
