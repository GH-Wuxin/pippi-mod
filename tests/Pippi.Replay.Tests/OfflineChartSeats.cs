using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private static void PrepareChartPair()
    {
        var methods=AccessTools.GetDeclaredMethods(typeof(RunState)).Where(m=>m.Name=="CreateForNewRun" && m.IsStatic).ToList();
        foreach (var m in methods)
        {
            ReportLine("OFFLINE signatures "+m);
            new Harmony("qa.charts.duo").Patch(m, prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(SecondChartSeat)));
        }
    }
    private static void SecondChartSeat(System.Reflection.MethodBase __originalMethod,object[] __args)
    {
        foreach(var prm in __originalMethod.GetParameters())
            if(__args[prm.Position] is IEnumerable<Player> source && source.Count()==1)
            {
                var suite=System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_SUITE");
                var second=suite is "light-pp-experience-pair" or "light-music-mixed-host" or "light-pair-guard-r3-bancho"
                    ? Player.CreateForNewRun<Pippi.PippiCode.Character.Pippi>(UnlockState.all,2) : Player.CreateForNewRun<Ironclad>(UnlockState.all,2);
                var pair=new[] {source.Single(),second};
                if (suite?.EndsWith("-rattle-drain-four")==true || suite?.EndsWith("-balloonfour")==true)
                    pair=[..pair,Player.CreateForNewRun<Ironclad>(UnlockState.all,3),Player.CreateForNewRun<Ironclad>(UnlockState.all,4)];
                if(prm.ParameterType.IsInstanceOfType(pair)) __args[prm.Position]=pair;
                else if (prm.ParameterType.IsInstanceOfType(pair.ToList())) __args[prm.Position]=pair.ToList();
                else throw new NotSupportedException(prm.ToString());
                ReportLine("OFFLINE second simulated seat: "+second.Character.Id);
                return;
            }
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyChartPair()
        {
            Engine.TimeScale=1.75;
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"Folio local seats");
            ReportLine("OFFLINE players="+Combat.Players.Count);
            var tree=(SceneTree)Engine.GetMainLoop();
            async Task Pause() { var timer=tree.CreateTimer(.72);await tree.ToSignal(timer,SceneTreeTimer.SignalName.Timeout); }
            await Pause();
            await EmptyHand();
            await Play<DefendPippi>();
            await Pause();
            if(Combat.Players.Count!=2) throw new InvalidOperationException("Missing local QA ally");
            var ally=Combat.Players.First(p=>p!=player);
            foreach(var enemy in Combat.HittableEnemies.ToArray()){
                await CreatureCmd.SetMaxHp(enemy,9000);
                await CreatureCmd.Heal(enemy,9000);
            }
            async Task Duo<T>() where T : CardModel
            {
                try{
                    await EmptyHand();
                    var card=await Add<T>();
                    ReportLine("LOCAL "+card.Id);
                    await CardCmd.AutoPlay(_context,card,card.TargetType switch {
                      TargetType.AnyEnemy=>Enemy, TargetType.AnyAlly=>ally.Creature, _=>null
                    });
                    Check("Local "+card.Id,Plays(card),1);
                    await Pause();
                }catch(Exception ex){ReportLine("UNPLAYED "+typeof(T).Name+" "+ex.GetBaseException().Message);failures++;}
            }
            await Duo<Spectate>();
            await Duo<Mutual>();
            Check("Light partner active", ModelDb.Card<Combo>().EnergyCost.Canonical, 0);
            int cc = ComboAmount;
            var allyCard = Combat.CreateCard<StrikePippi>(ally);
            await CardPileCmd.AddGeneratedCardToCombat(allyCard, PileType.Hand, ally);
            await CardCmd.AutoPlay(_context, allyCard, Enemy);
            Check("spectator gains per hit", ComboAmount-cc, 8);
            await Duo<Multiplayer>();
            await Duo<Ready>();
            await Duo<Collab>();
            await Duo<HostRotate>();
            await Duo<TagCoOp>();
            foreach(var seat in Combat.Players)
            {
                Check("TAG preserves normal draw",MegaCrit.Sts2.Core.Hooks.Hook.ShouldDraw(Combat,seat,true,out _)?1:0,1);
                Check("TAG prevents extra draw",MegaCrit.Sts2.Core.Hooks.Hook.ShouldDraw(Combat,seat,false,out _)?1:0,0);
            }
            await PowerCmd.Remove<Pippi.PippiCode.Powers.TagCoOpPower>(player.Creature);
            Check("Removing TAG releases ally draw",MegaCrit.Sts2.Core.Hooks.Hook.ShouldDraw(Combat,ally,false,out _)?1:0,1);
        }
    }
}
