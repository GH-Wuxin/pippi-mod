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
    // Read combat hover tips after spawning the actual encounter. Only the optional
    // DT/NC follow-up is requested directly so both possible damage values can
    // be checked without changing the player's challenge flags.
    private static async Task CheckMonsterWords(RunManager manager,RunState run,Player player,bool light,bool white,
        Func<string,Task> win,Func<Creature,Task> defeat)
    {
        var me=player.Creature;
        var seen=new HashSet<string>();
        Creature[] Live()=>me.CombatState!.Enemies.Where(c=>c.IsAlive).ToArray();
        async Task Enter<T>() where T:EncounterModel
        {
            ReportLine("ENTER "+typeof(T).Name);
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
        int hits=white?3:2;
        await Enter<StackedBugFight>();
        Inspect<CircleStackPower>(1,"至少保留1层","一起跳");
        await win("stack");
        await Enter<RattleOniFight>();
        Inspect<AlternatingBeatsPower>(1,"攻击牌","技能牌","熄灭1枚","至多2次","收尾");
        await win("rattle");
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
        Inspect<KeyPartnerPower>(2,"单指");
        await win("keys");
        await Enter<GraveyardPair>();
        Inspect<GraveUpdatePower>(2,white?"55%":"35%",white?(light?3:4)+"点力量":"复活","限1次");
        await defeat(Live()[1]);
        await WaitFor(()=>Live().Any(c=>c.HasPower<PendingMapPower>()),"returned ghost");
        Inspect<PendingMapPower>(1,"无人问津","1张晕眩","弃牌堆");
        await win("ghosts");
        await Enter<HungryPlatterFight>();
        Inspect<FruitMealPower>(1,(light?4:6)+"点力量","攻击"+(white?4:3)+"次");
        Inspect<PickCherryPower>(1,"抽1张牌","敌方回合");
        var fruit=Live().Single(c=>c.Monster is HangingCherry);
        var fall=(HoverTip)fruit.Monster!.NextMove.Intents[0].GetHoverTip([me],fruit);
        Read("PIPPI-FALLING_CHERRY",fall.Description,"本回合不行动");
        await win("platter");
        await Enter<GhostCursorFight>();
        Inspect<ReplayComboPower>(1,(white?2:1)+"颗火苗","最多"+(light?3:4)+"颗","重复终曲","MISS","失去1点力量");
        var cursor=Live().Single();
        var echo=(AttackIntent)AccessTools.Method(typeof(GhostCursor),"EchoForecast").Invoke(cursor.Monster,null)!;
        var totals=echo.GetIntentLabel([me],cursor).GetFormattedText().Split('/');
        Check("conditional damage values",totals.Length,2);
        var tip=(HoverTip)echo.GetHoverTip([me],cursor);
        Read("PIPPI-CURSOR_ECHO",tip.Description,"MISS",totals[0]+"点",totals[1]+"点");
        await win("cursor");
        await Enter<NotePair>();
        Inspect<JackStreamPower>(1,"上限为"+(white?6:4)+"次");
        Inspect<HoldNotePower>(1,"保留格挡","松手");
        await win("notes");
        await Enter<OffsetFight>();
        Inspect<OffsetSwingPower>(1,"2拍","偏晚");
        await win("offset");
        await Enter<FourKeys>();
        Inspect<KeyChartPower>(4,"下一拍","独奏");
        await win("lanes");
        await Enter<OuendanFight>();
        Inspect<RallyBeatPower>(1,"50%","敬礼","三三七拍子");
        await win("ryuta");
        await Enter<AgentsFight>();
        Inspect<FreezePosePower>(1,"每手动打出"+(white?4:3)+"张牌","未定格");
        Check("unique power and intent descriptions",seen.Count,20);
    }
}
