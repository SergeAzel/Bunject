using System;
using System.Collections.Generic;

namespace Bunject.NewYardSystem.WorldPacker
{
  public static class Program
  {
    // Bump with the rest of the repo's versions
    public const string BnysDependency = "BNYSmod-BNYS_mod-1.3.2";

    public static int Main(string[] args)
    {
      try
      {
        var options = Options.Parse(args);
        if (options.WantsHelp)
          return ShowHelp(options.Help);

        var check = WorldCheck.Run(options.WorldPath);
        if (!Report(check.Warnings, check.Problems))
          return Fail($"{check.Problems.Count} problem(s) found, no package written.  Run with --help for what's checked.");

        options.ResolveVersion();
        var package = new Package(check, options);
        var zipPath = package.Write();
        if (!Report(package.Warnings, package.Problems))
          return 1;

        ReportPacked(check, zipPath);
        return 0;
      }
      catch (ArgumentException e)
      {
        return Fail(e.Message);
      }
    }

    private static int ShowHelp(bool requested)
    {
      Console.WriteLine(HelpText.Text);
      return requested ? 0 : 1;
    }

    private static bool Report(List<string> warnings, List<string> problems)
    {
      foreach (var warning in warnings)
        WriteWarning(warning);
      foreach (var problem in problems)
        WriteError(problem);
      return problems.Count == 0;
    }

    private static void ReportPacked(WorldCheck check, string zipPath)
    {
      Console.WriteLine($"Packed '{check.World.Title}' ({check.World.Burrows.Count} burrows, {check.Entries.Count} level files) -> {zipPath}");
      Console.WriteLine("Upload it at https://thunderstore.io/package/create/");
    }

    private static int Fail(string message)
    {
      WriteError(message);
      return 1;
    }

    public static void WriteError(string message) => Write("ERROR: " + message, ConsoleColor.Red);

    public static void WriteWarning(string message) => Write("WARNING: " + message, ConsoleColor.Yellow);

    private static void Write(string message, ConsoleColor color)
    {
      var previous = Console.ForegroundColor;
      Console.ForegroundColor = color;
      Console.Error.WriteLine(message);
      Console.ForegroundColor = previous;
    }
  }
}
