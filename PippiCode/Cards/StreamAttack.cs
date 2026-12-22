using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Cards;

public sealed class StreamAttack() : PippiCard(0, CardType.Attack, CardRarity.Ancient, TargetType.RandomEnemy)
{
    protected override bool HasEnergyCostX => !Light;
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Divisor", 15), new DynamicVar("HitDamage", 8)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        Light ? [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<ComboPower>()] : [HoverTipFactory.FromPower<ComboPower>()];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        bool inCombat = CombatState is not null && CombatManager.Instance.IsInProgress;
        description.Add("StreamInCombat", inCombat);
        int damage = 0;
        int hits = 0;
        if (inCombat)
        {
            (damage, hits) = GetStreamValues(previewCost: true);
            hits = ChartRules.For(Owner).PreviewHitCount(this, hits);
            if (damage > 0)
            {
                var preview = new DamageVar(damage, ValueProp.Move);
                var mode = UpgradePreviewType == CardUpgradePreviewType.Combat ? CardPreviewMode.Upgrade : CardPreviewMode.Normal;
                preview.UpdateCardPreview(this, mode, null, runGlobalHooks: true);
                damage = (int)preview.PreviewValue;
            }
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
        using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.Stream, hit, combat.HittableEnemies);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .TargetingRandomOpponents(combat, allowDuplicates: true)
            .WithHitCount(hits)
            .OnlyPlayAnimOnce()
            .WithPippiHitEffect(hit)
            .Execute(choiceContext);
    }

    protected override void UpgradeStandard() => DynamicVars["Divisor"].UpgradeValueBy(-5);

    private (int Damage, int Hits) GetStreamValues(bool previewCost = false)
    {
        int hits = CurrentCombo / DynamicVars["Divisor"].IntValue;
        int damage = DynamicVars["HitDamage"].IntValue;
        if (Light) return (damage, hits);

        // Snapshot Combo once per play. Resolve the native captured X after payment.
        int x = previewCost ? PreviewX() : ResolveEnergyXValue();
        return x > 0 ? ((int)Math.Min(int.MaxValue, (long)damage * x), hits) : (0, 0);
    }

    private int PreviewX()
    {
        // Mirror event cards that preserve X while free, or pay an extra surcharge.
        bool free = EventCardMarks.FreeXThisTurn(this);
        int cost = free ? Owner.PlayerCombatState!.Energy : EnergyCost.GetAmountToSpend();
        int x = Hook.ModifyXValue(CombatState!, this, cost);
        return free ? x : Math.Max(0, x - EventCardMarks.Surcharge(this));
    }
}
