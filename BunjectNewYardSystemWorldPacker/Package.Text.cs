using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class Package
  {
    private const int MaxDescription = 250;

    public string Name => "BNYSworld_" + Regex.Replace(WithoutAccents(Title), "[^A-Za-z0-9]+", "_").Trim('_');

    public string FileName => $"{Name}-{options.Version}.zip";

    private string Title => PlainText(check.World.Title);
    private string Author => PlainText(check.Author);
    private string WorldDescription => PlainText(check.World.Description);

    // there's a chance the text we're replacing could have some unity formatting command strings in it
    private static string PlainText(string text) =>
      text == null ? null : Regex.Replace(text, @"</?(color|b|i|u|s|size|sprite|material|mark|sup|sub|font|align|noparse)(=[^>]*)?>", "", RegexOptions.IgnoreCase).Trim();

    private static string WithoutAccents(string text)
    {
      var plain = new StringBuilder();
      foreach (var c in (text ?? "").Normalize(NormalizationForm.FormD))
      {
        if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
          plain.Append(c);
      }
      return plain.ToString();
    }

    private string Description()
    {
      var authored = "Authored by: " + Author;

      var text = string.IsNullOrWhiteSpace(WorldDescription)
        ? $"{Title}, a level pack for BNYS."
        : Regex.Replace(WorldDescription, @"\s+", " ").Trim();

      if (!".!?".Contains(text[text.Length - 1]))
      {
        text += ".";
      }

      var room = MaxDescription - authored.Length - 1;
      if (text.Length > room)
      {
        text = text.Substring(0, room - 3).TrimEnd() + "...";
        Warnings.Add($"World Description was cut to fit Thunderstore's {MaxDescription} characters.");
      }
      return text + " " + authored;
    }

    private string Manifest(string description)
    {
      var manifest = new JObject
      {
        ["name"] = Name,
        ["version_number"] = options.Version,
        ["website_url"] = string.Empty,
        ["description"] = description,
        ["dependencies"] = new JArray(Program.BnysDependency),
      };
      return manifest.ToString(Formatting.Indented);
    }

    private byte[] ReadmeBytes()
    {
      var path = Path.Combine(check.WorldPath, "README.md");

      if (File.Exists(path))
        return File.ReadAllBytes(path);

      var text = new StringBuilder();
      text.Append($"# {Title}\n\nBy {Author}\n\n");

      if (!string.IsNullOrWhiteSpace(WorldDescription))
        text.Append(WorldDescription + "\n\n");

      text.Append($"A level pack for BNYS.  Once installed, open the BNYS section of the Bunject menu in game and load **{Title}**.\n");

      return utf8.GetBytes(text.ToString());
    }
  }
}
