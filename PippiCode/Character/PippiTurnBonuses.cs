using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;

namespace Pippi.PippiCode.Character;

internal sealed class PippiTurnBonuses(int turnNumber)
{
    private static readonly SpireField<PlayerCombatState, PippiTurnBonuses> ByPlayer =
        new(state => new PippiTurnBonuses(state.TurnNumber));

    private readonly int _turnNumber = turnNumber;
    internal int ComboBlocksRemaining { get; set; } = 5;
    internal bool LightBpmTriggered { get; set; }
    internal bool ComboEnergyUsed { get; set; }
    internal bool ComboDrawUsed { get; set; }
    internal bool InjuryComboPenaltyUsed { get; set; }

    internal static PippiTurnBonuses For(PlayerCombatState state)
    {
        var bonuses = ByPlayer[state]!;
        if (bonuses._turnNumber != state.TurnNumber)
            ByPlayer[state] = bonuses = new PippiTurnBonuses(state.TurnNumber);
        return bonuses;
    }
}
