using Levels;

namespace Bunject.Levels
{
  public enum BunnyGroup
  {
    Regular,
    Temple,
    Hell
  }

  public static class BunnyGroupExtensions
  {
    private const string PropertyKey = "sergedev.bunject.bunnygroup";

    public static void SetBunnyGroup(this LevelObject level, BunnyGroup? group)
    {
      level.SetProperty(PropertyKey, group);
    }

    public static bool TryGetBunnyGroup(this LevelObject level, out BunnyGroup group)
    {
      return level.TryGetProperty(PropertyKey, out group);
    }

    // The game's own rule unless the level overrides it
    public static BunnyGroup GetBunnyGroup(this LevelObject level)
    {
      if (level.TryGetBunnyGroup(out var group))
        return group;
      if (level.IsHell)
        return BunnyGroup.Hell;
      return level.IsTemple ? BunnyGroup.Temple : BunnyGroup.Regular;
    }
  }
}
