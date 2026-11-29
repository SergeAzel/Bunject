using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class Package
  {
    private static readonly UTF8Encoding utf8 = new UTF8Encoding(false);

    private readonly WorldCheck check;
    private readonly Options options;

    public List<string> Problems { get; } = new List<string>();
    public List<string> Warnings { get; } = new List<string>();

    public Package(WorldCheck check, Options options)
    {
      this.check = check;
      this.options = options;
    }

    public string Write()
    {
      CheckName();
      var icon = FindIcon();
      var readme = ReadmeBytes();
      if (Problems.Count > 0)
        return null;

      var manifest = Manifest(Description());
      return WriteZip(manifest, icon, readme);
    }

    private void CheckName()
    {
      if (!Regex.IsMatch(Name, "^[A-Za-z0-9_]{1,128}$") || Name == "BNYSworld_")
        Problems.Add($"Package name '{Name}' isn't usable on Thunderstore. The world Title needs some letters or digits.");
    }

    private byte[] FindIcon()
    {
      var path = options.Icon != null ? Path.GetFullPath(options.Icon) : Path.Combine(check.WorldPath, "icon.png");
      if (File.Exists(path))
        return ReadIcon(path);

      if (options.Icon != null)
      {
        Problems.Add($"Icon file not found: {path}");
        return null;
      }
      return GenerateIcon();
    }

    private byte[] ReadIcon(string path)
    {
      var bytes = File.ReadAllBytes(path);

      if (!Png.TryReadSize(bytes, out var width, out var height))
      {
        Problems.Add($"Icon must be a PNG file: {path}");
      }
      else if (width != 256 || height != 256)
      {
        Problems.Add($"Icon must be 256x256 pixels, {path} is {width}x{height}.");
      }

      return bytes;
    }

    private byte[] GenerateIcon()
    {
      Warnings.Add("No icon.png in the world folder and no --icon given. Using a generated one with the world Title.");
      var generated = TitleIcon.Draw(Title, out var fits);
      if (!fits)
        Warnings.Add("World Title is too long to fit the generated icon, it gets cut off. Add your own 256x256 icon.png.");
      return generated;
    }

    private string WriteZip(string manifest, byte[] icon, byte[] readme)
    {
      var outDir = Path.GetFullPath(options.OutDir ?? Directory.GetCurrentDirectory());
      Directory.CreateDirectory(outDir);
      var zipPath = Path.Combine(outDir, FileName);
      if (File.Exists(zipPath))
        File.Delete(zipPath);

      using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
      {
        Add(zip, "manifest.json", utf8.GetBytes(manifest));
        Add(zip, "icon.png", icon);
        Add(zip, "README.md", readme);
        Add(zip, Name + ".bnys", WorldArchive());
      }
      return zipPath;
    }

    private byte[] WorldArchive()
    {
      using (var stream = new MemoryStream())
      {
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
          Add(zip, "config.json", File.ReadAllBytes(check.ConfigPath));
          foreach (var entry in check.Entries)
            Add(zip, entry.Name, File.ReadAllBytes(entry.Path));
        }
        return stream.ToArray();
      }
    }

    private static void Add(ZipArchive zip, string name, byte[] bytes)
    {
      using (var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open())
        stream.Write(bytes, 0, bytes.Length);
    }
  }
}
