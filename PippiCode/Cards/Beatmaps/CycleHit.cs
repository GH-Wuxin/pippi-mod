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
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Step", 50)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        int lost = PippiFight.For(creature) is { } fight ? await fight.LoseCombo(creature, fight.Combo) : 0;
        int gains = (int)Math.Ceiling((decimal)lost / DynamicVars["Step"].IntValue);
        for (int i = 0; i < gains; i++)
        {
            if (Owner.RunState.Rng.Niche.NextBool())
                await PowerCmd.Apply<StrengthPower>(context, creature, 1, creature, this);
            else
                await PowerCmd.Apply<DexterityPower>(context, creature, 1, creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Step"].UpgradeValueBy(-20);
}
