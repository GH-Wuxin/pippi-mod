using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Pippi.PippiCode.Cards;

public sealed class Tsukinami() : BeatmapCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override CardType Type => Light ? CardType.Power : base.Type;
    protected override IEnumerable<CardKeyword> AdditionalKeywords => Light ? [] : [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => Light
        ? [new HoverTip(new LocString("card_keywords", "PIPPI-WRATH.title"),
            new LocString("card_keywords", "PIPPI-WRATH.description"),
            ResourceLoader.Load<Texture2D>("res://Pippi/images/ui/wrath.svg"))]
        : [HoverTipFactory.FromPower<RitualPower>()];

    protected override async Task PlayBeatmap(PlayerChoiceContext context, CardPlay play)
    {
        await PowerCmd.Apply<RitualPower>(context, Owner.Creature, 3, Owner.Creature, this);
    }

    protected override void UpgradeStandard() => AddKeyword(CardKeyword.Innate);
}
