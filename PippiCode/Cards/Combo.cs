using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Combo() : PippiCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy), ITranscendenceCard
{
    CardModel ITranscendenceCard.GetTranscendenceTransformedCard() => ModelDb.Card<StreamAttack>();

    protected override IEnumerable<CardKeyword> StandardKeywords => Light ? [] : [CardKeyword.Innate];
    internal const int Hits = 4;
    protected override IEnumerable<DynamicVar> StandardVars => Light
        ? [new PeakDamageVar(10, 3), new DynamicVar("Combo", 60)]
        : [new PeakDamageVar(3, 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Light ? [HoverTipFactory.FromPower<ComboPower>()] : [];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (!Light)
        {
            await PippiCardAttacks.AttackTarget(context, this, play, 1, hitCount: Hits);
            return;
        }
        await PippiCardAttacks.AttackTarget(context, this, play, 3);
        await GainCombo(context, play, DynamicVars["Combo"].IntValue);
    }

    protected override void UpgradeStandard() => DynamicVars.Damage.UpgradeValueBy(2);
}
