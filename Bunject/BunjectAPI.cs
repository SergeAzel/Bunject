using BepInEx;
using Bunject.Computer;
using Bunject.Internal;
using Bunject.Levels;
using Bunject.Menu;
using Bunject.Monitoring;
using Bunject.Patches.SaveFileManipulationUtilityPatches;
using Bunject.Tiling;
using HarmonyLib;
using Menu;
using Saving;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bunject
{
  public class BunjectAPI
  {
    static BunjectAPI()
    {
      Instance = new BunjectAPI();

      var harmony = new Harmony("bunject.API");
      harmony.PatchAll(System.Reflection.Assembly.GetAssembly(typeof(BunjectAPI)));
    }

    internal static BunjectAPI Instance { get; private set; }

    internal static ForwardingBunjector Forward { get; private set; } = new ForwardingBunjector();

    internal static IReadOnlyList<IBunjectorPlugin> Bunjectors { get => Instance.bunjectors; }

    internal static IEnumerable<ITileSource> TileSources { get => Instance.bunjectors.OfType<ITileSource>(); }

    internal static IEnumerable<IMonitor> Monitors { get => Instance.bunjectors.OfType<IMonitor>(); }

    internal static IEnumerable<IMenuSource> MenuOptions { get => Instance.bunjectors.OfType<IMenuSource>(); }

    internal static IEnumerable<IComputerPageSource> ComputerPageSources { get => Instance.bunjectors.OfType<IComputerPageSource>(); }

    public static void RegisterPlugin(IBunjectorPlugin bunjector)
    {
      Instance.bunjectors.Add(bunjector);
    }

    public static void RegisterBunburrow(IModBunburrow modBunburrow)
    {
      BunburrowManager.RegisterBurrow(modBunburrow);
    }

    public static void RegisterElevator(int bunburrowID, int depth)
    {
      BunburrowManager.RegisterElevator(bunburrowID, depth);
    }

    public static void SetBunburrowOrder(IEnumerable<IModBunburrow> modBunburrows)
    {
      BunburrowManager.SetBurrowOrder(modBunburrows);
    }

    public static void ClearRegisters()
    {
      BunburrowManager.ClearRegisters();
    }


    public static void BeginLoadingScreen()
    {
      var menu = GameObject.FindFirstObjectByType<MenuController>();
      if (menu == null)
        return;


      var camera = new Traverse(menu).Field<Camera>("mainCamera").Value;
      camera.backgroundColor = new Color(0.97f, 0.94f, 0.94f);
      menu.ShowLoadingScreen();
    }

    public static void CancelLoadingScreen()
    {
      var menu = GameObject.FindFirstObjectByType<MenuController>();
      if (menu == null)
        return;

      var camera = new Traverse(menu).Field<Camera>("mainCamera").Value;
      camera.backgroundColor = new Color(64.0f / 255.0f, 16.0f / 255.0f, 40.0f / 256.0f);
      new Traverse(menu).Field<GameObject>("loadingScreen").Value.SetActive(false);
    }

    public static bool LoadSave(string pluginName, string saveName)
    {
      SaveFileCustomData.CustomSavePath = SaveFileModUtility.GetPluginSaveFilePath(pluginName, saveName);
      SaveFileCustomData.CustomSaveBackupPath = SaveFileModUtility.GetPluginSaveBackupFilePath(pluginName, saveName);
      SaveFileCustomData.CustomDeletedSavePath = SaveFileModUtility.GetPluginSaveDeletedFilePath(pluginName, saveName);
      SaveFileCustomData.CustomOldSaveDataPath = SaveFileCustomData.CustomSavePath + ".old";

      EnsureFileExists(SaveFileCustomData.CustomSavePath);
      EnsureFileExists(SaveFileCustomData.CustomSaveBackupPath);
      EnsureFileExists(SaveFileCustomData.CustomDeletedSavePath);
      EnsureFileExists(SaveFileCustomData.CustomOldSaveDataPath);
    
      SaveFileManipulationUtility.TryLoadSave(SaveFileCustomData.CustomSaveFileIndex);

      SceneManager.LoadSceneAsync("Game");
      return true;
    }

    private static void EnsureFileExists(string path)
    {
      if (!File.Exists(path))
      {
        new FileInfo(path).Directory.Create();
        File.WriteAllBytes(path, new byte[0]);
      }
    }


    private List<IBunjectorPlugin> bunjectors;

    private BunjectAPI()
    {
      bunjectors = new List<IBunjectorPlugin>();
    }
  }
}
