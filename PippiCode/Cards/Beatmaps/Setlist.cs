using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

// Normal charts share the regular Combo and BPM rules.
public abstract class SetlistCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    BeatmapCard(rarity == CardRarity.Basic ? cost : Math.Max(0, cost - 1), type, rarity, target)
{
    // Most charts still share their printed values. Keep the original Normal
    // print and upgrade together when a chart has been retuned for Light only.
    private static readonly Dictionary<Type, LightCardValues> NormalPrints = new()
    {
        [typeof(NewBeginnings)] = new(0, 0, ("Cards", 2, 3)),
        [typeof(Circles)] = new(1, 1, ("Damage", 12, 18)),
        [typeof(KyuKurarin)] = new(0, 0, ("Cards", 2, 3)),
        [typeof(Quaver)] = new(0, 0, ("Bpm", 20, 10)),
        [typeof(Padoru)] = new(1, 0),
        [typeof(TearRain)] = new(1, 1, ("Block", 3, 4)),
        [typeof(TowerOfHeaven)] = new(1, 1, ("Block", 8, 12)),
        [typeof(AngeDuBlancPur)] = new(2, 2, ("Block", 18, 24)),
        [typeof(Down)] = new(0, 0, ("Damage", 8, 12)),
        [typeof(AFoolMoonNight)] = new(1, 1, ("Damage", 6, 9)),
        [typeof(CantDefeatAirman)] = new(2, 2, ("Damage", 10, 14)),
        [typeof(Lionheart)] = new(1, 1, ("Block", 16, 22)),
        [typeof(FirstStorm)] = new(1, 1, ("Damage", 12, 17)),
        [typeof(KyouranHeyKids)] = new(1, 1, ("Damage", 12, 18)),
        [typeof(NoTitle)] = new(0, 0),
        [typeof(MouIiKai)] = new(0, 0),
        [typeof(HeatAbnormal)] = new(0, 0),
        [typeof(EverythingWillFreeze)] = new(1, 1),
        [typeof(TrueDjMag)] = new(1, 1),
        [typeof(GenryuuKaiko)] = new(1, 1, ("Cards", 3, 5)),
        [typeof(RuleCut)] = new(1, 0),
        [typeof(Uta)] = new(0, 0, ("Damage", 14, 20)),
        [typeof(AscensionToHeaven)] = new(1, 1, ("Damage", 4, 6)),
        [typeof(BassdropFreaks)] = new(1, 1, ("Damage", 18, 24)),
        [typeof(Gumbarlzo)] = new(1, 1, ("Damage", 18, 26)),
        [typeof(Mmmmmmm)] = new(2, 2, ("Damage", 5, 7)),
        [typeof(ImageMaterial)] = new(3, 3, ("Damage", 8, 11)),
        [typeof(SoundChimera)] = new(2, 1),
        [typeof(CapriccioInBlue)] = new(3, 2),
        [typeof(ThroughTheFireAndFlames)] = new(2, 2, ("Damage", 8, 10)),
        [typeof(OperationZenithfall)] = new(3, 3, ("Damage", 8, 10)),
        [typeof(YuuakuNoInori)] = new(2, 1),
    };
    private LightCardValues Print => !Light && NormalPrints.TryGetValue(GetType(), out var normal)
        ? normal : LightCardValues.All[GetType()];
    protected override IEnumerable<DynamicVar> StandardVars => Print.Create([]);
    protected override void UpgradeStandard()
    {
        Print.Upgrade(this, changeCost: false);
        if (this is EverythingWillFreeze) RemovePrintedExhaust();
        if (this is SoundChimera or YuuakuNoInori or CapriccioInBlue) EnergyCost.UpgradeBy(-1);
        if (this is RuleCut) AddKeyword(CardKeyword.Retain);
    }
    public override TargetType TargetType =>
        !Light && this is (AFoolMoonNight or AscensionToHeaven or ThroughTheFireAndFlames)
            ? TargetType.AllEnemies : base.TargetType;
    public override bool GainsBlock =>
        this is TearRain or TowerOfHeaven or AngeDuBlancPur or Lionheart ||
        (Light && this is (TrueDjMag or Quaver or EverythingWillFreeze));
    protected override bool IsPlayable => CombatState is null || this switch
    {
        Quaver => ChartRules.CanPay(Owner, Light ? 20 : DynamicVars["Bpm"].IntValue),
        Down when Light => ChartRules.CanPay(Owner, 30),
        BassdropFreaks when Light => ChartRules.CanPay(Owner, 40),
        Lionheart => !Light || CurrentCombo >= 30,
        MouIiKai => CurrentCombo >= 50,
        _ => true
    };
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card != this || IsPlayable;
    protected sealed override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        ChartRules.PlaySong(context, play, this);
}

public sealed class NewBeginnings() : SetlistCard(0, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust, CardKeyword.Innate];
}

public sealed class Circles() : SetlistCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{ }

public sealed class KyuKurarin() : SetlistCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class Quaver() : SetlistCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{ }

public sealed class Padoru() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class TearRain() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{ }

public sealed class TowerOfHeaven() : SetlistCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{ }

public sealed class AngeDuBlancPur() : SetlistCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain];
}

public sealed class Down() : SetlistCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class AFoolMoonNight() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{ }

public sealed class CantDefeatAirman() : SetlistCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{ }

public sealed class Lionheart() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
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

public sealed class FirstStorm() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{ }

public sealed class KyouranHeyKids() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{ }

public sealed class NoTitle() : SetlistCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class MouIiKai() : SetlistCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{ }

public sealed class HeatAbnormal() : SetlistCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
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

public sealed class GenryuuKaiko() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class RuleCut() : SetlistCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class Uta() : SetlistCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{ }

public sealed class AscensionToHeaven() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{ }

public sealed class BassdropFreaks() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{ }

public sealed class Gumbarlzo() : SetlistCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{ }

public sealed class Mmmmmmm() : SetlistCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.RandomEnemy)
{
    internal const int RandomHits = 7;
}

public sealed class ImageMaterial() : SetlistCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{ }

public sealed class SoundChimera() : SetlistCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{ }

public sealed class CapriccioInBlue() : SetlistCard(3, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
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

public sealed class ThroughTheFireAndFlames() : SetlistCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{ }

public sealed class OperationZenithfall() : SetlistCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    private const int BaseHits = 3;

    internal int LightHits(int changes) => BaseHits + changes * DynamicVars["PerChange"].IntValue;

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
        bool inCombat = CombatState is not null && CombatManager.Instance.IsInProgress && Owner.PlayerCombatState is not null;
        int hits = inCombat ? ChartRules.For(Owner).PreviewZenithfallHits(this) : BaseHits;
        description.Add("ZenithHits", hits);
    }
}

public sealed class YuuakuNoInori() : SetlistCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{ }
