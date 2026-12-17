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
using Pippi.PippiCode.Relics;
using MegaCrit.Sts2.Core.Hooks;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    internal void Moved(CardModel card, PileType old)
    {
        if (card.Pile?.Type == PileType.Exhaust && old == PileType.Hand) _handExhaust.Add(card);
        if (old == PileType.Hand && _ange.Remove(card)) card.InvokeEnergyCostChanged();
        if (old == PileType.Play) _auto.Remove(card);
    }

    internal async Task Exhausted(PlayerChoiceContext ctx, CardModel card)
    {
        bool fromHand = _handExhaust.Remove(card);
        if (!Live) return;
        if (Light)
        {
            int pp = Amount<ExhaustPpPower>();
            if (pp > 0) Fight.AddPowerPp(PowerStyle.BpFifty,pp);
            await BonusBlock(Amount<EmberGuardPower>());
            if (Amount<ComposePower>() is > 0 and var gain)
            {
                await Tempo(ctx,card,gain);
                await ComboGain(ctx,card,gain);
            }
        }
        var discard = Pile(PileType.Discard);
        foreach (var uta in discard.Cards.OfType<Uta>().ToArray())
            if (uta.Pile == discard)
            {
                await CardPileCmd.Add(uta,PileType.Hand);
                if (uta.Pile?.Type == PileType.Hand) PippiCardFolio.Echo(Self,"uta");
            }
        if (!fromHand || !Light) return;
        foreach (var kiai in Pile(PileType.Exhaust).Cards.OfType<KiaiTime>().ToArray())
        {
            if (card == kiai || !Live || !Combat.HittableEnemies.Any()) continue;
            var target = player.RunState.Rng.CombatTargets.NextItem(Combat.HittableEnemies);
            if (target == null) continue;
            PippiCardFolio.Echo(target,"kiai_time",Self);
            await CreatureCmd.Damage(ctx,target,kiai.DynamicVars["Echo"].IntValue,ValueProp.Unpowered,Self);
        }
    }

    private async Task DrawOtherSong(PlayerChoiceContext ctx, CardModel played)
    {
        // Targeted draw: never move a card to the top (including when the hand is full
        // or drawing is blocked), and never reshuffle while searching for a match.
        var card = Pile(PileType.Draw).Cards.FirstOrDefault(c => c is BeatmapCard && c.GetType() != played.GetType());
        if (card == null || Hand.Count >= Ancients.LightHandLimit.For(player)) return;
        if (!Hook.ShouldDraw(Combat, player, false, out var blocker))
        {
            if (blocker != null) await Hook.AfterPreventingDraw(Combat, blocker);
            return;
        }
        if (Peppy.Active(player)) player.GetRelic<Peppy>()?.Flash();
        else player.GetRelic<OsuStable>()?.Flash();
        // Preserve draw history and draw-triggered powers, just like CardPileCmd.Draw.
        if (!(await CardPileCmd.Add(card, PileType.Hand)).success || card.Pile?.Type != PileType.Hand) return;
        CombatManager.Instance.History.CardDrawn(Combat, card, false);
        await Hook.AfterCardDrawn(Combat, ctx, card, false);
        card.InvokeDrawn();
    }

    internal async Task EndPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!Light || !Live) return;
        if (Info(play).DrawOtherSong) await DrawOtherSong(ctx, play.Card);
        if (play.Card.Type != CardType.Attack || !Live) return;
        if (_redirected.Remove(play.Card))
        {
            PippiCardFolio.Echo(Self,"muscle_memory");
            await BonusBlock(5*Self.Powers.OfType<MuscleTopPower>().Count(p=>p.Amount>1));
        }
        if (!Info(play).Sequence || Amount<SwapCostPower>() is not (> 0 and var draw)) return;
        await CardPileCmd.Draw(ctx,draw,player);
        if (Hand.Count(c=>!c.EnergyCost.CostsX) < 2) return;
        var prefs = new CardSelectorPrefs(new LocString("cards","PIPPI-V7_SWAP.selectionScreenPrompt"),2)
            { Cancelable = true };
        var chosen = (await CardSelectCmd.FromHand(ctx,player,prefs,c => !c.EnergyCost.CostsX,
            Self.GetPower<SwapCostPower>()!)).ToList();
        if (chosen.Count != 2 || chosen.Any(c=>c.Pile?.Type!=PileType.Hand)) return;
        int a=chosen[0].EnergyCost.GetWithModifiers(CostModifiers.All);
        int b=chosen[1].EnergyCost.GetWithModifiers(CostModifiers.All);
        if (a<0 || b<0) return;
        chosen[0].EnergyCost.SetThisTurn(b);
        chosen[1].EnergyCost.SetThisTurn(a);
        foreach (var c in chosen) PippiPowerDisplay.CostRework(c);
    }

    internal CardLocation Redirect(CardModel card, bool autoPlay, CardLocation location)
    {
        _redirected.Remove(card);
        if (autoPlay) _auto.Add(card); else _auto.Remove(card);
        if (card.Type != CardType.Attack || location.pileType != PileType.Discard ||
            location.player != player) return location;
        if (!autoPlay || !Self.HasPower<MuscleTopPower>())
            return Magnet(card) ? new CardLocation(player, PileType.Hand, CardPilePosition.Bottom) : location;
        _redirected.Add(card);
        return new CardLocation(player,PileType.Draw,CardPilePosition.Top);
    }
    internal int Replays(CardModel card) => card.Type == CardType.Attack
        ? _doubleTime + (BigBeat(card) ? 1 : 0) + (_auto.Contains(card) ? Amount<AutoEchoPower>() : 0) : 0;
    internal void Attacking(AttackCommand attack)
    {
        if (attack.CardPlay is { } play && play.Player == player)
            Info(play).Attack = attack;
    }
    internal int AdditionalHits(AttackCommand attack)
    {
        if (attack.CardPlay is not { } play || play.Player != player) return 0;
        var note = Info(play);
        int count = note.ExtraHits;
        note.ExtraHits = 0;
        return count;
    }
    internal decimal HitDelta(Creature? dealer, Creature? target, CardPlay? play, ValueProp props)
    {
        if (!props.IsPoweredAttack()) return 0;
        if (dealer == Self && play != null && play.Player==player && Amount<CrescendoPower>() is >0 and var step)
        {
            var note = Info(play);
            return step * (note.CompletedHits + (note.Attack?.Results.Count() ?? 0));
        }
        if (target==Self && dealer is { Side:CombatSide.Enemy } && !_attacked.Contains(dealer))
            return -Amount<FirstBeatPower>();
        return 0;
    }

    // One entry per enemy actually hit, not per attack animation. Do not count
    // reflected damage or procs; only attack commands and Overaim's fixed splash.
    private async Task RegisterAttackHits(PlayerChoiceContext ctx, CardPlay play, int count)
    {
        if (count <= 0 || play.Card.Type != CardType.Attack) return;
        Info(play).TargetHits += count;
        if (player.GetRelic<Mouse>() is { IsMelted: false } mouse)
            await ComboGain(ctx, play.Card, mouse.CountHits(count));
    }

    internal async Task Attacked(PlayerChoiceContext ctx, AttackCommand attack)
    {
        if (!Live) return;
        if (attack.Attacker == Self && attack.CardPlay is { } play && play.Player == player)
        {
            var note = Info(play);
            note.CompletedHits += attack.Results.Count();
            note.Attack = null;
            if (note.CompletedHits > 1) _multiple = true;
            if (!Light) return;
            var hits = attack.Results.SelectMany(x=>x).Where(x=>x.OriginalTarget.Side != Self.Side && x.TotalDamage>0).ToArray();
            await RegisterAttackHits(ctx, play, hits.Length);
            if (play.Card is AFoolMoonNight && hits.Length > 0)
                await ComboGain(ctx, play.Card, 5 * hits.Length);
            if (note.CompletedHits == attack.Results.Count() && hits.Length > 0)
                foreach (var other in Combat.HittableEnemies.ToArray())
                {
                    if (!hits.Any(hit=>hit.OriginalTarget!=other)) continue;
                    int pulse = other.Powers.OfType<MarginMarkPower>().Where(p=>p.Applier==Self).Sum(p=>p.Amount);
                    if (pulse>0 && other.IsHittable) await CreatureCmd.Damage(ctx,other,pulse,ValueProp.Unpowered,Self);
                }
            return;
        }
        if (!Light || attack.Attacker is not { Side: CombatSide.Enemy } enemy) return;
        var received = attack.Results.SelectMany(x=>x).Where(h=>h.Receiver==Self).ToArray();
        if (received.Length==0) return;
        _attacked.Add(enemy);
        if (!received.Any(h=>h.BlockedDamage>0) || received.Any(h=>h.UnblockedDamage>0)) return;
        _blocked=true;
        if (enemy.IsHittable && Amount<ParryInkPower>() is >0 and var damage)
        {
            PippiCardFolio.Echo(enemy,"pen_defense",Self);
            await CreatureCmd.Damage(ctx,enemy,damage,ValueProp.Unpowered,Self);
        }
        if (!_countering.Add(enemy)) return;
        try
        {
            int repeat=Amount<ParryPlayPower>();
            for (int i=0; i<repeat && Live; i++)
            {
                var last=Pile(PileType.Discard).Cards.LastOrDefault(c=>c.Type==CardType.Attack);
                if (last is null) break;
                await PartyReplay.Play(ctx,last,last.TargetType==TargetType.AnyEnemy && enemy.IsHittable ? enemy : null);
            }
        }
        finally { _countering.Remove(enemy); }
    }

    internal async Task TriggerHundred(PlayerChoiceContext ctx)
    {
        if (Amount<CrossHundredPower>() is >0 and var hit)
        {
            PippiCardFolio.Echo(Self,"number_one");
            await Pulse(ctx,hit);
        }
    }
    internal async Task Finish(PlayerChoiceContext ctx)
    {
        if (Light && Live && Fight.Combo >= 50)
        {
            RelicModel? shield = Peppy.Active(player) ? player.GetRelic<Peppy>() : player.GetRelic<Lazer>();
            if (shield is { IsMelted: false })
            {
                shield.Flash();
                await BonusBlock(Fight.Combo / 50);
            }
        }
        for (int i=0; i<_heat && Self.GetPower<BpmPower>() is { } bpm; i++)
        {
            int drain = Math.Max(0,bpm.Amount - Math.Max(bpm.Amount/2,Self.HasPower<FreedomDivePower>()?222:0));
            if (drain>0) await PowerCmd.ModifyAmount(ctx,bpm,-drain,Self,null);
        }
        _heat=0;
        int doubles=_doubleBlock;
        _doubleBlock=0;
        if (doubles>0) PippiCardFolio.Echo(Self,"salvage_combo");
        for (int i=0; i<doubles && Self.Block>0; i++) await BonusBlock(Self.Block);
        _extraHits = _doubleTime = 0;
        _doubleTimePlays.Clear();
    }
}
