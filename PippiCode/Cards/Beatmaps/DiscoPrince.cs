using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class DiscoPrince() : BeatmapCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> AdditionalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(13)];
    protected override Task PlayBeatmap(PlayerChoiceContext context, CardPlay play) =>
        PippiBalance.FirstResolution(play)
            ? CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue)
            : Task.CompletedTask;
    protected override void OnUpgrade() => DynamicVars.Heal.UpgradeValueBy(7);
}
