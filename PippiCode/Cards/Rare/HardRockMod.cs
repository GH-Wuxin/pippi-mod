using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class HardRockMod() : PippiModCard(2, CardType.Attack, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DamageVar(80, ValueProp.Move), new PowerVar<VulnerablePower>("Vulnerable", 3)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        if (play.Target.IsHittable)
            await PippiAttackAccents.ApplyVulnerable(context, play.Target, DynamicVars["Vulnerable"].BaseValue, Owner.Creature, this);
        await AttackTarget(context, play);

        if (Light)
        {
            var next = PileType.Draw.GetPile(Owner).Cards.FirstOrDefault(c => c.Type == CardType.Attack);
            if (next is null || CombatManager.Instance.IsOverOrEnding) return;
            using var single = RareAutoQueue.Start(play, [next], 1);
            if (single is not null)
                await single.Play(next, () => CardCmd.AutoPlay(context, next,
                    next.TargetType == TargetType.AnyEnemy && play.Target.IsHittable ? play.Target : null));
            return;
        }
        var history = CombatManager.Instance.History;
        while (!CombatManager.Instance.IsOverOrEnding && Owner.Creature.IsAlive)
        {
            int start = history.Entries.Count();
            var drawn = await CardPileCmd.Draw(context, 1m, Owner);
            // BPM and curse replacement can draw more cards during the same action.
            var attack = history.Entries.Skip(start).OfType<CardDrawnEntry>().Select(entry => entry.Card)
                .FirstOrDefault(card => card.Owner == Owner && card.Type == CardType.Attack && card.Pile?.Type == PileType.Hand);
            if (attack is not null)
            {
                using var queue = RareAutoQueue.Start(play, [attack], 1);
                if (queue is not null)
                {
                    int extra = IsUpgraded ? 1 : 0;
                    attack.BaseReplayCount += extra;
                    try
                    {
                        var target = attack.TargetType == TargetType.AnyEnemy && play.Target.IsHittable ? play.Target : null;
                        await queue.Play(attack, () => CardCmd.AutoPlay(context, attack, target));
                    }
                    finally
                    {
                        attack.BaseReplayCount -= extra;
                    }
                }
                break;
            }
            if (!drawn.Any())
                break;
        }
    }

    protected override void UpgradeStandard()
    {
        DynamicVars.Damage.UpgradeValueBy(40);
        DynamicVars["Vulnerable"].UpgradeValueBy(4);
    }
}
