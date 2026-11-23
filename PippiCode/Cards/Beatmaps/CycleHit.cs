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

public sealed class CycleHit() : BeatmapCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Step", 50), new DynamicVar("DexStep", 100), new DynamicVar("SpendCap", 300)];

    protected override async Task PlayBeatmap(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PippiBalance.FirstResolution(cardPlay))
            return;
        var creature = Owner.Creature;
        int paid = PippiFight.For(creature) is { } fight
            ? await fight.LoseCombo(creature, Math.Min(fight.Combo, DynamicVars["SpendCap"].IntValue)) : 0;
        int strength = paid / DynamicVars["Step"].IntValue;
        int dexterity = paid / DynamicVars["DexStep"].IntValue;
        if (strength > 0)
            await PowerCmd.Apply<StrengthPower>(choiceContext, creature, strength, creature, this);
        if (dexterity > 0)
            await PowerCmd.Apply<DexterityPower>(choiceContext, creature, dexterity, creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Step"].UpgradeValueBy(-10);
        DynamicVars["DexStep"].UpgradeValueBy(-25);
    }
}
