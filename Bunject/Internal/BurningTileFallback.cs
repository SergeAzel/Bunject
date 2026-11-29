using Bunburrows;
using HarmonyLib;
using Tiling.Visuals;

namespace Bunject.Internal
{
  // Adapted from StartUp and MythINKelp's work on making the burning tile show by default
  internal static class BurningTileFallback
  {
    public static void FillMissingFlames()
    {
      var styles = AssetsManager.BunburrowsListOfStyles;
      if (styles == null)
        return;

      Fill(styles[Bunburrow.Pink], styles.PinkHell, styles);
      Fill(styles[Bunburrow.Aquatic], styles.AquaticHell, styles);
      Fill(styles[Bunburrow.Hay], styles.HayHell, styles);
      Fill(styles[Bunburrow.Ghostly], styles.GhostlyHell, styles);
      Fill(styles[Bunburrow.Purple], styles.PurpleHell, styles);
      Fill(styles.Temple, styles.HellTemple, styles);
    }

    private static void Fill(BunburrowStyle style, BunburrowStyle matchingHell, BunburrowsListOfStyles styles)
    {
      if (style == null || style.TileSets == null || HasFlame(style))
        return;

      foreach (var donor in new[] { matchingHell, styles.Hell, styles.HellTemple, styles.PinkHell })
      {
        if (HasFlame(donor))
        {
          Traverse.Create(style.TileSets).Field("burningTile").SetValue(donor.TileSets.BurningTile);
          return;
        }
      }
    }

    private static bool HasFlame(BunburrowStyle style)
    {
      var tileSets = style != null ? style.TileSets : null;
      return tileSets != null && tileSets.BurningTile != null && tileSets.BurningTile.sprite != null;
    }
  }
}
