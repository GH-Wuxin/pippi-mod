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
            var card=(WaitForApproach)await Add<WaitForApproach>();
            int Damage()=>card.DynamicVars.Damage.IntValue;
            Task Hold()=>card.AfterAutoPostPlayPhaseEntered(_context,player);
            Check("Approach starting damage",Damage(),light?16:40);
            await Hold();
            Check("One hold",Damage(),light?24:80);
            CardCmd.Upgrade(card);
            Check("Upgrade while held recalculates first charge",Damage(),light?32:120);
            await Hold();
            Check("Upgraded second charge",Damage(),light?44:180);
            await Hold();await Hold();
            Check("Upgraded cap",Damage(),light?44:240);
            Check("Upgrade preview has no unresolved braces",card.GetDescriptionForPile(PileType.Hand,Enemy).Contains('{')?1:0,0);
            await CardPileCmd.Add(card,PileType.Discard);
            Check("Leaving hand clears all charge",Damage(),light?20:60);
            await CardPileCmd.Add(card,PileType.Hand);
            card.DowngradeInternal();
            Check("Downgraded base",Damage(),light?16:40);
            await Hold();await Hold();
            Check("Two holds before upgrade",Damage(),light?32:120);
            CardCmd.Upgrade(card);
            Check("Two holds after upgrade",Damage(),light?44:180);
            card.DowngradeInternal();
            Check("Downgrade restores two holds",Damage(),light?32:120);
            await Hold();await Hold();
            Check("Base cap",Damage(),light?40:160);
            CardCmd.Upgrade(card);
            Check("Upgrade at full charge",Damage(),light?44:240);
            var foe=Enemy;
            if(foe.HasPower<ArtifactPower>())await PowerCmd.Remove<ArtifactPower>(foe);
            int weak=foe.GetPowerAmount<WeakPower>(),vul=foe.GetPowerAmount<VulnerablePower>();
            await Play(card);
            Check("Full hit gives Weak",foe.GetPowerAmount<WeakPower>()-weak,1);
            Check("Full hit gives Vulnerable",foe.GetPowerAmount<VulnerablePower>()-vul,1);
            Check("Attack clears charge on resolution",Damage(),light?20:60);
            if(!light)return;
            var early=(WaitForApproach)await Add<WaitForApproach>(upgrade:true);
            await early.AfterAutoPostPlayPhaseEntered(_context,player);
            weak=foe.GetPowerAmount<WeakPower>();
            await Play(early);
            Check("One turn is not full",foe.GetPowerAmount<WeakPower>(),weak);
            var exact=(WaitForApproach)await Add<WaitForApproach>(upgrade:true);
            for(int i=0;i<2;i++)await exact.AfterAutoPostPlayPhaseEntered(_context,player);
            await Play(exact);
            Check("Two-turn upgraded attack applies Weak",foe.GetPowerAmount<WeakPower>()-weak,1);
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
            Contains("ScoreV2 live projection",Tips(score.HoverTips),"pp");
            var reset=await Add<WaitForApproach>();
            Contains("Approach reset detail",Tips(reset.HoverTips),english?"resets":"重置");
            var blue=await Add<BlueZenith>();
            Contains("Blue Zenith claim detail",Tips(blue.HoverTips),english?"once":"一次");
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
            foreach(int expected in new[]{32,44,44}){
                await AdvanceBalance();
                Check("Real retained turn damage",held.DynamicVars.Damage.IntValue,expected);
                var ring=(Node2D)AccessTools.Method(typeof(WaitForApproach),"StartApproach").Invoke(held,[Enemy])!;
                Check("Ring charge",ring.Get("charge").AsInt32(),expected==32?1:2);
                Check("Ring threshold",ring.Get("threshold").AsInt32(),2);
                ring.QueueFree();
            }
            await CardPileCmd.Add(held,PileType.Discard);
            Check("Real discard clears charge",held.DynamicVars.Damage.IntValue,20);
            await RelicCmd.Obtain<Peppy>(player);
            Contains("peppy removes injury loss",Tips(combo.HoverTips),english?"does not cost":"不损失");
            Contains("peppy removes BPM cost",Tips(bpm.HoverTips),english?"Lose 0 BPM":"扣0 BPM");
            await PowerCmd.Apply<FullComboPower>(_context,Owner,1,Owner,null);
            Contains("FC shows fixed multiplier",Tips(combo.HoverTips),"50%");
            await VerifyStartGift();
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
