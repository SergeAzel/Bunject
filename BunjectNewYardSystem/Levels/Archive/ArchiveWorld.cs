using Bunject.Levels;
using Bunject.NewYardSystem.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bunject.NewYardSystem.Levels.Archive
{
  public class ArchiveWorld : BNYSWorld
  {
    public ArchiveWorld(CustomWorld config, WorldArchive archive, string rootFolder) : base(config)
    {
      Archive = archive;
      RootFolder = rootFolder;
    }

    public WorldArchive Archive { get; private set; }

    // Set when the whole world sits inside one folder in the archive
    public string RootFolder { get; private set; }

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
