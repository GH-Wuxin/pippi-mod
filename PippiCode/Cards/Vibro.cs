using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;
using PippiModel = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Cards;

public sealed class Vibro() : PippiCard(1, CardType.Power, CardRarity.Ancient, TargetType.Self), ITomeCard
{
    CharacterModel ITomeCard.TomeCharacter => ModelDb.Character<PippiModel>();

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BpmPower>()];

    protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        PowerCmd.Apply<VibroPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}
