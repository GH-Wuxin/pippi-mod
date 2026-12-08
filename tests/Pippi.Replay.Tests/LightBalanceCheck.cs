using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private static string Tips(IEnumerable<IHoverTip> tips)=>string.Join(" ",tips.OfType<HoverTip>().Select(t=>t.Description));
        private async Task ManualBalance(CardModel card)
        {
            var target=card.TargetType==TargetType.AnyEnemy?Enemy:null;
            if(!card.TryManualPlay(target))throw new InvalidOperationException("Cannot play "+card.Id);
            await WaitFor(()=>Plays(card)>0&&card.Pile?.Type is not(PileType.Hand or PileType.Play)&&RunManager.Instance.ActionExecutor.CurrentlyRunningAction==null,"finish "+card.Id);
        }
        private async Task AdvanceBalance()
        {
            var turn=State.TurnNumber;
            PlayerCmd.EndTurn(player,canBackOut:false);
            await WaitFor(()=>State.TurnNumber>turn&&State.Phase==PlayerTurnPhase.Play,"next balance turn");
        }
        private async Task VerifyApproach(bool light)
        {
            var card = (WaitForApproach)await Add<WaitForApproach>();
            int unit = light ? 16 : 40, upgraded = light ? 22 : 60;
            int Damage() => card.DynamicVars.Damage.IntValue;
            Check("Approach base", Damage(), unit);
            for (int i = 0; i < 20; i++) await card.AfterFlush(_context, player, [], [card]);
            Check("No retention cap", Damage(), 21 * unit);
            CardCmd.Upgrade(card);
            Check("Upgrade recomputes all retained turns", Damage(), 21 * upgraded);
            await CardPileCmd.Add(card, PileType.Discard);
            Check("Discard keeps charge", Damage(), 21 * upgraded);
            await CardPileCmd.Add(card, PileType.Hand);
            card.DowngradeInternal();
            Check("Downgrade retains charge", Damage(), 21 * unit);
            var foe = Enemy;
            int weak = foe.GetPowerAmount<WeakPower>(), vuln = foe.GetPowerAmount<VulnerablePower>();
            await Play(card, extra: 1);
            Check("Replay finishes before reset", Plays(card), 2);
            Check("Playing resets damage", Damage(), unit);
            Check("No Weak", foe.GetPowerAmount<WeakPower>(), weak);
            Check("No Vulnerable", foe.GetPowerAmount<VulnerablePower>(), vuln);
        }

        internal async Task VerifyBalance(bool light,bool english)
        {
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"initial turn");
            await CreatureCmd.SetMaxHp(Owner,2000);await CreatureCmd.Heal(Owner,2000);
            foreach(var e in Combat.Enemies){await CreatureCmd.SetMaxHp(e,9000);await CreatureCmd.Heal(e,9000);}
            await EmptyHand();
            var bpm=Owner.GetPower<BpmPower>()!;
            var combo=Owner.GetPower<ComboPower>()!;
            var fight=AccessTools.Method(typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Character.PippiFight"),"For").Invoke(null,[Owner])!;
            void SetCombo(int value)=>AccessTools.Property(fight.GetType(),"Combo").SetValue(fight,value);
            Task SetBpm(int amount)=>PowerCmd.ModifyAmount(_context,bpm,amount-Bpm,Owner,null);
            void Contains(string label,string text,string term){
                if(!text.Contains(term))ReportLine("ACTUAL "+label+" "+text);
                Check(label,text.Contains(term)?1:0,1);
            }
            Check("Language",ModelDb.Card<StrikePippi>().Title.Contains("打击")?1:0,english?0:1);
            if(light)VerifyLightCatalog(textOnly:true);
            if(light){
                foreach(string id in "F2 MAP_PACK PREVIEW BAN_ONE RATE_CHANGE CUT_VER QUALIFIED AUTO FC_WAGER HIGH_SCORE PRACTICE_TAIL FAVORITES RECYCLE TEST_PLAY M4M".Split(' ')){
                    var loc=new LocString("events","PIPPI_ROOM_"+id+".RULES.LIGHT");
                    if(id=="CUT_VER")loc.Add("Turns",3);
                    if(id=="AUTO")loc.Add("Energy",1);
                    string value=loc.GetFormattedText();
                    Check("Event "+id,loc.Exists()&&value.Length>5&&!value.Contains('{')?1:0,1);
                }
                foreach(string id in "CATCHER_PLATTER FIRST_PICK BIG_NOTE FRESH_BOX SCORE_SWAP CHORD RETRY_RELIC HYPERDASH".Split(' ')){
                    string key="PIPPI-"+id+".description";
                    string shown=new LocString("relics",key).GetFormattedText();
                    Check("Light relic routing "+id,shown==new LocString("relics",key+".light").GetFormattedText()?1:0,1);
                }
                foreach(string key in "PROMPT OPTION.MAP_LARGE OPTION.MAP_SMALL OPTION.DIM_100 OPTION.DIM_0".Split(' ')){
                    var loc=new LocString("events","PIPPI_ROOM_SETTINGS."+key+".LIGHT");
                    Check("Settings "+key,loc.Exists()&&loc.GetFormattedText().Length>3?1:0,1);
                }
            }
            Check("Mode-specific starting BPM",Bpm,light?140:150);
            await VerifyApproach(light);
            await EmptyHand();
            foreach(bool up in new[]{false,true}){
                var miss=await Add<Miss>(upgrade:up);
                Check("miss keyword "+up,miss.Keywords.Contains(CardKeyword.Exhaust)?1:0,light&&!up?1:0);
                var fuel=await Add<StrikePippi>();
                choices.Preferred=fuel;
                await ManualBalance(miss);
                Check("miss consumes another card",fuel.Pile?.Type==PileType.Exhaust?1:0,1);
                Check("miss destination "+up,miss.Pile?.Type==(light&&!up?PileType.Exhaust:PileType.Discard)?1:0,1);
                if(up&&light){
                    miss.DowngradeInternal();
                    Check("miss regains Exhaust on downgrade",miss.Keywords.Contains(CardKeyword.Exhaust)?1:0,1);
                }
                await EmptyHand();
                var love=await Add<MyLove>(upgrade:up);
                int dex=Owner.GetPowerAmount<DexterityPower>();
                await PowerCmd.Apply<DexterityPower>(_context,Owner,5-dex,Owner,null);
                int block=Owner.Block;
                int expected=light?(up?56:40):(1+5)*love.DynamicVars["Times"].IntValue;
                await Play(love);
                Check("My Love actual block at five Dexterity "+up,Owner.Block-block,expected);
                var touch=await Add<TouchDeviceMod>(upgrade:up);
                Check("Touch hit damage "+up,touch.DynamicVars.Damage.IntValue,light?(up?12:10):(up?50:40));
                Check("Touch taps "+up,touch.DynamicVars["Taps"].IntValue,light?4:(up?4:3));
                int index=CombatManager.Instance.History.Entries.Count();
                await Play(touch);
                Check("Actual Touch hit count "+up,CombatManager.Instance.History.Entries.Skip(index).OfType<DamageReceivedEntry>().Count(e=>e.Dealer==Owner),light?4:(up?4:3));
                await EmptyHand();
            }
            if(!light){
                Contains("Classic Combo tier",Tips(combo.HoverTips),"200");
                Contains("Classic BPM cap",ModelDb.Power<BpmPower>().Description.GetFormattedText(),"600");
                await VerifyCardUpdate(false);
                return;
            }
            var marked=await Add<Miss>();
            var marks=AccessTools.TypeByName("Pippi.PippiCode.Progression.Events.EventCardMarks");
            AccessTools.Method(marks,"MarkScore").Invoke(null,[marked,1,true]);
            CardCmd.Upgrade(marked);
            Check("best pp Exhaust survives upgrading miss",marked.Keywords.Contains(CardKeyword.Exhaust)?1:0,1);
            Check("best pp keeps its surcharge",marked.EnergyCost.GetWithModifiers(CostModifiers.None),1);
            choices.Preferred=await Add<StrikePippi>();
            var secondFuel=await Add<DefendPippi>();
            await PlayerCmd.GainEnergy(5,player);
            await ManualBalance(marked);
            Check("best pp miss actually exhausts",marked.Pile?.Type==PileType.Exhaust?1:0,1);
            Check("best pp replay consumes second fuel",secondFuel.Pile?.Type==PileType.Exhaust?1:0,1);
            await EmptyHand();
            foreach(var t in new[]{Tips(bpm.HoverTips),Tips(combo.HoverTips)})ReportLine("TIP "+t);
            Contains("Live Combo refund tier",Tips(combo.HoverTips),"250");
            Contains("Combo damage detail",Tips(combo.HoverTips),"20%");
            Contains("BPM milestone detail",Tips(bpm.HoverTips),"60");
            Contains("Standalone BPM includes cap",ModelDb.Power<BpmPower>().Description.GetFormattedText(),"400");
            Contains("Standalone Combo includes loss",ModelDb.Power<ComboPower>().Description.GetFormattedText(),"25%");
            var score=await Add<ScoreV2Mod>();
            Check("Score V2 is a skill",score.Type==CardType.Skill?1:0,1);
            Check("Score V2 starts Ethereal",score.Keywords.Contains(CardKeyword.Ethereal)?1:0,1);
            var reset=await Add<WaitForApproach>();
            Contains("Approach reset",reset.GetDescriptionForPile(PileType.Hand,Enemy),english?"Reset":"重置");
            var blue=await Add<BlueZenith>();
            Contains("Blue Zenith threshold",blue.GetDescriptionForPile(PileType.Hand,null),"1000");
            await EmptyHand();
            for(int i=0;i<28;i++)await Add<DefendPippi>(PileType.Draw);
            await AdvanceBalance();await EmptyHand();
            await SetBpm(199);SetCombo(249);
            await PlayerCmd.SetEnergy(3,player);
            await ManualBalance(await Add<Combo>());
            Check("249 does not refund",State.Energy,3);
            SetCombo(250);
            await ManualBalance(await Add<Combo>());
            Check("250 refunds on a zero-cost manual attack",State.Energy,4);
            await ManualBalance(await Add<Combo>());
            Check("Only one refund",State.Energy,4);
            await EmptyHand();
            await Play<KeySequence>(upgrade:true);
            for(int reverse=0;reverse<2;reverse++){
                await AdvanceBalance();await EmptyHand();
                await SetBpm(300);SetCombo(200);
                var cheap=await Add<Combo>(upgrade:true);
                var speed=await Add<SpeedChange>(upgrade:true);
                var high=await Add<HighAr>(upgrade:true);
                await Add<DefendPippi>();await Add<DefendPippi>();
                await PlayerCmd.SetEnergy(3,player);
                await ManualBalance(reverse==0?cheap:high);
                Check("One Combo draw and no extra 300 BPM draw",State.Hand.Cards.Count,5);
                Contains("Pending high discount highlighted",Tips(bpm.HoverTips),"▶");
                Check("Speed Change is free",speed.EnergyCost.GetWithModifiers(CostModifiers.All),0);
                await ManualBalance(speed);
                Check("BPM charged after +60",Bpm,330);
                Check("Pending discount cleared",Tips(bpm.HoverTips).Contains("▶")?1:0,0);
                await ManualBalance(reverse==0?high:cheap);
                Check("Actual three-card energy reverse="+reverse,State.Energy,reverse==0?4:3);
                Check("Actual three-card hand reverse="+reverse,State.Hand.Cards.Count,5);
                Check("Actual three-card Combo",ComboAmount,290);
            }
            await RelicCmd.Obtain<TabletStylus>(player);
            await RelicCmd.Obtain<Headphones>(player);
            Contains("Stylus uses actual interval",Tips(bpm.HoverTips),"50");
            Contains("Headphone low discount cost",Tips(bpm.HoverTips),"10");
            Contains("Headphone high discount cost",Tips(bpm.HoverTips),"25");
            await RelicCmd.Obtain<Lazer>(player);
            Contains("Lazer detail",Tips(combo.HoverTips),english?"Halve":"减半");
            await EmptyHand();
            var held=await Add<WaitForApproach>(upgrade:true);
            foreach(int expected in new[]{44,66,88}){
                await AdvanceBalance();
                Check("Real retained turn damage",held.DynamicVars.Damage.IntValue,expected);
                var ring=(Node2D)AccessTools.Method(typeof(WaitForApproach),"StartApproach").Invoke(held,[Enemy])!;
                Check("Ring charge",ring.Get("charge").AsInt32(),expected/22-1);
                Check("Ring threshold",ring.Get("threshold").AsInt32(),3);
                ring.QueueFree();
            }
            await CardPileCmd.Add(held,PileType.Discard);
            Check("Real discard retains charge",held.DynamicVars.Damage.IntValue,88);
            await RelicCmd.Obtain<Peppy>(player);
            Contains("peppy removes injury loss",Tips(combo.HoverTips),english?"does not cost":"不损失");
            Contains("peppy removes BPM cost",Tips(bpm.HoverTips),english?"Lose 0 BPM":"扣0 BPM");
            await PowerCmd.Apply<FullComboPower>(_context,Owner,1,Owner,null);
            Contains("FC shows fixed multiplier",Tips(combo.HoverTips),"50%");
            await VerifyCardUpdate(true);
            await VerifyStartGift();
        }
        private async Task VerifyCardUpdate(bool light)
        {
            await EmptyHand();
            var saved = await Add<SaveMe>();
            Check("Delete appears on the card", saved.Keywords.Contains(PippiCard.Delete) ? 1 : 0, 1);
            Check("Delete has no printed Exhaust", saved.Keywords.Contains(CardKeyword.Exhaust) ? 1 : 0, 0);
            await Play(saved);
            Check("Delete goes to the exhaust pile", saved.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
            await EmptyHand();

            // Put enough attacks above all other cards to cover the initial draw
            // and one independent Hard Rock follow-up per resolution.
            for (int i = 0; i < 12; i++)
            {
                var strike = await Add<StrikePippi>(PileType.Draw);
                await CardPileCmd.Add(strike, PileType.Draw, CardPilePosition.Top);
            }
            var rock = await Add<HardRockMod>();
            var song = await Add<FuriosoMelodia>();
            choices.Preferred = rock;
            await PlayerCmd.SetEnergy(10, player);
            int strikes = CombatManager.Instance.History.CardPlaysStarted.Count(e => e.CardPlay.Card is StrikePippi);
            await ManualBalance(song);
            Check("Furioso repeats Hard Rock", Plays(rock), light ? 2 : 3);
            Check("Each Hard Rock can launch a nested attack",
                CombatManager.Instance.History.CardPlaysStarted.Count(e => e.CardPlay.Card is StrikePippi) - strikes,
                light ? 2 : 3);
            await EmptyHand();

            await Play<SeeYouNextTime>(extra: 1);
            Check("Both healing plays stack", light ? Owner.GetPowerAmount<RegenPower>() : Owner.GetPowerAmount<SeeYouNextTimePower>(), light ? 12 : 16);
            var nc = await Add<NightcoreMod>(upgrade: true);
            Check("Nightcore is a skill", nc.Type == CardType.Skill ? 1 : 0, 1);
            Check("Nightcore+ keeps Exhaust only in Light", nc.Keywords.Contains(CardKeyword.Exhaust) ? 1 : 0, light ? 1 : 0);
            Owner.GetPower<BpmPower>()!.SetAmount(210);
            await PlayerCmd.SetEnergy(3, player);
            await Play(nc);
            Check("Nightcore doubles remaining energy", State.Energy, 6);
            Check("Nightcore respects the BPM cap", Bpm, light ? 400 : 420);

            await EmptyHand();
            var fodder = await Add<DefendPippi>();
            await Play<ScoreV2Mod>(extra: 1);
            Check("Score V2 exhausts the hand", fodder.Pile?.Type == PileType.Exhaust ? 1 : 0, 1);
            Check("Score V2 banks both extra turns", Owner.GetPowerAmount<ScoreV2Power>(), 2);
        }

        private async Task VerifyStartGift()
        {
            await CreatureCmd.Kill(Combat.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"close first combat");
            await RelicCmd.Obtain<BanchoStart>(player);
            await RunManager.Instance.EnterRoomDebug(RoomType.Boss,MapPointType.Boss,ModelDb.Encounter<PpyEncounter>().ToMutable(),false);
            await WaitFor(()=>player.Creature.CombatState?.Encounter is PpyEncounter&&State.Phase==PlayerTurnPhase.Play,"Bancho start");
            Check("!mp start gives four extra energy",State.Energy,7);
            await EmptyHand();
            for(int i=0;i<8;i++)await Add<DefendPippi>(PileType.Draw);
            for(int i=0;i<5;i++){
                int hand=State.Hand.Cards.Count;
                await ManualBalance(await Add<DefendPippi>());
                Check("!mp start draw "+(i+1),State.Hand.Cards.Count-hand,i<4?1:0);
            }
            await AdvanceBalance();
            Check("!mp start ends after turn one",State.Energy,3);
        }
    }
}
