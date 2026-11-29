using System;
using System.Text.RegularExpressions;

namespace Bunject.NewYardSystem.WorldPacker
{
  public class Options
  {
    public string WorldPath { get; set; }
    public string Version { get; set; }
    public string Icon { get; set; }
    public string OutDir { get; set; }
    public bool Help { get; set; }

    public bool WantsHelp => Help || WorldPath == null;

    public static Options Parse(string[] args)
    {
      var options = new Options();
      for (var i = 0; i < args.Length; i++)
      {
        var arg = args[i];
        if (!arg.StartsWith("-"))
        {
          if (options.WorldPath != null)
            throw new ArgumentException($"Only one world folder please, got '{options.WorldPath}' and '{arg}'.");
          options.WorldPath = arg;
          continue;
        }

        switch (arg)
        {
          case "--help":
            options.Help = true;
            break;
          case "--version":
            options.Version = Value(args, ref i);
            break;
          case "--icon":
            options.Icon = Value(args, ref i);
            break;
          case "--out":
            options.OutDir = Value(args, ref i);
            break;
          default:
            throw new ArgumentException($"Unknown option '{arg}'.  Run with --help to see what's available.");
        }
      }
      return options;
    }

    private static string Value(string[] args, ref int i)
    {
      if (i + 1 >= args.Length || args[i + 1].StartsWith("-"))
        throw new ArgumentException($"{args[i]} needs a value after it.");
      return args[++i];
    }

    private static bool IsValidVersion(string version) => version != null && Regex.IsMatch(version, @"^\d+\.\d+\.\d+$");

    public void ResolveVersion()
    {
      if (Version == null)
        PromptForVersion();
      if (!IsValidVersion(Version))
        throw new ArgumentException($"Version '{Version}' must be three numbers like 1.2.3.");
    }

    private void PromptForVersion()
    {
      if (Console.IsInputRedirected)
        throw new ArgumentException("No --version given.  Pass one, e.g. --version 1.0.0.");

      while (!IsValidVersion(Version))
      {
        Console.Write("Package version (e.g. 1.0.0, bump it for every upload): ");
        Version = Console.ReadLine()?.Trim();
        if (Version == null)
          throw new ArgumentException("No version given.");
      }
    }
  }
}
