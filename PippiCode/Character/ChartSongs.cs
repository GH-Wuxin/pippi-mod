using System.Runtime.CompilerServices;
using Godot;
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
using MegaCrit.Sts2.Core.Helpers;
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

    // Snapshot only this player's available piles. Exhaust triggers can draw, return
    // or create cards, so never restart enumeration or count failed moves.
    private async Task BurnLibrary(PlayerChoiceContext ctx, CardPlay play, int loss)
    {
        var cards = CardPile.GetCards(player, PileType.Hand, PileType.Draw, PileType.Discard)
            .Where(c => c != play.Card).ToArray();
        if (cards.Length == 0) return;
        var fire = PippiCardFolio.BeginFire(play);
        bool Active() => GodotObject.IsInstanceValid(fire) && fire.IsInsideTree() && !fire.IsQueuedForDeletion();
        // Absolute cues absorb the time already spent on exhaust hooks and
        // pile animations. Cmd.Wait honors Instant, combat end and test mode.
        Task At(float frame) => Active()
            ? Cmd.Wait(fire!.Call("delay_until", frame).AsSingle())
            : Task.CompletedTask;
        int count = 0;
        int batch = Math.Max(1, (cards.Length + 9) / 10);
        await At(8);
        if (Active()) PippiCardFolio.BindFireCard(fire!, play.Card);
        for (int i = 0; i < cards.Length; ++i)
        {
            if (i > 0 && i % batch == 0) await At(8 + 36f * i / cards.Length);
            if (!Live) return;
            var c = cards[i];
            if (c.Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard)) continue;
            bool inHand = c.Pile.Type == PileType.Hand;
            bool exhausted = inHand && Active()
                ? await PippiHandExhaustVisuals.BurnHandCard(ctx, c, fire!)
                : (await CardCmd.Exhaust(ctx, c, skipVisuals: !inHand))?.success == true;
            if (exhausted) count++;
        }
        // Only visual pulses share a clock. Resolve targets, deaths and HP
        // hooks one at a time, even if a pulse contains dozens of cards.
        int waves = Math.Min(count, 11);
        int previous = -1;
        var painted = new HashSet<Creature>();
        for (int i = 0; i < count && Live && Combat.HittableEnemies.Count > 0; i++)
        {
            int wave = i * waves / count;
            if (wave != previous)
            {
                previous = wave;
                painted.Clear();
                await At(66 + wave * Math.Min(10f, 50f / Math.Max(1, waves - 1)));
                if (!Live || Combat.HittableEnemies.Count == 0) break;
            }
            var victim = player.RunState.Rng.CombatTargets.NextItem(Combat.HittableEnemies);
            if (victim == null) break;
            if (painted.Add(victim))
            {
                if (Active() && victim.GetCreatureNode() is { } node)
                    fire!.Call("land", node.VfxSpawnPosition, wave, wave == waves - 1);
                else if (!PippiCardFolio.Echo(victim, "through_the_fire_and_flames", Self, wave))
                    VfxCmd.PlayOnCreatureCenter(victim, "vfx/pippi_stream_hit");
            }
            await CreatureCmd.SetCurrentHp(victim, Math.Max(0, victim.CurrentHp - loss));
        }
        if (count > 0 && Live && Combat.HittableEnemies.Count > 0) await At(128);
    }

    private async Task ResolveSong(PlayerChoiceContext ctx, CardPlay play, BeatmapCard card)
    {
        if (!Live) return;
        if (!Light && card is SetlistCard chart && await PlayNormalChart(ctx, play, chart)) return;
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
                if (Live) await Recover(c => Ancients.RankedGifts.Chart(c));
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
                if (changed) await Top(ctx,card,PileType.Discard,c => Ancients.RankedGifts.Chart(c));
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
                if (!await SpendBpm(ctx,card,30,play)) break;
                await Block();
                await Burn(ctx,card,count:V("ExhaustCount"));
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
                if (await SpendCombo(ctx,45,play)) await Hit(ctx,play,Damage(),2);
                break;
            case AFoolMoonNight:
                await Hit(ctx,play,Damage(),3);
                break;
            case CantDefeatAirman:
                await Hit(ctx,play,Damage(),2);
                if (play.IsLastInSeries && target is { IsAlive:true } && card.Pile?.Type == PileType.Play &&
                    play.ResultPile == PileType.Discard && Live)
                    await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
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
                if (await SpendBpm(ctx,card,35,play))
                    await Auto(ctx,play,discard.Cards.LastOrDefault(c => c.Type == CardType.Attack));
                break;
            case HeatAbnormal:
                _heat++;
                await Tempo(ctx,card,Amount<BpmPower>());
                break;
            case MyLove:
                await CreatureCmd.GainBlock(Self,V("Block") + _turnChanges * V("PerChange"),ValueProp.Move,play);
                break;
            case EverythingWillFreeze:
                await Block();
                foreach (var c in Hand.ToArray()) c.GiveSingleTurnRetain();
                break;
            case TrueDjMag:
                var guest = discard.Cards.LastOrDefault(Ancients.RankedGifts.Chart);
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
                await Hit(ctx,play,Damage(),AscentHits(Amount<BpmPower>()));
                break;
            case BassdropFreaks:
                if (await SpendCombo(ctx,50,play)) await Hit(ctx,play,Damage(),V("Hits"));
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
                await Hit(ctx,play,Damage(),Mmmmmmm.RandomHits);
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
                break;
            case Tsukinami:
                ChangeStance(PippiStance.Wrath);
                break;
            case CapriccioInBlue blue:
            {
                if (play.IsFirstInSeries && !CanPay(player, blue.TotalBpmCost)) break;
                int price = V("Bpm");
                // Replays repeat the earned Dexterity, never the payment triggers.
                int steps = play.IsFirstInSeries ? V("Payments") : PaymentsFor(play).BpmPaid / price;
                for (int i = 0; i < steps && Live; i++)
                {
                    if (play.IsFirstInSeries && !await SpendBpm(ctx, card, price, play)) break;
                    if (Live) await PowerCmd.Apply<CapriccioInBluePower>(ctx, Self, V("TempDex"), Self, card);
                }
                break;
            }
            case YomiYori:
                if (!await SpendCombo(ctx,100,play)) return;
                using (PippiSignatureAttack.Begin(Self,SignatureAttack.Yomi,"vfx/vfx_big_slash_impact",[target!]))
                    await Hit(ctx,play,Damage(),2);
                break;
            case ThroughTheFireAndFlames:
                await BurnLibrary(ctx,play,V("HpLoss"));
                break;
            case OperationZenithfall zenithfall:
                await Hit(ctx,play,Damage(),Light ? ResolvedZenithfallHits(zenithfall) : 3 + Changes);
                break;
            case YuuakuNoInori:
                await PowerCmd.Apply<PrayerPower>(ctx,Self,1,Self,card);
                break;
            default: throw new InvalidOperationException(card.Id.Entry);
        }
    }
}
