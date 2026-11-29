using Bunject.Utility;
using Levels;
using System.Collections.Generic;

namespace Bunject.Levels
{
  internal class LevelPropertyBag : Dictionary<string, object> { }

  public static class LevelProperties
  {
    public static void SetProperty(this LevelObject level, string key, object value)
    {
      level.GetAttached<LevelPropertyBag>()[key] = value;
    }

    public static bool TryGetProperty<T>(this LevelObject level, string key, out T value)
    {
      if (level != null && level.TryGetAttached<LevelPropertyBag>(out var values) && values.TryGetValue(key, out var stored) && stored is T typed)
      {
        value = typed;
        return true;
      }

      value = default;
      return false;
    }

    // Object.Instantiate copies don't carry properties over; call this on the clone's source
    public static void CopyPropertiesTo(this LevelObject source, LevelObject target)
    {
      if (source == null || target == null || !source.TryGetAttached<LevelPropertyBag>(out var values))
        return;

      var targetValues = target.GetAttached<LevelPropertyBag>();
      foreach (var pair in values)
        targetValues[pair.Key] = pair.Value;
    }
  }
}
