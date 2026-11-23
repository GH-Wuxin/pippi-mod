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
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PeakDamageVar(80, 20), new PowerVar<VulnerablePower>("Vulnerable", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        if (cardPlay.Target.IsAlive)
            await PowerCmd.Apply<VulnerablePower>(choiceContext, cardPlay.Target, DynamicVars["Vulnerable"].IntValue, Owner.Creature, this);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + (IsUpgraded ? 25 : 20) * PippiBalance.PeakTier(Owner))
            .FromCard(this, cardPlay).Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        if (!PippiBalance.FirstResolution(cardPlay))
            return;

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
            // Automatic cards can draw their written payload, but may not start another play queue.
            if (!PippiBalance.IsManual(cardPlay))
                break;
            using var queue = RareAutoQueue.Start(cardPlay, [attack], 1);
            if (queue is null)
                break;

            if (IsUpgraded)
                attack.BaseReplayCount++;
            try
            {
                var target = attack.TargetType == TargetType.AnyEnemy && cardPlay.Target.IsHittable ? cardPlay.Target : null;
                await queue.Play(attack, () => CardCmd.AutoPlay(choiceContext, attack, target));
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
        DynamicVars.Damage.UpgradeValueBy(40);
        ((PeakDamageVar)DynamicVars.Damage).UpgradeCoefficientBy(5);
        DynamicVars["Vulnerable"].UpgradeValueBy(4);
    }
}
