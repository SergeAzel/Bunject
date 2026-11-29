using Bunject.Utility;
using State;

namespace Bunject.Rules
{
  internal class LegacyCarrotData
  {
    public bool OutsiderCarrotEaten;
  }

  internal static class LegacyCarrot
  {
    public static bool IsOutsiderCarrotEaten(this LevelState state)
    {
      return state.TryGetAttached<LegacyCarrotData>(out var data) && data.OutsiderCarrotEaten;
    }

    public static void SetOutsiderCarrotEaten(this LevelState state, bool eaten)
    {
      state.GetAttached<LegacyCarrotData>().OutsiderCarrotEaten = eaten;
    }

    public static void SnapshotOutsiderCarrotEaten(this PlayerAction action, LevelState state)
    {
      action.GetAttached<LegacyCarrotData>().OutsiderCarrotEaten = state.IsOutsiderCarrotEaten();
    }

    public static bool TryGetOutsiderCarrotEaten(this PlayerAction action, out bool eaten)
    {
      var found = action.TryGetAttached<LegacyCarrotData>(out var data);
      eaten = found && data.OutsiderCarrotEaten;
      return found;
    }
  }
}
