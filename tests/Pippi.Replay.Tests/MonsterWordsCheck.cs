using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Monsters;

public static partial class ReplayCheck
{
    // Observe the live tooltip before, during and after each window.
    private static async Task CheckMonsterWords(RunManager manager,RunState run,Player player,bool light,bool white,
        Func<string,Task> win,Func<Creature,Task> defeat)
    {
        var me=player.Creature;
        var seen=new HashSet<string>();
        Creature[] Live()=>me.CombatState!.Enemies.Where(c=>c.IsAlive).ToArray();
        async Task Enter<T>() where T:EncounterModel
        {
            ReportLine("ENTER "+typeof(T).Name);
            await MegaCrit.Sts2.Core.Commands.CreatureCmd.Heal(me,me.MaxHp);
            var enc=ModelDb.Encounter<T>().ToMutable();
            if(enc is BigDrumDuo){
                for(ulong seed=0;;seed++){
                    if(seed>191)throw new Exception("No Roll Grub fixture");
                    var sample=ModelDb.Encounter<BigDrumDuo>().ToMutable();
                    sample.DebugSetRng(seed);sample.GenerateMonstersWithSlots(run);
                    if(sample.MonstersWithSlots.Any(z=>z.Item1 is RollGrub)){enc.DebugSetRng(seed);break;}
                }
            }
            await manager.EnterRoomDebug(enc.RoomType,enc.RoomType==RoomType.Elite?MapPointType.Elite:MapPointType.Monster,enc,false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"ready "+typeof(T).Name);
        }
        void Read(string id,string raw,params string[] tokens)
        {
            if(seen.Add(id))ReportLine("TIP "+id+" "+raw.Replace("\n"," / "));
            var text=System.Text.RegularExpressions.Regex.Replace(raw,@"\[[^\]]+\]","");
            Check(id+" formatted",text.Length>0&&!text.Contains('{')&&!text.Contains("MISSING")?1:0,1);
            foreach(var token in tokens)Check(id+" has "+token,text.Contains(token)?1:0,1);
        }
        void Inspect<T>(int count,params string[] tokens) where T:PowerModel
        {
            var powers=Live().SelectMany(c=>c.Powers.OfType<T>()).ToArray();
            Check(typeof(T).Name+" owners",powers.Length,count);
            foreach(var p in powers)
                Read(p.Id.Entry,p.HoverTips.OfType<HoverTip>().First().Description,tokens);
        }
        async Task End()
        {
            int turn=player.PlayerCombatState!.TurnNumber;
            CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play &&
                player.PlayerCombatState.TurnNumber>turn,"next tooltip");
        }
        int hits=white?3:2;
        await Enter<StackedBugFight>();
        Inspect<CircleStackPower>(1,"每被击中一次","一起跳");
        await win("stack");
        await Enter<RattleOniFight>();
        Inspect<AlternatingBeatsPower>(1,"攻击牌","技能牌","少攻击1次","收尾");
        await win("rattle");
        await Enter<SpringCloverFight>();
        Inspect<CloverBloomPower>(1,"4回合后逃跑");
        await End();await End();await End();
        Inspect<CloverBloomPower>(1,"本回合攻击后逃跑");
        await win("bloom");
        await Enter<FruitPair>();
        Inspect<DashLinkPower>(1,"俯冲攻击"+hits+"次");
        await win("fruit");
        await Enter<BananaRain>();
        Inspect<BananaCatchPower>(2,(light?13:17)+"点格挡");
        await win("banana");
        await Enter<BigDrumDuo>();
        Inspect<DrumPartnerPower>(1,"重音攻击"+hits+"次");
        Inspect<DrumrollPower>(1,"增加"+(white?2:1),"7次");
        await win("drums");
        await Enter<KeyPair>();
        Inspect<KeyPartnerPower>(0);
        await win("keys");
        await Enter<GraveyardPair>();
        Inspect<GraveUpdatePower>(2,"尝试复活");
        await defeat(Live()[1]);
        await End();
        Inspect<GraveUpdatePower>(1,"点生命复活同伴");
        await End();
        Inspect<GraveUpdatePower>(0);
        await win("ghosts");
        await Enter<HungryPlatterFight>();
        Inspect<FruitMealPower>(1,"下次飞扑多攻击1次");
        Inspect<PickCherryPower>(1,"抽1张牌");
        var fruit=Live().Single(c=>c.Monster is HangingCherry);
        var fall=(HoverTip)fruit.Monster!.NextMove.Intents[0].GetHoverTip([me],fruit);
        Read("PIPPI-FALLING_CHERRY",fall.Description,"本回合不行动");
        await win("platter");
        await Enter<GhostCursorFight>();
        Inspect<ReplayComboPower>(0);
        await End();
        Inspect<ReplayComboPower>(1,"未被格挡","下回合就多攻击1次");
        await End();
        Inspect<ReplayComboPower>(0);
        await win("cursor");
        await Enter<NotePair>();
        Inspect<JackStreamPower>(1,"上限为"+(white?6:4)+"次");
        Inspect<HoldNotePower>(0);
        await End();
        Inspect<HoldNotePower>(1,"击破格挡","松手",(light?12:17)+"点");
        await win("notes");
        await Enter<OffsetFight>();
        await win("offset");
        await Enter<FourKeys>();
        Inspect<KeyChartPower>(4,"下排","上排");
        await win("lanes");
        await Enter<OuendanFight>();
        Inspect<RallyBeatPower>(1,(light?138:269)+"点","跳过");
        await win("ryuta");
        await Enter<AgentsFight>();
        Inspect<FreezePosePower>(0);
        await End();await End();
        Inspect<FreezePosePower>(1,"再打出"+(white?4:3)+"张牌","躲过追击");
        Check("unique power and intent descriptions",seen.Count,17);
    }
}
