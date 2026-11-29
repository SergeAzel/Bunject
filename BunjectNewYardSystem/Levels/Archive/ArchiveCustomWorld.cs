using Bunject.Levels;
using Bunject.NewYardSystem.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bunject.NewYardSystem.Levels.Archive
{
  public class ArchiveCustomWorld : CustomWorld
  {
    [JsonIgnore]
    public WorldArchive Archive { get; set; }

    // Set when the whole world sits inside one folder in the archive
    [JsonIgnore]
    public string RootFolder { get; set; } = "";

    public Stream OpenEntry(string path)
    {
      return Archive.Open(RootFolder + path);
    }

    public override BNYSModBunburrowBase GenerateBunburrow(BNYSPlugin pluginRef, string bunburrowName)
    {
      return new BNYSArchiveModBunburrow(pluginRef, this, Burrows.First(b => b.Name == bunburrowName));
    }
  }
}
