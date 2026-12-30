using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

// Each chart declares its actual Normal cost and stats. Light may use a different print.
public abstract class SetlistCard(int cost, CardType type, CardRarity rarity, TargetType target,
    params (string Name, decimal Base, decimal Upgraded)[] values) :
    BeatmapCard(cost, type, rarity, target)
{
    private readonly LightCardValues _normal = new(cost, cost, values);
    private LightCardValues Print => Light ? LightCardValues.All[GetType()] : _normal;
    protected override IEnumerable<DynamicVar> StandardVars => Print.Create([]);
    protected override void UpgradeStandard()
    {
        Print.Upgrade(this, changeCost: false);
        if (this is EverythingWillFreeze) RemovePrintedExhaust();
        if (this is SoundChimera or YuuakuNoInori or CapriccioInBlue) EnergyCost.UpgradeBy(-1);
        if (this is RuleCut) AddKeyword(CardKeyword.Retain);
    }
    public override TargetType TargetType =>
        this is ThroughTheFireAndFlames ? (Light ? TargetType.RandomEnemy : TargetType.AllEnemies) :
        Light && this is GenryuuKaiko ? TargetType.AnyEnemy :
        !Light && this is AscensionToHeaven ? TargetType.AllEnemies : base.TargetType;
    public override bool GainsBlock =>
        this is TearRain or TowerOfHeaven or AngeDuBlancPur or Lionheart ||
        (Light && this is (Quaver or EverythingWillFreeze));
    protected override bool IsPlayable => CombatState is null || this switch
    {
        Quaver => ChartRules.CanPay(Owner, Light ? 20 : DynamicVars["Bpm"].IntValue),
        TearRain when Light => ChartRules.CanPay(Owner, 30),
        KyouranHeyKids when Light => CurrentCombo >= 300,
        GenryuuKaiko when Light => ChartRules.CanPay(Owner, 50),
        AscensionToHeaven when Light => CurrentCombo >= 30,
        Down when Light => CurrentCombo >= 45,
        BassdropFreaks when Light => CurrentCombo >= 50,
        Lionheart => !Light || CurrentCombo >= 30,
        CapriccioInBlue blue when Light => ChartRules.CanPay(Owner, blue.TotalBpmCost),
        MouIiKai => Light ? ChartRules.CanPay(Owner, 35) : CurrentCombo >= 50,
        _ => true
    };
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    protected sealed override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        ChartRules.PlaySong(context, play, this);
}

public sealed class NewBeginnings() : SetlistCard(0, CardType.Skill, CardRarity.Basic, TargetType.Self, ("Cards", 2, 3))
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust, CardKeyword.Innate];
}

public sealed class Circles() : SetlistCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, ("Damage", 12, 18))
{ }

public sealed class KyuKurarin() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, ("Cards", 2, 3))
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class Quaver() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, ("Bpm", 20, 10))
{ }

public sealed class Padoru() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class TearRain() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, ("Block", 3, 4))
{ }

public sealed class TowerOfHeaven() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, ("Block", 8, 12))
{ }

public sealed class AngeDuBlancPur() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self, ("Block", 18, 24))
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain];
}

public sealed class Down() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, ("Damage", 8, 12))
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class AFoolMoonNight() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy, ("Damage", 6, 9))
{ }

public sealed class CantDefeatAirman() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, ("Damage", 10, 14))
{ }

public sealed class Lionheart() : SetlistCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, ("Block", 12, 15))
{
    protected override IEnumerable<DynamicVar> StandardVars => Light ? base.StandardVars : [.. base.StandardVars, new GuardDamage()];

    private sealed class GuardDamage() : DamageVar(0, ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode, Creature? target, bool hooks)
        {
            if (card.IsCanonical || card.CombatState == null) return;
            var block = new BlockVar(card.DynamicVars.Block.BaseValue, ValueProp.Move);
            block.UpdateCardPreview(card, mode, null, hooks);
            var damage = new DamageVar(card.Owner.Creature.Block + decimal.Floor(block.PreviewValue), ValueProp.Move);
            damage.UpdateCardPreview(card, mode, target, hooks);
            PreviewValue = damage.PreviewValue;
        }
    }
}

public sealed class FirstStorm() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, ("Damage", 12, 17))
{ }

public sealed class KyouranHeyKids() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, ("Damage", 12, 18))
{ }

public sealed class NoTitle() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class MouIiKai() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{ }

public sealed class HeatAbnormal() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class EverythingWillFreeze() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class TrueDjMag() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class GenryuuKaiko() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, ("Cards", 3, 5))
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class RuleCut() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class Uta() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, ("Damage", 14, 20))
{ }

public sealed class AscensionToHeaven() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, ("Damage", 4, 6))
{ }

public sealed class BassdropFreaks() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, ("Damage", 18, 24))
{ }

public sealed class Gumbarlzo() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, ("Damage", 18, 26))
{ }

public sealed class Mmmmmmm() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy, ("Damage", 5, 7))
{
    internal const int RandomHits = 7;
}

public sealed class ImageMaterial() : SetlistCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, ("Damage", 8, 11))
{ }

public sealed class SoundChimera() : SetlistCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{ }

public sealed class CapriccioInBlue() : SetlistCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    internal int TotalBpmCost => DynamicVars["Payments"].IntValue * DynamicVars["Bpm"].IntValue;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Light
        ? [HoverTipFactory.FromPower<BpmPower>(), HoverTipFactory.FromPower<DexterityPower>()]
        : base.ExtraHoverTips;

    internal CardModel? Encore { get; set; }
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int count) =>
        Encore == card ? count + 1 : count;
    public override System.Threading.Tasks.Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (Encore == card) Encore = null;
        return Task.CompletedTask;
    }
    protected override void AfterCloned()
    {
        base.AfterCloned();
        Encore = null;
    }
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class ThroughTheFireAndFlames() : SetlistCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, ("Damage", 8, 10))
{ }

public sealed class OperationZenithfall() : SetlistCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, ("Damage", 8, 10))
{
    private const int BaseHits = 2;

    internal int LightHits(int changes) => BaseHits + 2 * changes;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        if (!Light)
        {
            bool live = !IsCanonical && CombatState is not null && CombatManager.Instance.IsInProgress && Owner.PlayerCombatState is not null;
            int n = 3;
            if (live)
            {
                var chart = ChartRules.For(Owner);
                n += (chart.Changes + (chart.IsChanging(this) ? 1 : 0)) * (IsUpgraded ? 3 : 2);
                n = chart.PreviewHitCount(this, n);
            }
            description.Add("NormalZenithHits", n);
            description.Add("NormalLive", live);
            return;
        }
        bool inCombat = !IsCanonical && CombatState is not null && CombatManager.Instance.IsInProgress && Owner.PlayerCombatState is not null;
        int hits = inCombat ? ChartRules.For(Owner).PreviewZenithfallHits(this) : BaseHits;
        description.Add("LightLive", inCombat);
        description.Add("ZenithHits", hits);
    }
}

public sealed class YuuakuNoInori() : SetlistCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{ }
