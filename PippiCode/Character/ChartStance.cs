using MegaCrit.Sts2.Core.Entities.Creatures;

namespace Pippi.PippiCode.Character;

internal enum PippiStance { Neutral, Wrath }

// ChartRules belongs to one PlayerCombatState. Changing songs, dispelling powers
// or rewinding a Power card must not change the player's stance.
internal sealed partial class ChartRules
{
    internal PippiStance Stance { get; private set; }

    private static ChartRules? Existing(Creature? actor) =>
        actor?.Player?.PlayerCombatState is { } combat && Scores.TryGetValue(combat, out var rules)
            ? rules : null;

    internal static bool DoublesAttacks(Creature? actor) =>
        Existing(actor)?.Stance == PippiStance.Wrath &&
        // A card from another character can put the same player in Watcher's own Wrath.
        !actor!.Powers.Any(power => power.GetType().FullName == "WatcherMod.Wrath");

    internal static void LeaveStance(Creature actor) =>
        Existing(actor)?.ChangeStance(PippiStance.Neutral);

    private void ChangeStance(PippiStance next)
    {
        if (Stance == next) return;
        Stance = next;
        PippiSkillDisplay.SetWrath(Self, next == PippiStance.Wrath);
        RefreshLightPreviews(refreshAttackBonus: true);
    }
}
