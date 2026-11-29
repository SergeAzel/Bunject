using Bunject.Levels;
using HarmonyLib;
using Levels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Bunject.Archipelago
{
  public static class LevelLocker
  {
    public static LevelObject Lock(LevelObject source)
    {
      var result = UnityEngine.Object.Instantiate(source);
      source.CopyPropertiesTo(result);

      var traverse = Traverse.Create(result);

      traverse.Field<int>("numberOfTraps").Value = 0;
      traverse.Field<int>("numberOfPickaxes").Value = 0;
      traverse.Field<int>("numberOfShovels").Value = 0;
      traverse.Field<int>("numberOfCarrots").Value = 0;

      return result;
    }

    public static string AppendLock(string levelTitle, LevelIdentity identity, bool useWhite)
    {
      var lineBreak = levelTitle.IndexOf('\n');
      var extraLines = lineBreak >= 0 ? levelTitle.Substring(lineBreak) : "";
      var firstLine = lineBreak >= 0 ? levelTitle.Substring(0, lineBreak) : levelTitle;

      if (identity.Depth <= 0 || GameManager.ElevatorController.IsElevating)
        return firstLine.Split(' ')[0] + " [LOCKED]" + extraLines;

      // Built from scratch, since level names can contain '>' and break any attempt to cut the name off the title
      var bunnies = Traverse.Create(typeof(LevelIndicatorGenerator)).Method("GenerateBunniesStringForLevelIndicator", useWhite).GetValue<string>();
      return LevelIndicatorGenerator.GetShortLevelIndicator() + bunnies + " [LOCKED]" + extraLines;
    }
  }
}
