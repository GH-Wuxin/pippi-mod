using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class DiscoPrince() : BeatmapCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> StandardVars => [new HealVar(13)];
    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
    protected override void UpgradeStandard() => DynamicVars.Heal.UpgradeValueBy(7);
}
