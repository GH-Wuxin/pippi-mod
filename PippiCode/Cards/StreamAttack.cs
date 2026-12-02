using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Creatures;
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
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Divisor", 15)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        bool inCombat = CombatState is not null && CombatManager.Instance.IsInProgress;
        description.Add("StreamInCombat", inCombat);
        int damage = 0;
        int hits = 0;
        if (inCombat)
        {
            (damage, hits) = GetStreamValues();
            var preview = new DamageVar(damage, ValueProp.Move);
            var mode = UpgradePreviewType == CardUpgradePreviewType.Combat ? CardPreviewMode.Upgrade : CardPreviewMode.Normal;
            preview.UpdateCardPreview(this, mode, null, runGlobalHooks: true);
            damage = (int)preview.PreviewValue;
        }
        description.Add("StreamDamage", damage);
        description.Add("StreamHits", hits);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var (damage, hits) = GetStreamValues();
        if (hits == 0 || CombatState is not { } combat)
            return;

        const string hit = "vfx/pippi_stream_hit";
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Stream, hit, combat.HittableEnemies, source: this);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combat, allowDuplicates: true)
            .WithHitCount(hits)
            .OnlyPlayAnimOnce()
            .WithPippiHitEffect(hit)
            .Execute(choiceContext);
    }

    public override Task AfterDamageGiven(PlayerChoiceContext context, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? source) =>
        !Light && source == this && dealer == Owner.Creature && target.Side != dealer.Side && props.IsPoweredAttack() &&
        dealer.GetPower<ComboPower>() is { } combo
            ? combo.GainCombo(context, 10, this) : Task.CompletedTask;

    protected override void UpgradeStandard() => DynamicVars["Divisor"].UpgradeValueBy(-5);

    private (int Damage, int Hits) GetStreamValues()
    {
        var creature = Owner.Creature;
        int bpm = creature.GetPowerAmount<BpmPower>();
        int combo = PippiFight.For(creature)?.Combo ?? 0;
        int divisor = DynamicVars["Divisor"].IntValue;
        return (Light ? DynamicVars["HitDamage"].IntValue : bpm / divisor, combo / divisor);
    }
}
