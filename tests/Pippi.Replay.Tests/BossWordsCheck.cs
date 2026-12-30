using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;

public static partial class ReplayCheck
{
    // Use the same hover tips as the combat UI. Inject later ppy powers so all
    // their localized variants can be checked without playing four phases.
    private static async Task CheckBossWords(RunManager manager,Player player,bool light,bool white,Func<string,Task> win)
    {
        var ctx=new ThrowingPlayerChoiceContext();
        var me=player.Creature;
        async Task<Creature> Enter<T>() where T:EncounterModel
        {
            await MegaCrit.Sts2.Core.Commands.CreatureCmd.Heal(me,me.MaxHp);
            var enc=ModelDb.Encounter<T>().ToMutable();
            await manager.EnterRoomDebug(RoomType.Boss,MapPointType.Boss,enc,false);
            await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"ready "+typeof(T).Name);
            return me.CombatState!.Enemies.Single(c=>c.IsAlive);
        }
        void Read(PowerModel p,params string[] expected)
        {
            var tip=p.HoverTips.OfType<HoverTip>().First();
            string raw=tip.Description;
            ReportLine("TIP "+p.Id.Entry+" "+raw.Replace("\n"," / "));
            string text=System.Text.RegularExpressions.Regex.Replace(raw,@"\[[^\]]+\]","");
            Check(p.Id.Entry+" complete",text.Length>0&&!text.Contains('{')&&!text.Contains("MISSING")?1:0,1);
            foreach(var token in expected)Check(p.Id.Entry+" has "+token,text.Contains(token)?1:0,1);
        }
        async Task Advance(int turns)
        {
            for(int i=0;i<turns;i++){
                int turn=player.PlayerCombatState!.TurnNumber;
                CombatManager.Instance.SetReadyToEndTurn(player,canBackOut:false);
                await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play &&
                    player.PlayerCombatState.TurnNumber>turn,"next boss tooltip");
            }
        }
        var boss=await Enter<MainMenuEncounter>();
        Read(boss.GetPower<MenuSelectionPower>()!,"单体攻击牌","切换至");
        await win("menu");
        boss=await Enter<ChirouFight>();
        await Advance(3);
        Read(boss.GetPower<GemJudgementPower>()!,"下一张攻击牌","减少1点");
        await win("chirou");
        boss=await Enter<TaikoFinalFight>();
        await Advance(1);
        if(light && !white)Read(boss.GetPower<TaikoRollPower>()!,"手动打出","提前攻击");
        await Advance(2);
        Read(boss.GetPower<DrumBalloonPower>()!,"再造成","取消第二拳");
        await win("taiko");
        boss=await Enter<PpyEncounter>();
        async Task<T> Ensure<T>(Creature owner,int amount=1) where T:PowerModel
        {
            if(owner.GetPower<T>()==null)await PowerCmd.Apply<T>(ctx,owner,amount,boss,null);
            return owner.GetPower<T>()!;
        }
        if(light && !white) Check("Ranked has no Ready tooltip",boss.HasPower<PpyLifePower>()?1:0,0);
        else Read(boss.GetPower<PpyLifePower>()!,white?"90%":"1点");
        Check("challenge-only ban",boss.HasPower<PpyBanPower>()?1:0,white?1:0);
        var timing=await Ensure<PpyTimingPower>(boss);
        if(timing.DisplayAmount==0)await timing.AfterPlayerTurnStartLate(ctx,player);
        Check("number chosen",timing.DisplayAmount>0?1:0,1);
        Read(timing,timing.DisplayAmount==1&&!white?"现在打出":"第"+timing.DisplayAmount+"张牌","20%");
        if(light && !white)
        {
            Read(await Ensure<PpySpinnerPower>(boss),"受到伤害","随机增益或减益","失效3回合");
            Read(await Ensure<PpyReadingPower>(boss),"第一张牌","增加1点");
            Read(await Ensure<PpyRewindPower>(boss),"5","能力牌","放回手牌");
            Read(await Ensure<PpyDeveloperPower>(boss),"每3个回合","最大生命值","10%");
        }
        else Read(await Ensure<PpySpinnerPower>(boss),"取消治疗","重击");
        Read(await Ensure<PpySpinBonusPower>(boss),"50%");
        Read(await Ensure<PpyRankingPower>(boss),"累计伤害最高","增加1点");
        var penalty=await Ensure<PpyScorePenaltyPower>(me);
        Read(penalty,"耗能增加1点");
        var card=ModelDb.Card<StrikePippi>();
        AccessTools.Method(typeof(PpyScorePenaltyPower),"Mark").Invoke(penalty,[card.Id]);
        Read(penalty,card.Title,"增加1点");
    }
}
