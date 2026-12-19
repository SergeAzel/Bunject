using Bunject.NewYardSystem.Model;
using Bunject.Rules;
using Levels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Bunject.NewYardSystem.Levels
{
  public abstract class BNYSWorld
  {
    public BNYSWorld(CustomWorld config)
    {
      Config = config;
    }

    public CustomWorld Config { get; private set; }

    public string Title => Config.Title;
    public string SaveKey => Config.SaveVersion <= 1 ? Title : $"{Title} v{Config.SaveVersion}";
    public string Prefix => Config.Prefix;
    public List<Burrow> Burrows => Config.Burrows;
    public List<SurfaceEntry> SurfaceEntries => Config.SurfaceEntries;

    public List<BNYSModBunburrowBase> ModBurrows { get; set; }

    public List<LevelObject> GeneratedSurfaceLevels { get; set; }

    private GameCompatibility? compatibility;
    public GameCompatibility Compatibility
    {
      get
      {
        if (!compatibility.HasValue)
          compatibility = ResolveCompatibility();
        return compatibility.Value;
      }
    }

    private GameCompatibility ResolveCompatibility()
    {
      try
      {
        var result = GameRules.ForVersion(Config.CompatibleVersion);
        if (result != GameCompatibility.Current)
          Debug.Log($"[BNYS] World '{Title}' is compatible with game {Config.CompatibleVersion}: using v{result.ToVersionString()} rules.");
        return result;
      }
      catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException)
      {
        Debug.LogError($"[BNYS] World '{Title}' has an invalid CompatibleVersion '{Config.CompatibleVersion}'; using current game rules.");
        return GameCompatibility.Current;
      }
    }

    public abstract BNYSModBunburrowBase GenerateBunburrow(BNYSPlugin pluginRef, string bunburrowName);
  }
}
