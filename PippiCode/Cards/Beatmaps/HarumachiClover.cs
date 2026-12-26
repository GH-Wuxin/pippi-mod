using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Act4;

namespace Pippi.PippiCode.Cards;

public sealed class HarumachiClover() : BeatmapCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> StandardVars =>
        [new DynamicVar("Plays", 2), new DynamicVar("Turns", 4)];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        var ppy = Owner.Creature.CombatState?.Enemies.Select(e => e.Monster).OfType<Ppy>().FirstOrDefault();
        int extra = DynamicVars["Plays"].IntValue;
        foreach (var card in CardPile.GetCards(Owner, PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust))
        {
            card.BaseReplayCount += extra;
            ppy?.RecordReplay(this, card, extra);
        }
        await PowerCmd.Apply<HarumachiCloverPower>(context, Owner.Creature,
            DynamicVars["Turns"].BaseValue, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => EnergyCost.UpgradeBy(-1);
}
