using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class StreamAttack() : PippiCard(1, CardType.Attack, CardRarity.Ancient, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("DamageBonus", 0), new DynamicVar("HitBonus", 0)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        var (damage, hits) = CombatState is null ? (0, 0) : GetStreamValues();
        description.Add("StreamDamage", damage);
        description.Add("StreamHits", hits);
    }

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var (damage, hits) = GetStreamValues();
        if (hits == 0 || CombatState is not { } combat)
            return Task.CompletedTask;

        return DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combat, allowDuplicates: true)
            .WithHitCount(hits)
            .OnlyPlayAnimOnce()
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["DamageBonus"].UpgradeValueBy(3);
        DynamicVars["HitBonus"].UpgradeValueBy(1);
    }

    private (int Damage, int Hits) GetStreamValues()
    {
        var creature = Owner.Creature;
        int bpm = creature.GetPowerAmount<BpmPower>();
        int combo = PippiFight.For(creature)?.Combo ?? 0;
        return (bpm / 30 + DynamicVars["DamageBonus"].IntValue, combo / 30 + DynamicVars["HitBonus"].IntValue);
    }
}
