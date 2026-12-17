using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    // Called after opening or changing the current track, before the card leaves play.
    internal static Task PlaySong(PlayerChoiceContext ctx, CardPlay play, BeatmapCard card) =>
        For(play.Player).ResolveSong(ctx,play,card);

    private async Task ResolveSong(PlayerChoiceContext ctx, CardPlay play, BeatmapCard card)
    {
        if (!Light && card is SetlistCard)
        {
            await Tempo(ctx,card,card.IsUpgraded ? 90 : 60);
            await ComboGain(ctx,card,card.IsUpgraded ? 150 : 100);
        }
        if (!Live) return;
        int V(string key) => card.DynamicVars[key].IntValue;
        int Damage() => V("Damage");
        Task Block() => CreatureCmd.GainBlock(Self,card.DynamicVars.Block,play);
        bool changed = Info(play).Changed;
        var target = play.Target;
        var discard = Pile(PileType.Discard);
        var draw = Pile(PileType.Draw);
        switch (card)
        {
            case NewBeginnings:
                await CardPileCmd.Draw(ctx,V("Cards"),player);
                break;
            case Circles:
                await Hit(ctx,play,Damage());
                if (Live) await Recover(c => c is BeatmapCard);
                break;
            case KyuKurarin:
                await CreatureCmd.Damage(ctx,Self,2,ValueProp.Unpowered | ValueProp.Unblockable,card,play);
                if (Live) await CardPileCmd.Draw(ctx,V("Cards"),player);
                break;
            case Quaver:
                if (!await SpendBpm(ctx,card,20,play) && Light) return;
                await Block();
                await CardPileCmd.Draw(ctx,1,player);
                break;
            case SidetrackedDay:
                await Block();
                if (changed) await Top(ctx,card,PileType.Discard,c => c is BeatmapCard);
                break;
            case CycleHit:
                if (target?.IsHittable != true) return;
                await PowerCmd.Apply<VulnerablePower>(ctx,target,V("Vulnerable"),Self,card);
                await PowerCmd.Apply<WeakPower>(ctx,target,V("Weak"),Self,card);
                break;
            case SaveMe:
                await Block();
                if (changed) await RetainOne(ctx,card);
                break;
            case Padoru:
                var pool = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<BeatmapCard>()
                    .Where(c => c.Rarity == CardRarity.Common).OrderBy(c => c.Id.Entry,StringComparer.Ordinal);
                var gift = CardFactory.GetDistinctForCombat(player,pool,1,player.RunState.Rng.CombatCardGeneration).FirstOrDefault();
                if (gift == null) return;
                gift.EnergyCost.SetThisTurnOrUntilPlayed(0);
                await CardPileCmd.AddGeneratedCardToCombat(gift,PileType.Hand,player);
                break;
            case TearRain:
                await Block();
                await Burn(ctx,card);
                break;
            case TowerOfHeaven:
                await Block();
                if (Light) await Tempo(ctx,card,20);
                card.DynamicVars.Block.BaseValue += 3;
                break;
            case AngeDuBlancPur:
                await Block();
                break;
            case Down:
                if (await SpendBpm(ctx,card,30,play) || !Light) await Hit(ctx,play,Damage(),2);
                break;
            case AFoolMoonNight:
                await Hit(ctx,play,Damage(),3);
                break;
            case CantDefeatAirman:
                await Hit(ctx,play,Damage(),2);
                if (play.IsLastInSeries && target is { IsAlive:true } && card.Pile?.Type == PileType.Play &&
                    play.ResultPile == PileType.Discard && Live)
                    await CardPileCmd.Add(card,PileType.Hand);
                break;
            case Lionheart:
                if (Light && !await SpendCombo(ctx,30,play)) return;
                await Hit(ctx,play,Damage());
                if (Live && (Light || await SpendCombo(ctx,30,play))) await Block();
                break;
            case FirstStorm:
                await Hit(ctx,play,Damage(),Info(play).First ? 2 : 1);
                break;
            case KyouranHeyKids:
                await Hit(ctx,play,Damage());
                if (Live && changed) await CardPileCmd.Draw(ctx,1,player);
                break;
            case NoTitle:
                await CardPileCmd.ShuffleIfNecessary(ctx,player);
                await Auto(ctx,play,draw.Cards.FirstOrDefault());
                break;
            case MouIiKai:
                if (await SpendCombo(ctx,50,play) || !Light)
                    await Auto(ctx,play,discard.Cards.LastOrDefault(c => c.Type == CardType.Attack));
                break;
            case HeatAbnormal:
                _heat++;
                await Tempo(ctx,card,Amount<BpmPower>());
                break;
            case MyLove:
                int repetitions = 2 + Changes;
                for (int i=0; i<repetitions && Live; i++)
                    await CreatureCmd.GainBlock(Self,V("Block"),ValueProp.Move,play,fast:true);
                break;
            case EverythingWillFreeze:
                await Block();
                foreach (var c in Hand.ToArray()) c.GiveSingleTurnRetain();
                break;
            case TrueDjMag:
                await Block();
                var guest = discard.Cards.OfType<BeatmapCard>().LastOrDefault();
                if (guest == null) break;
                bool added = Light && _djGuests.Add(guest);
                try { await Auto(ctx,play,guest); }
                finally { if (added) _djGuests.Remove(guest); }
                break;
            case GenryuuKaiko:
                foreach (var c in discard.Cards.Take(V("Cards")).ToArray())
                    if (c.Pile == discard) await CardPileCmd.Add(c,PileType.Hand);
                break;
            case RuleCut:
                await Burn(ctx,card);
                await Auto(ctx,play,draw.Cards.FirstOrDefault(c => c.Type == CardType.Attack));
                break;
            case Uta:
                await Hit(ctx,play,Damage());
                break;
            case AscensionToHeaven:
                await Hit(ctx,play,Damage(),Amount<BpmPower>()/50);
                break;
            case BassdropFreaks:
                if (await SpendBpm(ctx,card,40,play) || !Light) await Hit(ctx,play,Damage(),Light ? V("Hits") : 2);
                break;
            case Gumbarlzo:
                await Hit(ctx,play,Damage());
                if (Live && Info(play).Sequence)
                {
                    await PlayerCmd.GainEnergy(1,player);
                    await CardPileCmd.Draw(ctx,1,player);
                }
                break;
            case Mmmmmmm:
                await Hit(ctx,play,Damage(),7);
                break;
            case ImageMaterial:
                await Hit(ctx,play,Damage(),4);
                break;
            case AiNoSukima:
                await PowerCmd.Apply<GapChordPower>(ctx,Self,V("Hit"),Self,card);
                break;
            case SoundChimera:
                await PowerCmd.Apply<ChimeraPower>(ctx,Self,1,Self,card);
                break;
            case DiscoPrince:
                await CreatureCmd.Heal(Self,V("Heal"));
                if (changed) await Top(ctx,card,PileType.Discard,c => c is BeatmapCard);
                break;
            case Tsukinami:
                await PowerCmd.Apply<StrengthPower>(ctx,Self,1,Self,card);
                if (changed) await PowerCmd.Apply<RitualPower>(ctx,Self,1,Self,card);
                break;
            case CapriccioInBlue:
                await Auto(ctx,play,draw.Cards.FirstOrDefault(c => c.Type == CardType.Skill));
                if (Live) await Auto(ctx,play,draw.Cards.FirstOrDefault(c => c.Type == CardType.Attack));
                break;
            case YomiYori:
                if (!await SpendCombo(ctx,100,play)) return;
                using (PippiSignatureAttack.Begin(Self,SignatureAttack.Yomi,"vfx/vfx_big_slash_impact",[target!]))
                    await Hit(ctx,play,Damage(),2);
                break;
            case ThroughTheFireAndFlames:
                int count = await Burn(ctx,card,many:true);
                await Hit(ctx,play,Damage(),count+1);
                break;
            case OperationZenithfall:
                await Hit(ctx,play,Damage(),3 + Changes * (Light ? V("PerChange") : 1));
                break;
            case YuuakuNoInori:
                await PowerCmd.Apply<PrayerPower>(ctx,Self,1,Self,card);
                break;
            default: throw new InvalidOperationException(card.Id.Entry);
        }
    }
}
