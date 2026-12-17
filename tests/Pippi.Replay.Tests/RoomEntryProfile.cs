using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Act4;
using Stopwatch=System.Diagnostics.Stopwatch;

public static partial class ReplayCheck
{
    private static async Task ProfileRoomEntry(Player player,string suite)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        EncounterModel encounter = suite.Contains("vanilla") ? ModelDb.Encounter<BowlbugsWeak>()
            : suite.Contains("ppy") ? ModelDb.Encounter<PpyEncounter>()
            : suite.Contains("drum") ? ModelDb.Encounter<TaikoFinalFight>()
            : suite.Contains("chirou") ? ModelDb.Encounter<ChirouFight>()
            : ModelDb.Encounter<MainMenuEncounter>();
        var names = new []{"monsters/main_menu/backstage","monsters/main_menu/menu","monsters/chirou_lab/theatre","monsters/taiko_works/drum_loft","act4/recital_bg_0"};
        if(suite.Contains("route"))
        {
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
            await WaitFor(()=>CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count>0, "first encounter");
            await MegaCrit.Sts2.Core.Commands.CreatureCmd.Kill(player.Creature.CombatState!.Enemies.Where(e=>e.IsAlive).ToArray(),force:true);
            await CombatManager.Instance.CheckWinCondition();
            await WaitFor(()=>!CombatManager.Instance.IsInProgress,"leave first room");
        }
        if (suite.Contains("camp"))
        {
            var run=RunManager.Instance.DebugOnlyGetState()!;
            run.Act.SetBossEncounter(encounter);
            var bossPoint=run.Map.BossMapPoint;
            var camp=run.Map.GetPointsInRow(bossPoint.coord.row-1).First(p=>p.Children.Contains(bossPoint)&&p.PointType==MapPointType.RestSite);
            await RunManager.Instance.EnterMapCoordDebug(camp.coord,RoomType.RestSite);
            ReportLine($"PROBE camp current={run.CurrentMapCoord} requested={camp.coord} boss={run.Act.BossEncounter.Id}");
            var timer=tree.CreateTimer(1.35);
            await tree.ToSignal(timer,SceneTreeTimer.SignalName.Timeout);
        }
        var loadWatch = Stopwatch.StartNew();
        var warm = new List<Resource>();
        foreach(var name in names)
        {
            string path="res://Pippi/scenes/"+name+".tscn";
            string state=ResourceLoader.HasCached(path)?"Warm":"Cold";
            if(suite.Contains("probe")&&ResourceLoader.Exists(path))
            {
                loadWatch.Restart();
                warm.Add(GD.Load<Resource>(path));
                loadWatch.Stop();
                state+=" load_ms="+loadWatch.Elapsed.TotalMilliseconds.ToString("f1");
            }
            ReportLine("CACHE "+name+" "+state);
        }
        var watch = new Stopwatch();
        var samples = new List<(double time,double delta)>(1024);
        var phases = new List<string>();
        var previous = 0.0;
        void Tick(){
            double now=watch.Elapsed.TotalMilliseconds;
            samples.Add((now,now-previous)); previous=now;
        }
        void Added(Node n)
        {
            if(n is NCombatRoom || n.Name.ToString() is "Backstage" or "Theatre" or "DrumLoft" or "Menu" or "CreatureNodes")
                phases.Add(n.Name+"="+watch.Elapsed.TotalMilliseconds.ToString("f1"));
        }
        for(int i=0;i<8;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        var clone = encounter.ToMutable();
        tree.ProcessFrame+=Tick;
        tree.NodeAdded+=Added;
        watch.Start();
        bool boss=!suite.Contains("vanilla");
        await RunManager.Instance.EnterRoomDebug(boss?RoomType.Boss:RoomType.Monster,boss?MapPointType.Boss:MapPointType.Monster,clone,false);
        double ready=watch.Elapsed.TotalMilliseconds;
        await WaitFor(()=> CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count>0, "entered room");
        for(int i=0;i<6;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        watch.Stop();
        tree.ProcessFrame-=Tick;
        tree.NodeAdded-=Added;
        GC.KeepAlive(warm);
        ReportLine($"METRIC {encounter.Id.Entry} entered_ms={ready:f1} control_ms={watch.Elapsed.TotalMilliseconds:f1} frames={samples.Count} "+string.Join(' ',phases));
        ReportLine("METRIC worst_frame_ms (end_ms/duration_ms) "+string.Join(' ',samples.OrderByDescending(x=>x.delta).Take(8).Select(x=>$"{x.time:f1}/{x.delta:f1}")));
    }
}
