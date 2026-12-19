using System;
using System.Linq;

namespace Bunject.NewYardSystem.Model
{
  public enum BunnyGroup
  {
    Regular,
    Temple,
    Hell
  }

  public static class BunnyGroups
  {
    public static bool TryParse(string name, out BunnyGroup group)
    {
      group = BunnyGroup.Regular;
      var match = Enum.GetNames(typeof(BunnyGroup)).FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
      if (match == null)
        return false;

      group = (BunnyGroup)Enum.Parse(typeof(BunnyGroup), match);
      return true;
    }

    // The level's BunnyGroup if valid, else the game's rule: hell, then temple, else regular
    public static BunnyGroup Resolve(string name, bool isHell, bool isTemple)
    {
      if (TryParse(name, out var group))
        return group;
      if (isHell)
        return BunnyGroup.Hell;
      return isTemple ? BunnyGroup.Temple : BunnyGroup.Regular;
    }
  }
}
