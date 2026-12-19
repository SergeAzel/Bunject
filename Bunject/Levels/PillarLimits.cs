using Levels;
using Misc.EndPillars;

namespace Bunject.Levels
{
  public class PillarLimits
  {
    public int Bunnies { get; set; }
    public int Babies { get; set; }
    public int HomeCaptures { get; set; }

    public int GetLimit(EndPillar pillar)
    {
      switch (pillar)
      {
        case EndPillar.Baby: return Babies;
        case EndPillar.Home: return HomeCaptures;
        default: return Bunnies;
      }
    }
  }

  public static class PillarLimitsExtensions
  {
    private const string PropertyKey = "sergedev.bunject.pillars";

    public static void SetPillarLimits(this LevelObject level, PillarLimits limits)
    {
      level.SetProperty(PropertyKey, limits);
    }

    public static bool TryGetPillarLimits(this LevelObject level, out PillarLimits limits)
    {
      return level.TryGetProperty(PropertyKey, out limits) && limits != null;
    }
  }
}
