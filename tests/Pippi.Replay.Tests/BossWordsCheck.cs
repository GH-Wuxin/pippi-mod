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
        var boss=await Enter<MainMenuEncounter>();
        Read(boss.GetPower<MenuSelectionPower>()!,"跳过当前选项","Exit");
        await win("menu");
        boss=await Enter<ChirouFight>();
        Read(boss.GetPower<GemJudgementPower>()!,"红宝石","蓝宝石","锁定","追加1次攻击");
        await win("chirou");
        boss=await Enter<TaikoFinalFight>();
        Read(boss.GetPower<DrumBalloonPower>()!,"气球计数","第二次攻击");
        await win("taiko");
        boss=await Enter<PpyEncounter>();
        async Task<T> Ensure<T>(Creature owner,int amount=1) where T:PowerModel
        {
            if(owner.GetPower<T>()==null)await PowerCmd.Apply<T>(ctx,owner,amount,boss,null);
            return owner.GetPower<T>()!;
        }
        Read(boss.GetPower<PpyLifePower>()!,white?"90%":"1点");
        Read(await Ensure<PpyBanPower>(boss),white?"75%":"2/3","结算");
        var timing=await Ensure<PpyTimingPower>(boss);
        Read(timing,"标记",white?"10层仪式":"5点力量");
        await timing.AfterPlayerTurnStartLate(ctx,player);
        Check("number chosen",timing.DisplayAmount>0?1:0,1);
        Read(timing,"第"+timing.DisplayAmount+"张牌","20%",white?"10层仪式":"5点力量");
        Read(await Ensure<PpySpinnerPower>(boss),white||light?"12%":"15%","BONUS");
        Read(await Ensure<PpySpinBonusPower>(boss),"50%");
        Read(await Ensure<PpyRankingPower>(boss),"榜首惩罚");
        int drain=white?150:light?50:100;
        Read(await Ensure<PpyComboDrainPower>(boss,drain),drain+" Combo");
        Read(await Ensure<PpyDrainEnergyPower>(me,white?2:1),white?"少抽3张牌":"1点能量");
        var penalty=await Ensure<PpyScorePenaltyPower>(me);
        Read(penalty,"耗能翻倍");
        int percent=white?30:light?75:50;
        var card=ModelDb.Card<StrikePippi>();
        AccessTools.Method(typeof(PpyScorePenaltyPower),"Mark").Invoke(penalty,[card.Id,percent]);
        Read(penalty,card.Title,percent+"%");
    }
}
