using Bunject.NewYardSystem.Levels;
using System.Collections.Generic;

namespace Bunject.NewYardSystem.Sources
{
  internal class WorldSource
  {
    public string Path { get; }
    public string Problem { get; set; }
    public List<BNYSWorld> Worlds { get; } = new List<BNYSWorld>();

    public bool IsInstalled => Path == null;

    public WorldSource(string path)
    {
      Path = path;
    }
  }
}
