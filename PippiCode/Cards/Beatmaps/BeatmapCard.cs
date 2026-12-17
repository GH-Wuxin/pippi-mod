using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Cards;

public abstract class BeatmapCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : PippiCard(cost, type, rarity, target)
{
    [CustomEnum, KeywordProperties(AutoKeywordPosition.Before)]
    public static CardKeyword Beatmap;

    protected virtual IEnumerable<CardKeyword> AdditionalKeywords => [];
    protected sealed override IEnumerable<CardKeyword> StandardKeywords => [Beatmap, .. AdditionalKeywords];
    public override string BetaPortraitPath => PortraitPath;

    protected sealed override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        BeatmapCue.Trigger(cardPlay);
        if (Owner.PlayerCombatState != null)
            await ChartRules.For(Owner).OpenSong(choiceContext, cardPlay);
        if (Light && this is (SidetrackedDay or CycleHit or SaveMe or MyLove or AiNoSukima or DiscoPrince or Tsukinami or YomiYori))
            await ChartRules.PlaySong(choiceContext, cardPlay, this);
        else
            await PlayBeatmap(choiceContext, cardPlay);
    }

    protected abstract Task PlayBeatmap(PlayerChoiceContext choiceContext, CardPlay cardPlay);
}
