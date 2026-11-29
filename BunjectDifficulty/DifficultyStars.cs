using System.Text;

namespace Bunject.Difficulty
{
  public static class DifficultyStars
  {
    // The game's pixel font has no U+2605 (it renders as a box); '*' is in the font (void level names use it)
    private const char Star = '*';
    private const string FilledAlpha = "<alpha=#FF>";
    private const string EmptyAlpha = "<alpha=#40>";

    public static string Render(int difficulty)
    {
      var max = LevelDifficultyExtensions.MaxDifficulty;
      var sb = new StringBuilder();
      sb.Append(FilledAlpha).Append(Star, difficulty);
      if (difficulty < max)
        sb.Append(EmptyAlpha).Append(Star, max - difficulty);
      sb.Append(FilledAlpha);
      return sb.ToString();
    }
  }
}
