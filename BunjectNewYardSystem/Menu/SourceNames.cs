using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.Menu
{
  internal static class SourceNames
  {
    public static string ShortName(string path, IEnumerable<string> allPaths)
    {
      var parts = SplitPath(path);
      for (var count = 1; count < parts.Length; count++)
      {
        var tail = PathTail(parts, count);
        if (!allPaths.Any(p => p != path && string.Equals(PathTail(SplitPath(p), count), tail, StringComparison.OrdinalIgnoreCase)))
          return ".." + Path.DirectorySeparatorChar + tail;
      }
      return path;
    }

    private static string[] SplitPath(string path)
    {
      return path.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
    }

    private static string PathTail(string[] parts, int count)
    {
      return string.Join(Path.DirectorySeparatorChar.ToString(), parts.Skip(Math.Max(0, parts.Length - count)));
    }
  }
}
