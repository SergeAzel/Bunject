using HarmonyLib;
using Misc;

namespace Bunject.Progression
{
  public static class ProgressionExtensions
  {
    private const string HerbeUnlockedEarlyMarker = "Bunject::HerbeUnlockedEarly";

    public static void UnlockHerbeEarly(this GeneralProgression progression)
    {
      progression.HandleOneShotDialoguePlayed(HerbeUnlockedEarlyMarker);
    }

    public static bool IsHerbeUnlockedEarly(this GeneralProgression progression)
    {
      return progression != null && progression.PlayedOneShotDialogues.ContainsEquatable(HerbeUnlockedEarlyMarker);
    }

    public static void HandleBeenStuckOnALevel(this GeneralProgression progression)
    {
      Traverse.Create(progression).Property(nameof(GeneralProgression.AlreadyBeenStuckOnALevel)).SetValue(true);
    }

    public static void HandleWitnessedAReproduction(this GeneralProgression progression)
    {
      Traverse.Create(progression).Property(nameof(GeneralProgression.AlreadyWitnessedAReproduction)).SetValue(true);
    }

    public static void HandleWitnessedExistingCoupleReunion(this GeneralProgression progression)
    {
      Traverse.Create(progression).Property(nameof(GeneralProgression.AlreadyWitnessedExistingCoupleReunion)).SetValue(true);
    }

    public static void HandleWitnessedABunnyFall(this GeneralProgression progression)
    {
      Traverse.Create(progression).Property(nameof(GeneralProgression.AlreadyWitnessedABunnyFall)).SetValue(true);
    }

    public static void HandleWitnessedABunnyGoingBackUp(this GeneralProgression progression)
    {
      Traverse.Create(progression).Property(nameof(GeneralProgression.AlreadyWitnessedABunnyGoingBackUp)).SetValue(true);
    }
  }
}
