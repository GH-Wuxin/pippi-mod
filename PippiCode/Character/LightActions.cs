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
    internal async Task Play(PlayerChoiceContext ctx, CardPlay play)
    {
        var card = (PippiCard)play.Card;
        var note = Info(play);
        await ResolveAlternation(ctx,play);
        int V(string key) => card.DynamicVars[key].IntValue;
        int Damage() => V("Damage");
        Task Block(int? amount = null) => CreatureCmd.GainBlock(Self,amount ?? V("Block"),ValueProp.Move,play);
        Task Draw(int n) => CardPileCmd.Draw(ctx,n,player);
        Task Buff<T>(int amount) where T : PowerModel => PowerCmd.Apply<T>(ctx,Self,amount,Self,card);
        int Retained() => Hand.Count(c => c != card && c.ShouldRetainThisTurn);
        var target = play.Target!;
        switch (card)
        {
            case Warmup:
                await Tempo(ctx,card,V("Bpm"));
                await Draw(1);
                break;
            case Miss:
                if (await Burn(ctx,card,discard:card.IsUpgraded) > 0) await Tempo(ctx,card,20);
                break;
            case PenLift:
                await Block();
                await Buff<VigorPower>(3);
                break;
            case CountIn:
                await Block();
                if (!Hand.Any(c => c != card)) break;
                var top = (await CardSelectCmd.FromHand(ctx,player,new CardSelectorPrefs(
                    new LocString("cards","PIPPI-V7_TOP.selectionScreenPrompt"),0,1){Cancelable=true},c=>c!=card,card)).FirstOrDefault();
                if (top?.Pile?.Type == PileType.Hand) await CardPileCmd.Add(top,PileType.Draw,CardPilePosition.Top);
                break;
            case NewCombo:
                if (note.FreeRepeat ? note.ComboPaid == 0 : Fight.Combo < 100) await ComboGain(ctx,card,V("Combo"));
                else if (await SpendCombo(ctx,50,play)) await Draw(V("Cards"));
                break;
            case Replay:
                await Block();
                await Recover(c => c.Type == CardType.Attack);
                break;
            case Stack:
                for (int i=0; i<(_blockedLast ? 4 : 3); i++) await Block();
                break;
            case Flow:
                await Block();
                if (note.AfterAttack) await Draw(1);
                break;
            case BonusPp:
                await Block();
                Fight.AddCardPp(V("Pp"));
                break;
            case LowAr:
                await Block();
                await PowerCmd.Apply<WeakPower>(ctx,target,1,Self,card);
                break;
            case DeleteBeatmap:
                if (!Hand.Any(c => c != card)) break;
                var toBurn = (await CardSelectCmd.FromHand(ctx,player,new CardSelectorPrefs(
                    CardSelectorPrefs.ExhaustSelectionPrompt,1),c=>c!=card,card)).FirstOrDefault();
                if (toBurn != null && (await CardCmd.Exhaust(ctx,toBurn))?.success == true)
                    await Draw(V(toBurn is BeatmapCard ? "More" : "Cards"));
                break;
            case TempoBrake:
                await Block();
                if (await SpendBpm(ctx,card,40,play)) await Block(V("Extra"));
                break;
            case HitWindow:
                await Draw(V("Cards"));
                await RetainOne(ctx,card);
                break;
            case GuideRing:
                await Block();
                await PowerCmd.Apply<VulnerablePower>(ctx,target,target.HasPower<WeakPower>() ? 2 : 1,Self,card);
                break;
            case Opener:
                await Hit(ctx,play,Damage());
                if (note.FirstAttack && Live) await Draw(1);
                break;
            case EndingSpike:
                await Hit(ctx,play,note.Sequence ? V("Finish") : Damage());
                break;
            case Jump:
                if (!await SpendCombo(ctx,Jump.LightComboCost,play)) return;
                await Hit(ctx,play,Damage());
                if (target.IsHittable)
                    await PippiAttackAccents.ApplyVulnerable(ctx,target,V("Vulnerable"),Self,card);
                break;
            case RepeatSlider:
                await Hit(ctx,play,Damage(),_multiple ? 3 : 2);
                break;
            case FarmPp:
                if (_changedThisTurn) Fight.AddFarmPp(V("Pp"));
                await Hit(ctx,play,Damage());
                break;
            case SnapStop:
                await Hit(ctx,play,Self.Block);
                if (target.IsAlive) await PowerCmd.Apply<WeakPower>(ctx,target,V("Weak"),Self,card);
                break;
            case Accelerando:
                await Hit(ctx,play,Damage());
                if (Live) await Tempo(ctx,card,V("Bpm"));
                break;
            case OffBeat:
                bool spread = target.HasPower<VulnerablePower>();
                await Hit(ctx,play,Damage());
                if (spread) await PowerCmd.Apply<WeakPower>(ctx,Combat.HittableEnemies.ToArray(),1,Self,card);
                else if (target.IsAlive) await PowerCmd.Apply<WeakPower>(ctx,target,1,Self,card);
                break;
            case FollowPoints:
                await Hit(ctx,play,Damage());
                if (Live) await Recover(c=>c.Type == CardType.Skill);
                break;
            case DoubleNote:
                await Hit(ctx,play,Damage(),2);
                if (Live) await ComboGain(ctx,card,30);
                break;
            case SliderTick:
                await Hit(ctx,play,Damage());
                if (Live && Pile(PileType.Draw).Cards.FirstOrDefault() is { Type: CardType.Attack } attack)
                    await Auto(ctx,play,attack);
                break;
            case HighAr:
                await Hit(ctx,play,Damage() + 8 * _bpmPayments);
                break;
            case KiaiTime:
                await Hit(ctx,play,Damage());
                break;
            case SpeedChange:
                await Tempo(ctx,card,40);
                if (_bpmPayments > 0) await Block();
                break;
            case PenDefense:
                await Block();
                await Buff<ParryInkPower>(V("Counter"));
                break;
            case BreakSection:
                await Block(V("Block") + 3 * Retained());
                break;
            case Bookmark:
                await PowerCmd.Apply<VulnerablePower>(ctx,target,V("Vulnerable"),Self,card);
                await PowerCmd.Apply<MarginMarkPower>(ctx,target,V("Hit"),Self,card);
                break;
            case Doubletap:
                await Block();
                await Buff<DoubletapPower>(1);
                break;
            case SongSelect:
                var preferred = Pile(PileType.Draw).Cards.OfType<BeatmapCard>().Where(c => c.GetType()!=_song).Take(2).ToList();
                foreach (var c in preferred.AsEnumerable().Reverse()) await CardPileCmd.Add(c,PileType.Draw,CardPilePosition.Top);
                await Draw(2);
                break;
            case SalvageCombo:
                await Block();
                _doubleBlock++;
                break;
            case SkipIntro:
                await Block();
                await Top(ctx,card,PileType.Draw,c=>c.Type==CardType.Attack);
                break;
            case HitThreeHundred:
                await Block();
                if (Fight.HealthLost > 0) await CreatureCmd.Heal(Self,3);
                break;
            case SightRead:
                await Block();
                await Top(ctx,card,PileType.Discard,c=>true);
                break;
            case PracticeLoop:
                var discard = Hand.Where(c=>c!=card && !c.ShouldRetainThisTurn).ToArray();
                if (discard.Length>0) await CardCmd.Discard(ctx,discard);
                await Draw(discard.Length+V("Cards"));
                break;
            case OffsetShift:
                if (!await SpendBpm(ctx,card,30,play)) return;
                await PowerCmd.Apply<WeakPower>(ctx,Combat.HittableEnemies.ToArray(),V("Weak"),Self,card);
                await PowerCmd.Apply<VulnerablePower>(ctx,Combat.HittableEnemies.ToArray(),V("Weak"),Self,card);
                break;
            case ScorePush:
                int groups = (note.FreeRepeat ? note.ComboPaid : Fight.Combo)/50;
                if (await SpendCombo(ctx,groups*50,play)) await Tempo(ctx,card,V("Bpm")*groups);
                break;
            case MapEditor:
                await Block();
                if (await Recover(c => c is BeatmapCard) is { } edited)
                {
                    if (edited.IsUpgradable) CardCmd.Upgrade(edited);
                    if (card.IsUpgraded && !edited.Keywords.Contains(CardKeyword.Retain)) edited.AddKeyword(CardKeyword.Retain);
                    PippiCardFolio.Echo(Self,"map_editor");
                }
                break;
            case FingerSwitch:
                await Hit(ctx,play,Damage(),note.Sequence ? 4 : 2);
                break;
            case SideToSide:
                var ends = PippiFight.EnemiesFromLeft(Combat).Where(e=>e.IsHittable).ToArray();
                if (ends.Length == 0) break;
                var left=ends[0]; var right=ends[^1];
                if (left == right) { await Hit(ctx,play,Damage(),2,left); break; }
                bool weakL=left.HasPower<WeakPower>(), weakR=right.HasPower<WeakPower>();
                await Hit(ctx,play,Damage(),1,left);
                await Hit(ctx,play,Damage(),1,right);
                if (weakL && right.IsAlive) await PowerCmd.Apply<WeakPower>(ctx,right,1,Self,card);
                if (weakR && left.IsAlive) await PowerCmd.Apply<WeakPower>(ctx,left,1,Self,card);
                break;
            case AimLock:
                await Hit(ctx,play,Damage());
                if (note.Previous!=null && note.Previous!=target && Live) await Draw(2);
                break;
            case MapBounty:
                await Hit(ctx,play,Damage());
                break;
            case CrossScreen:
                await Hit(ctx,play,Damage());
                _extraHits++;
                break;
            case Reupload:
                await Hit(ctx,play,Damage(),1+Pile(PileType.Exhaust).Cards.Count);
                break;
            case SliderTail:
                int held=Retained();
                await Hit(ctx,play,Damage());
                if (held>0 && Live) await Block(4*held);
                break;
            case FullScreenJump:
                await Hit(ctx,play,Damage(),Fight.Combo >= 200 ? 3 : 2);
                break;
            case ComboX2:
                await Hit(ctx,play,Damage());
                if (Live) await ComboGain(ctx,card,Math.Max(_comboPaid,Fight.ComboSpent-_comboBase));
                break;
            case Overaim:
                var neighbor = PippiFight.EnemiesFromLeft(Combat).SkipWhile(e=>e!=target).Skip(1).FirstOrDefault(e=>e.IsHittable);
                await Hit(ctx,play,Damage());
                if (neighbor?.IsHittable == true)
                {
                    var splash = await CreatureCmd.Damage(ctx,neighbor,16,ValueProp.Unpowered,Self,card,play);
                    if (splash.Any(hit => hit.OriginalTarget == neighbor && hit.TotalDamage > 0))
                        await RegisterAttackHits(ctx, play, 1);
                }
                else if (Live) await CreatureCmd.Damage(ctx,Self,4,ValueProp.Unblockable|ValueProp.Unpowered,card,play);
                break;
            case ChordSnap:
                await Hit(ctx,play,Damage(),2+target.Powers.Where(p=>p.TypeForCurrentAmount==PowerType.Debuff).Select(p=>p.Id).Distinct().Count());
                break;
            case BoxSelect:
                int burned = await Burn(ctx,card,many:true);
                if (burned>0)
                {
                    PippiCardFolio.Echo(Self,"box_select",value:burned);
                    await Block(burned*V("Block"));
                    await ComboGain(ctx,card,20*burned);
                }
                break;
            case EzPower:
                var found = await Choose(ctx,card,CardPile.GetCards(player,PileType.Draw,PileType.Discard,PileType.Exhaust));
                if (found!=null) await CardPileCmd.Add(found,PileType.Hand);
                break;
            case DoubleTimeMod:
                await Tempo(ctx,card,60);
                if (card.IsUpgraded) _doubleTime++;
                else _extraHits++;
                break;
            case CinemaMod:
                await Block();
                await Buff<BlurPower>(3);
                break;
            case BurningHeart: await Buff<EmberGuardPower>(V("Guard")); break;
            case BpFifty: await Buff<ExhaustPpPower>(V("Pp")); break;
            case Burst: await Buff<CrescendoPower>(V("Step")); break;
            case SlashAlt: await Buff<AltDrawPower>(V("Cards")); break;
            case ComboBreak: await Buff<BreakGuardPower>(V("Guard")); break;
            case SpunOutMod: await Buff<SpinWavePower>(V("Hit")); break;
            case HitSound: await Buff<HitGuardPower>(V("Guard")); break;
            case MuscleMemory: await Buff<MuscleTopPower>(card.IsUpgraded ? 2 : 1); break;
            case BackhandFlick: await Buff<ParryPlayPower>(1); break;
            case AutopilotMod: await Buff<AutoEchoPower>(1); break;
            case PpRework: await Buff<SwapCostPower>(V("Cards")); break;
            case Composure:
                Fight.AddPowerPp(PowerStyle.Composure,15);
                await Buff<ComposePower>(V("Bpm"));
                break;
            case NumberOne: await Buff<CrossHundredPower>(V("Hit")); break;
            case SeeYouNextTime:
                await Buff<RegenPower>(V("Recovery"));
                if (Self.IsAlive) await CreatureCmd.SetCurrentHp(Self,1);
                break;
            case RestSlider: await Buff<SliderEncorePower>(1); break;
            case HalfTimeMod: await Buff<FirstBeatPower>(V("Reduction")); break;
            default: throw new InvalidOperationException(card.Id.Entry);
        }
    }
}
