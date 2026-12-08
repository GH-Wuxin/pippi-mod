using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public sealed class HiddenMod() : PippiModCard(2, CardType.Power, TargetType.Self)
{
    protected override IEnumerable<CardKeyword> StandardKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<IntangiblePower>(), new HoverTip(ModelDb.Power<NemesisPower>().Title,
            new MegaCrit.Sts2.Core.Localization.LocString("powers", "PIPPI-PLAYER_NEMESIS.description"),
            ModelDb.Power<NemesisPower>().Icon)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (PippiFight.For(Owner.Creature) is { } fight)
            fight.SilverGrade = true;
        await PowerCmd.Apply<IntangiblePower>(context, Owner.Creature, 1, Owner.Creature, this);
        await PowerCmd.Apply<NemesisPower>(context, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void UpgradeStandard()
    {
        if (!GeneratedByModForm)
            RemoveKeyword(CardKeyword.Ethereal);
    }
}
