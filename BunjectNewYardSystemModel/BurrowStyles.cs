using System;
using System.Linq;

namespace Bunject.NewYardSystem.Model
{
  public enum BurrowStyle
  {
    Pink, Aquatic, Sunken, Hay, Forgotten, Purple, Spooky, Ghostly, Void, Temple, Hell,
    PinkHell, AquaticHell, SunkenHell, HayHell, ForgottenHell, PurpleHell, SpookyHell, GhostlyHell, HellTemple
  }

  public static class BurrowStyles
  {
    public static bool TryParse(string name, out BurrowStyle style)
    {
      style = BurrowStyle.Pink;
      var match = Enum.GetNames(typeof(BurrowStyle)).FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
      if (match == null)
        return false;

      style = (BurrowStyle)Enum.Parse(typeof(BurrowStyle), match);
      return true;
    }
  }
}
