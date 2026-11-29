namespace Bunject.NewYardSystem.WorldPacker
{
  public static class HelpText
  {
    public const string Text = @"NAME
    WorldPacker - package a BNYS world as a Thunderstore level pack

SYNOPSIS
    WorldPacker <WorldPath> [--version <x.y.z>] [options]
    WorldPacker --help

DESCRIPTION
    Takes a BNYS world and builds a Thunderstore package from it.  
    Players install it with a Thunderstore mod manager, and the world shows up in the BNYS menu.

    The packager checks the worlds for various problems, such as:
      Missing levels, 
      Bad burrow configurations or setups,
      Thunderstore naming conventions,
      Json schema failures,
      And other things?

    Almost everything Thunderstore needs comes from config.json:
        Name          'BNYSworld_' plus the world's Title.
                      e.g. 'BNYSworld_Pursuit_of_a_God'
                      WARNING: Changing the name after initial upload will cause problems!

        Description   The world's Description, followed by the world's author.
                      A generic description and author are used for each missing component

        README.md     README.md in the world folder.
                      If none, generated from Title, Author, Description.

        icon.png      icon.png in the world folder.
                      If none, generated placeholder using the Title.

OPTIONS
    <WorldPath>
        Path to the world's directory, where it has config.json.

    --version <x.y.z>
        Package version.  WARNING: Must be different when updating.

    --icon <file>
        256x256 PNG to use instead of icon.png / the generated one.

    --out <directory>
        Where to write the package.  Defaults to the current directory.

    --help
        Show this help.

OUTPUT
    <OutFolder>\<Name>-<Version>.zip
        The package: manifest.json, icon.png, README.md and <Name>.bnys.
        Upload it at https://thunderstore.io/package/create/ - pick your
        team, the Paquerette Down the Bunburrows community and categories
        there.  Only config.json and each depth's .json/.level go in the
        .bnys, so notes, scripts and backups in the world folder stay out.

EXAMPLES
    First time packaging a world:
        WorldPacker ""D:\Worlds\My World"" --version 1.0.0

    Release an update:
        WorldPacker ""D:\Worlds\My World"" --version 1.0.1

NOTES
    The package depends on BNYS " + Program.BnysDependency + @".
";
  }
}
