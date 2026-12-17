using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

// Normal charts have a separate cost and a guaranteed bonus on each play.
public abstract class SetlistCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    BeatmapCard(Math.Max(0, cost - 1), type, rarity, target)
{
    // Most charts still share their printed values. Keep the original Normal
    // print and upgrade together when a chart has been retuned for Light only.
    private static readonly Dictionary<Type, LightCardValues> NormalPrints = new()
    {
        [typeof(Quaver)] = new(0, 0, ("Block", 4, 7)),
        [typeof(Down)] = new(0, 0, ("Damage", 4, 6)),
        [typeof(BassdropFreaks)] = new(1, 1, ("Damage", 6, 8)),
        [typeof(OperationZenithfall)] = new(3, 3, ("Damage", 5, 7))
    };
    private LightCardValues Print => !Light && NormalPrints.TryGetValue(GetType(), out var normal)
        ? normal : LightCardValues.All[GetType()];
    protected override IEnumerable<DynamicVar> StandardVars => Print.Create([]);
    protected override void UpgradeStandard() => Print.Upgrade(this, changeCost: false);
    public override bool GainsBlock => this is Quaver or TearRain or TowerOfHeaven or AngeDuBlancPur or Lionheart or EverythingWillFreeze or TrueDjMag;
    protected override bool IsPlayable => CombatState is null || !Light || this switch
    {
        Quaver => ChartRules.CanPay(Owner, 20),
        Down => ChartRules.CanPay(Owner, 30),
        BassdropFreaks => ChartRules.CanPay(Owner, 40),
        Lionheart => CurrentCombo >= 30,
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

public sealed class CantDefeatAirman() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{ }

public sealed class Lionheart() : SetlistCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{ }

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
{ }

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
{ }

public sealed class ImageMaterial() : SetlistCard(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{ }

public sealed class SoundChimera() : SetlistCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{ }

public sealed class CapriccioInBlue() : SetlistCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
}

public sealed class ThroughTheFireAndFlames() : SetlistCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{ }

public sealed class OperationZenithfall() : SetlistCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{ }

public sealed class YuuakuNoInori() : SetlistCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{ }
