using Bunject.NewYardSystem.Utility;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bunject.NewYardSystem.Model
{
  public class LevelMetadata
  {
    public string Name { get; set; }

    public bool LiveReloading { get; set; } = false;
    public LevelTools Tools { get; set; } = new LevelTools();

    public string Style { get; set; }
    public bool IsTemple { get; set; }
    public bool IsHell { get; set; }

    public int? Difficulty { get; set; }

    public string BunnyGroup { get; set; }

    public PillarLimits Pillars { get; set; }

    public string Content { get; set; }

    public bool IsWebLevel { get; set; }

    public List<LevelHint> Hints { get; set; }

    public int[] Teleport
    {
      get
      {
        if (TeleportX.HasValue && TeleportY.HasValue)
          return new int[] { TeleportX.Value, TeleportY.Value };
        return null; 
      }
      set
      {
        if (value != null && value.Length == 2)
        {
          TeleportX = value[0];
          TeleportY = value[1];
        }
        else
        {
          TeleportX = null;
          TeleportY = null;
        }
      }
    }

    public int? TeleportX { get; set; }
    public int? TeleportY { get; set; }

    public List<LevelDialogue> Dialogues { get; set; } = new List<LevelDialogue>();
    public List<LevelNPCDialogue> OphelineDialogues { get; set; } = new List<LevelNPCDialogue>();
    public List<LevelNPCDialogue> HerbeDialogues { get; set; } = new List<LevelNPCDialogue>();
  }

  public class LevelTools
  {
    public int Traps { get; set; }
    public int Pickaxes { get; set; }
    public int Carrots { get; set; }
    public int Shovels { get; set; }
  }
  
  public class LevelHint
  {
    public int[] Position
    {
      get
      {
        return new int[] { PositionX, PositionY };
      }
      set
      {
        if (value != null && value.Length == 2)
        {
          PositionX = value[0];
          PositionY = value[1];
        }
        else
        {
          PositionX = 0;
          PositionY = 0;
        }
      }
    }

    public int PositionX { get; set; }
    public int PositionY { get; set; }
    public Direction Orientation { get; set; } = Direction.Down;
  }
  
  public class LevelDialogueLine
  {
    public string Headshot { get; set; }
    public string Content { get; set; }
    public LevelTools Tools { get; set; } = new LevelTools();
  }

  public class LevelDialogue
  {
    public string Name { get; set; }
    public List<LevelDialogueLine> Lines { get; set; }

    public bool RequiresBunnyToPassBeforePlaying { get; set; }

    public bool RequiresNoBunnyCaptureThisLevel { get; set; }

    public bool RequiresSpecificEntryDirection { get; set; }
    public Direction SpecificEntryDirection { get; set; } = Direction.Down;

    public bool RequiresBunnyAtSpecificRelativePosition { get; set; }
    public List<int[]> SpecificBunnyRelativePositions { get; set; }

    public bool ShouldForceTurnPaqueretteAtStart { get; set; }
    public Direction ForceTurnPaqueretteDirection { get; set; }

    public bool ShouldOnlyPlayOnce { get; set; }
  }

  public class LevelNPCDialogue
  {
    public string Name { get; set; } = "";
    public List<LevelDialogueLine> Lines { get; set; }

    public int RequiredCaptures { get; set; } = 0;
    public int RequiredBabies { get; set; } = 0;
    public int RequiredHomeCaptures { get; set; } = 0;

    public bool ShouldOnlyPlayOnce { get; set; } = false;
  }
}
