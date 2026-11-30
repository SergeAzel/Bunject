using BepInEx;
using Bunject;
using Bunject.Internal;
using Bunject.Monitoring;
using Characters.Bunny.Data;
using Levels;
using System;
using Tiling.Behaviour;
using UnityEngine.Tilemaps;

namespace Bunject.Difficulty
{
  [BepInPlugin(pluginGuid, pluginName, pluginVersion)]
  public class DifficultyPlugin : BaseUnityPlugin, IMonitor
  {
    public const string pluginGuid = "sergedev.bunject.difficulty";
    public const string pluginName = "Bunject Difficulty";
    public const string pluginVersion = "1.3.2";

    private CoreDifficultyTable coreTable;

    public void Awake()
    {
      Logger.LogInfo($"Bunject Difficulty Plugin Awakened. v{pluginVersion}");

      coreTable = CoreDifficultyTable.Load(Logger);
      BunjectAPI.RegisterPlugin(this);
    }

    public void OnAssetsLoaded() { }

    public void OnProgressionLoaded(GeneralProgression progression) { }

    public LevelObject OnLevelLoad(LevelObject level, LevelIdentity identity)
    {
      if (level != null && identity.Bunburrow.IsCoreBunburrow() && level.GetDifficulty() == 0)
        level.SetDifficulty(coreTable.Get(identity));
      return level;
    }

    public string OnLevelTitle(string title, LevelIdentity identity, bool useWhite)
    {
      if (identity.Depth <= 0)
        return title;
      if (GameManager.ElevatorController != null && GameManager.ElevatorController.IsElevating)
        return title;

      var difficulty = GameManager.CurrentLevel?.BaseData?.GetDifficulty() ?? 0;
      if (difficulty <= 0)
        return title;

      return title + "\n" + DifficultyStars.Render(difficulty);
    }

    public LevelsList LoadEmergencyLevelsList(LevelsList original) => original;

    public void OnBunnyCapture(BunnyIdentity bunnyIdentity, bool wasHomeCapture) { }

    public void OnMainMenu() { }

    public void OnShowCredits() { }

    public void OnPowerTile(PowerUnlockTile tile, LevelIdentity identity, Action dismiss) { }

    public bool TryResolvePowerTileSprite(PowerUnlockTile tile, LevelIdentity identity, out TileBase sprite)
    {
      sprite = null;
      return false;
    }
  }
}
