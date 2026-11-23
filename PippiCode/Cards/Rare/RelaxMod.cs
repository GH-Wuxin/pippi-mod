using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Hooks;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Cards;

public sealed class RelaxMod() : PippiModCard(2, CardType.Skill, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Attacks", 3)];
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        card != this || autoPlayType == AutoPlayType.None;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        var snapshot = hand.Cards.ToArray();
        using var queue = RareAutoQueue.Start(cardPlay, snapshot, DynamicVars["Attacks"].IntValue);
        if (queue is null)
            return;
        int remaining = DynamicVars["Attacks"].IntValue;
        foreach (var attack in snapshot)
        {
            if (remaining == 0 || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
                break;
            if (attack.Pile != hand || !AutopilotModPower.IsAimedAttack(attack) ||
                attack.Keywords.Contains(CardKeyword.Unplayable) || !Hook.ShouldPlay(CombatState!, attack, out _, AutoPlayType.Default))
                continue;
            var target = AutopilotModPower.Leftmost(CombatState!);
            if (target is null)
                break;
            if (await queue.Play(attack, () => AutopilotModPower.PlayDirected(choiceContext, attack, target, continueFromLeft: true)))
                remaining--;
        }
    }

    protected override void OnUpgrade() => DynamicVars["Attacks"].UpgradeValueBy(2);
}
