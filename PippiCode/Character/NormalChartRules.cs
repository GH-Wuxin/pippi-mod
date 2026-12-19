using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    private int _normalChimeraHits;
    internal int ChimeraHits => _normalChimeraHits;
    private int _normalExhausts;
    private CardPlay? _previousPlay;
    private bool _quaver;

    internal bool FreeFromQuaver(CardModel card) =>
        _quaver && card.Type == CardType.Skill && !card.EnergyCost.CostsX;

    private void SetQuaver(bool active)
    {
        if (_quaver == active) return;
        _quaver = active;
        foreach (var card in Hand.Where(c => c.Type == CardType.Skill).ToArray())
            card.InvokeEnergyCostChanged();
    }

    private BeatmapCard? LastExhaustedSong() => Pile(PileType.Exhaust).Cards.OfType<BeatmapCard>().LastOrDefault();

    private async Task ReplayPreviousSkill(PlayerChoiceContext ctx, CardPlay previous)
    {
        var source = previous.Card;
        // An auto-played attack cannot recurse into a skill still resolving on the stack.
        if (source.Pile?.Type == PileType.Play || !RareAutoQueue.CanAutoPlay(Combat, source) ||
            global::Pippi.PippiCode.Difficulty.HiddenCombat.Remaining(player) == 0) return;
        var copy = source.CreateDupe(player);
        if (copy.EnergyCost.CostsX) copy.EnergyCost.CapturedXValue = source.EnergyCost.CapturedXValue;
        copy.LastStarsSpent = source.LastStarsSpent;
        var target = previous.Target;
        if (copy.TargetType == TargetType.AnyEnemy && target?.IsHittable != true) target = null;
        if (copy.TargetType == TargetType.AnyAlly && target?.IsAlive != true) target = null;
        await PartyReplay.Play(ctx, copy, target, captured:true);
    }
    internal async Task<CardModel?> TakeIntoHand(PlayerChoiceContext ctx, CardModel source, PileType from, Func<CardModel, bool> accept)
    {
        if (!Live || Hand.Count >= CardPile.MaxCardsInHand) return null;
        var pile = Pile(from);
        var choice = await Choose(ctx, source, pile.Cards.Where(accept));
        if (choice == null || choice.Owner != player || choice.Pile != pile || !Live ||
            Hand.Count >= CardPile.MaxCardsInHand) return null;
        var moved = await CardPileCmd.Add(choice, PileType.Hand);
        return moved.success && choice.Pile?.Type == PileType.Hand ? choice : null;
    }

    private async Task NormalLibrary(PlayerChoiceContext ctx, CardPlay play)
    {
        if (_drewOtherChartThisTurn || _drawingOtherChart || !Live || !play.IsLastInSeries ||
            play.Card is not BeatmapCard || IsDjGuest(play.Card)) return;
        RelicModel? relic = player.GetRelic<global::Pippi.PippiCode.Relics.Peppy>() is { IsMelted:false } fused
            ? fused : player.GetRelic<global::Pippi.PippiCode.Relics.OsuStable>();
        if (relic is not { IsMelted:false }) return;
        var draw = Pile(PileType.Draw);
        var songs = draw.Cards.OfType<BeatmapCard>().Where(c => c.GetType() != play.Card.GetType())
            .DistinctBy(c => c.Id).ToArray();
        _drawingOtherChart = true;
        try
        {
            foreach(var song in songs)
            {
                if (!Live || Hand.Count >= CardPile.MaxCardsInHand) break;
                if (song.Pile != draw) continue;
                if (!MegaCrit.Sts2.Core.Hooks.Hook.ShouldDraw(Combat,player,false,out var blocked))
                {
                    if (blocked != null) await MegaCrit.Sts2.Core.Hooks.Hook.AfterPreventingDraw(Combat,blocked);
                    break;
                }
                var result = await CardPileCmd.Add(song,PileType.Hand);
                if(!result.success || song.Pile?.Type!=PileType.Hand) continue;
                if (!_drewOtherChartThisTurn) relic.Flash();
                _drewOtherChartThisTurn = true;
                await global::Pippi.PippiCode.Ancients.YuzuDraw.TargetedCardDrawn(ctx,Combat,song);
            }
        }
        finally { _drawingOtherChart = false; }
    }
    private async Task<int> NormalRecoverAll(PileType from, Func<CardModel,bool> accept)
    {
        var pile = Pile(from);
        int count = 0;
        foreach (var c in pile.Cards.Where(accept).ToArray())
        {
            if (!Live || Hand.Count >= CardPile.MaxCardsInHand) break;
            if (c.Pile != pile) continue;
            var result = await CardPileCmd.Add(c, PileType.Hand);
            if (result.success && c.Pile?.Type == PileType.Hand) count++;
        }
        return count;
    }

    private async Task NormalAuto(PlayerChoiceContext ctx, CardPlay play, IEnumerable<CardModel> ordered, PileType from, bool guest=false)
    {
        var snapshot=ordered.ToArray();
        using var queue=RareAutoQueue.Start(play,snapshot,snapshot.Length);
        if(queue is null) return;
        foreach(var c in snapshot)
        {
            if(!Live) break;
            if(c.Pile?.Type!=from || c.Owner!=player) continue;
            bool added=guest && _djGuests.Add(c);
            try { await queue.Play(c,()=>PartyReplay.Play(ctx,c,null)); }
            finally { if(added) _djGuests.Remove(c); }
        }
    }

    private async Task NormalVolley(PlayerChoiceContext ctx, CardPlay play, int damage, int hits=1)
    {
        if (!Live || hits<=0) return;
        var card=(PippiCard)play.Card;
        var attack=DamageCmd.Attack(damage).FromCard(card,play).WithPippiHitEffect()
            .TargetingAllOpponents(Combat).WithHitCount(hits).OnlyPlayAnimOnce();
        await attack.ExecutePresented(ctx,card);
    }

    // Shared effects fall through to ResolveSong using the appropriate card values.
    private async Task<bool> PlayNormalChart(PlayerChoiceContext ctx,CardPlay play,SetlistCard card)
    {
        int V(string key)=>card.DynamicVars[key].IntValue;
        int D()=>V("Damage");
        Task Block()=>CreatureCmd.GainBlock(Self,card.DynamicVars.Block,play);
        var change=Info(play).Changed;
        var draw=Pile(PileType.Draw); var discard=Pile(PileType.Discard);
        var target=play.Target;
        switch(card)
        {
            case NewBeginnings:
                await CardPileCmd.Draw(ctx,V("Cards"),player);
                break;
            case Circles:
                await Hit(ctx,play,D());
                if (Live && Hand.Count < CardPile.MaxCardsInHand && LastExhaustedSong() is { } song)
                    await CardPileCmd.Add(song, PileType.Hand);
                break;
            case KyuKurarin:
                await CreatureCmd.Damage(ctx,Self,card.IsUpgraded ? 1 : 2,MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered|MegaCrit.Sts2.Core.ValueProps.ValueProp.Unblockable,card,play);
                if(Live && Hand.Count<CardPile.MaxCardsInHand) await CardPileCmd.Draw(ctx,CardPile.MaxCardsInHand-Hand.Count,player);
                break;
            case Quaver:
                if (!await SpendBpm(ctx,card,V("Bpm"),play)) break;
                SetQuaver(true);
                break;
            case Padoru:
                var pool = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<BeatmapCard>()
                    .Where(c => c is not (Padoru or BlueZenith) && c.EnergyCost.Canonical == 0 && c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
                    .OrderBy(c => c.Id.Entry, StringComparer.Ordinal);
                var gifts = CardFactory.GetDistinctForCombat(player, pool, 3, player.RunState.Rng.CombatCardGeneration);
                foreach (var gift in gifts)
                {
                    if(card.IsUpgraded && gift.IsUpgradable) CardCmd.Upgrade(gift);
                    await CardPileCmd.AddGeneratedCardToCombat(gift,PileType.Hand,player);
                }
                break;
            case TearRain:
                await CreatureCmd.GainBlock(Self, Info(play).OtherHandCards * V("Block"),
                    MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, play);
                break;
            case TowerOfHeaven:
                await Block();
                card.DynamicVars.Block.BaseValue += 6;
                break;
            case AngeDuBlancPur:
                await CreatureCmd.GainBlock(Self, change ? (card.IsUpgraded ? 40 : 30) : V("Block"),
                    MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, play);
                break;
            case Down:
                if(target?.IsHittable==true) await PowerCmd.Apply<VulnerablePower>(ctx,target,card.IsUpgraded?2:1,Self,card);
                await Hit(ctx,play,D(),2);
                break;
            case AFoolMoonNight:
                await NormalVolley(ctx,play,D(),3);
                break;
            case Lionheart:
                await Block();
                await Hit(ctx,play,Self.Block);
                break;
            case KyouranHeyKids:
                await Hit(ctx,play,D());
                if(change && Live) await CardPileCmd.Draw(ctx,2,player);
                break;
            case NoTitle:
                await CardPileCmd.ShuffleIfNecessary(ctx,player);
                var openingSet=new List<CardModel>();
                foreach(var c in draw.Cards){openingSet.Add(c);if(c is not BeatmapCard)break;}
                await NormalAuto(ctx,play,openingSet,PileType.Draw);
                break;
            case MouIiKai:
                if (!await SpendCombo(ctx,50,play)) break;
                var encore = discard.Cards.Reverse().Where(c => c.Type == CardType.Attack && RareAutoQueue.CanAutoPlay(Combat,c))
                    .OrderByDescending(c => c.EnergyCost.GetWithModifiers(CostModifiers.All)).FirstOrDefault();
                if (encore != null) await Auto(ctx, play, encore);
                break;
            case HeatAbnormal:
                await Tempo(ctx,card,Amount<BpmPower>()); // No delayed halving.
                break;
            case EverythingWillFreeze:
                foreach(var c in Hand.ToArray()) c.GiveSingleTurnRetain();
                await PowerCmd.Apply<BlurPower>(ctx,Self,1,Self,card);
                break;
            case TrueDjMag:
                var guests = discard.Cards.Reverse().OfType<BeatmapCard>().Take(3);
                await NormalAuto(ctx,play,guests,PileType.Discard,guest:true);
                break;
            case GenryuuKaiko:
                foreach (var old in discard.Cards.Take(V("Cards")).ToArray())
                {
                    if (!Live || Hand.Count >= CardPile.MaxCardsInHand) break;
                    if (old.Pile == discard) await CardPileCmd.Add(old, PileType.Hand);
                }
                break;
            case RuleCut:
                int n=await Burn(ctx,card,many:true);
                await NormalAuto(ctx,play,draw.Cards.Where(c=>c.Type==CardType.Attack).Take(n),PileType.Draw);
                break;
            case AscensionToHeaven:
                await NormalVolley(ctx,play,D(),AscentHits(Amount<BpmPower>()));
                break;
            case BassdropFreaks:
                foreach(var e in Combat.HittableEnemies.ToArray())
                    if(e.Block>0) await CreatureCmd.LoseBlock(ctx,e,e.Block,null);
                await NormalVolley(ctx,play,D());
                break;
            case Gumbarlzo:
                await Hit(ctx,play,D());
                if (Live && Info(play).PreviousSkill is { } previous) await ReplayPreviousSkill(ctx, previous);
                break;
            case Mmmmmmm:
                await Hit(ctx,play,D(),Mmmmmmm.RandomHits);
                break;
            case SoundChimera:
                await PowerCmd.Apply<ChimeraPower>(ctx,Self,1,Self,card);
                break;
            case CapriccioInBlue capriccio:
                var score = draw.Cards.Take(2).ToArray();
                using (var queue = RareAutoQueue.Start(play, score, score.Length))
                {
                    if (queue == null) break;
                    foreach (var part in score)
                    {
                        if (!Live) break;
                        if (part.Pile != draw) continue;
                        capriccio.Encore = part;
                        try { await queue.Play(part, () => PartyReplay.Play(ctx, part, null)); }
                        finally { capriccio.Encore = null; }
                    }
                }
                break;
            case ThroughTheFireAndFlames:
                await NormalVolley(ctx,play,D(),1+_normalExhausts);
                break;
            case OperationZenithfall:
                int hits=3+Changes*(card.IsUpgraded?3:2);
                await Hit(ctx,play,D(),hits);
                break;
            case YuuakuNoInori:
                await PowerCmd.Apply<PrayerPower>(ctx,Self,2,Self,card);
                break;
            default:return false;
        }
        return true;
    }
}
