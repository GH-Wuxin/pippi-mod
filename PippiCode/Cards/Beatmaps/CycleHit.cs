using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class CycleHit() : BeatmapCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Percent", 50), new DynamicVar("Turns", 3)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Target is not { IsHittable: true } target)
            return;
        var mark = (CycleHitPower)ModelDb.Power<CycleHitPower>().ToMutable();
        mark.Chance = DynamicVars["Percent"].IntValue;
        await PowerCmd.Apply(context, mark, target, DynamicVars["Turns"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => DynamicVars["Percent"].UpgradeValueBy(25);
}
