using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class HardRockMod() : PippiModCard(2, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(30, ValueProp.Move), new PowerVar<VulnerablePower>("Vulnerable", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await AttackTarget(choiceContext, cardPlay);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target, DynamicVars["Vulnerable"].IntValue, Owner.Creature, this);

        var history = CombatManager.Instance.History;
        while (!CombatManager.Instance.IsOverOrEnding && Owner.Creature.IsAlive)
        {
            int start = history.Entries.Count();
            var drawn = await CardPileCmd.Draw(choiceContext, 1m, Owner);
            if (!drawn.Any())
                break;
            // Curse replacement and BPM can draw additional cards in this same action.
            var attack = history.Entries.Skip(start).OfType<CardDrawnEntry>().Select(entry => entry.Card)
                .FirstOrDefault(card => card.Owner == Owner && card.Type == CardType.Attack && card.Pile?.Type == PileType.Hand);
            if (attack is null)
                continue;

            if (IsUpgraded)
                attack.BaseReplayCount++;
            try
            {
                var target = attack.TargetType == TargetType.AnyEnemy && cardPlay.Target.IsHittable ? cardPlay.Target : null;
                await CardCmd.AutoPlay(choiceContext, attack, target);
            }
            finally
            {
                if (IsUpgraded)
                    attack.BaseReplayCount--;
            }
            break;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(15);
        DynamicVars["Vulnerable"].UpgradeValueBy(4);
    }
}
