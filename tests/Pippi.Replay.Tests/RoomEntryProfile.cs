using Godot;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events;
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
        if (suite.Contains("-lantern"))
        {
            await CheckEmbeddedCombatHand(tree);
            return;
        }
        EncounterModel encounter = suite.Contains("vanilla") ? ModelDb.Encounter<BowlbugsWeak>()
            : suite.Contains("-queen") ? ModelDb.Encounter<QueenBoss>()
            : suite.Contains("ppy") ? ModelDb.Encounter<PpyEncounter>()
            : suite.Contains("drum") ? ModelDb.Encounter<TaikoFinalFight>()
            : suite.Contains("chirou") ? ModelDb.Encounter<ChirouFight>()
            : ModelDb.Encounter<MainMenuEncounter>();
        var names = new []{"monsters/main_menu/backstage","monsters/main_menu/menu","monsters/chirou_lab/theatre","monsters/taiko_works/drum_loft","act4/recital_bg_0"};
        if(suite.Contains("-live"))
        {
            Engine.TimeScale=1;
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete("rest_site_ftue");
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.MarkFtueAsComplete("combat_reward_ftue");
            ReportLine($"RUNTIME driver={RenderingServer.GetCurrentRenderingDriverName()} method={RenderingServer.GetCurrentRenderingMethod()} scale={Engine.TimeScale} max_fps={Engine.MaxFps}");
        }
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
            if (encounter.RoomType == RoomType.Boss) run.Act.SetBossEncounter(encounter);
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
            if(n is NCombatRoom || n.Name.ToString() is "BehindTheMenu" or "ChirousAstrarium" or "TaikoDrumLoft" or "Recital" or "Menu" or "CreatureNodes")
                phases.Add(n.Name+"="+watch.Elapsed.TotalMilliseconds.ToString("f1"));
        }
        for(int i=0;i<8;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        var clone = encounter.ToMutable();
        tree.ProcessFrame+=Tick;
        tree.NodeAdded+=Added;
        watch.Start();
        bool boss=encounter.RoomType == RoomType.Boss;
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
        ReportLine($"ENTRY slow25={samples.Count(x=>x.delta>25)} slow50={samples.Count(x=>x.delta>50)} slow100={samples.Count(x=>x.delta>100)}");
        if (suite.Contains("-steady")) await ProfileActiveScene(tree, suite);
        if (suite.Contains("-worn")) await CheckLowHealth(tree, player);
    }

    private static async Task CheckLowHealth(SceneTree tree, Player player)
    {
        var creature = player.Creature;
        var rig = (Node2D)creature.GetCreatureNode()!.Body!;
        var actor = rig.GetNode<Node2D>("Stylus/Pippi");
        var vitals = actor.Get("vitals").AsGodotObject();
        var original = creature.CurrentHp;
        Vector2 Point(string key) => actor.Get("d").AsGodotDictionary()[key].AsVector2();
        var tip = new Vector2(67,0);
        async Task CheckSupport(string label, double seconds)
        {
            var end = tree.CreateTimer(seconds);
            var drift = 0f;
            var faceSafe = true;
            do
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                drift = Math.Max(drift, Point("nib").DistanceTo(tip));
                var mood = actor.Get("mood").AsGodotObject();
                faceSafe &= mood.Get("jaw").AsSingle() is >= 0f and <= .36f;
            }
            while (end.TimeLeft > 0);
            ReportLine($"SUPPORT {label} max_drift={drift:F6}");
            Check(label+" stylus stays on floor", drift < .01f ? 1 : 0, 1);
            Check(label+" relaxed mouth", faceSafe ? 1 : 0, 1);
        }
        await CreatureCmd.SetCurrentHp(creature, creature.MaxHp / 4);
        await WaitFor(() => actor.Get("worn").AsBool() && actor.Get("idle_time").AsDouble() >= 29 &&
            Point("nib").DistanceTo(tip) < .01f, "settled low HP pose");
        await CheckSupport("breathing", 6.1);
        if (DisplayServer.GetName() != "headless")
        {
            var report = System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_REPORT")!;
            using var frame = tree.Root.GetTexture().GetImage();
            frame.SavePng(System.IO.Path.ChangeExtension(report,"low.png"));
        }
        rig.Call("play_motion", "hurt");
        await WaitFor(() => vitals.Get("braced_hit").AsBool(), "light hit while planted");
        await CheckSupport("light hit", .85);
        await CreatureCmd.SetCurrentHp(creature, original);
        await WaitFor(() => !actor.Get("worn").AsBool() && vitals.Get("fatigue").AsSingle() < .001f, "healed");
        Check("Recovery lifts the stylus", Point("nib").Y < -30 ? 1 : 0, 1);
    }

    private static async Task CheckEmbeddedCombatHand(SceneTree tree)
    {
        var manager = RunManager.Instance;
        await manager.EnterRoomDebug(RoomType.Event, MapPointType.Unknown, ModelDb.Event<TheLanternKey>(), false);
        await WaitFor(() => NEventRoom.Instance?.Layout is NCombatEventLayout { EmbeddedCombatRoom: not null }, "embedded encounter");
        var layout = (NCombatEventLayout)NEventRoom.Instance!.Layout!;
        var wrapper = layout.FindChild("PippiEventChoices", true, false) as Control;
        Check("Lantern choices visible before combat", wrapper?.IsVisibleInTree() == true ? 1 : 0, 1);
        foreach (string key in new[]{".KEEP_THE_KEY", ".FIGHT"})
        {
            var sync = manager.EventSynchronizer;
            var options = sync.GetLocalEvent()!.CurrentOptions.ToList();
            var index = options.FindIndex(o => o.TextKey.EndsWith(key, StringComparison.Ordinal));
            if (index < 0) throw new InvalidOperationException("Missing option "+key);
            sync.ChooseLocalOption(index);
            await sync.AwaitPendingOptionTasks();
        }
        await WaitFor(() => CombatManager.Instance.IsInProgress && NPlayerHand.Instance?.ActiveHolders.Count >= 3, "hand after event");
        for (int i=0;i<45;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        Check("Event scroll does not cover combat", wrapper?.IsVisibleInTree() == true ? 1 : 0, 0);
        if (DisplayServer.GetName() == "headless") return;
        if (wrapper != null) ReportLine($"WRAPPER {wrapper.GetGlobalRect()} {wrapper.MouseFilter} parent={wrapper.GetParent<Control>().GetGlobalRect()}");
        var view = layout.GetViewport();
        var hand = NPlayerHand.Instance!;
        async Task Move(Vector2 pos)
        {
            view.PushInput(new InputEventMouseMotion { Position=pos, GlobalPosition=pos, Relative=Vector2.Down },true);
            for (int i=0;i<3;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
        }
        foreach (float height in new[] { .24f,.42f,.8f })
        foreach (var holder in hand.ActiveHolders)
        {
            await Move(new Vector2(100,250));
            var box = holder.Hitbox;
            var point = box.GetGlobalTransformWithCanvas() * (box.Size * new Vector2(.5f,height));
            point.Y = Math.Min(view.GetVisibleRect().End.Y - 12,point.Y);
            await Move(point);
            var hovered = view.GuiGetHoveredControl();
            ReportLine($"HAND {point} hover={hovered?.GetPath()}");
            Check("Hover lower card after event", hand.FocusedHolder == holder ? 1 : 0, 1);
        }
    }

    // Send the same presentation cues the encounter uses. This checks the
    // focused and animated states without replacing the player's hand or AI.
    private static async Task ProfileMenuMoves(SceneTree tree, CanvasItem stage)
    {
        var menu = tree.GetFirstNodeInGroup("pippi_osu_performer") as Node2D
            ?? throw new InvalidOperationException("No menu actor");
        var points = new[] { menu.ToLocal(new Vector2(495, 560)) };
        foreach (var move in new[] { "hit1", "edit", "options", "hit1", "exit_hit" })
        {
            menu.Call("sequence", 1, 1, move);
            var token = menu.Call("begin_move", move, points, false).AsInt32();
            if (token < 0) throw new InvalidOperationException($"Invalid menu cue {move}");
            var samples = new List<double>();
            var elapsed = Stopwatch.StartNew();
            var contact = false;
            var draws = 0L;
            var previous = 0.0;
            do
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                var now = elapsed.Elapsed.TotalMilliseconds;
                samples.Add(now - previous);
                previous = now;
                draws += (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
                if (!contact && !menu.Call("winding_up", token).AsBool())
                {
                    menu.Call("contact", token);
                    contact = true;
                }
                if (now > 5000) throw new TimeoutException(move);
            }
            while (!contact || menu.Call("recovering", token).AsBool());
            samples.Sort();
            ReportLine($"CUE {move} mean_ms={samples.Average():f2} p95_ms={samples[(int)((samples.Count-1)*.95)]:f2} peak_ms={samples[^1]:f2} draws={draws/samples.Count} frames={samples.Count} slow25={samples.Count(t=>t>25)} slow50={samples.Count(t=>t>50)}");
            Check("Stage ends "+move, stage.Get("active").AsBool() ? 1 : 0, 0);
            var tail = tree.CreateTimer(1.65);
            await tree.ToSignal(tail, SceneTreeTimer.SignalName.Timeout);
        }
        Check("Menu Edit advanced", stage.Get("revision").AsInt32(), 1);
        Check("Menu Options latched", stage.Get("shutters_latched").AsBool() ? 1 : 0, 1);
    }

    private static async Task ProfileActiveScene(SceneTree tree, string suite)
    {
        // Observe real frame times after entry, separately from the room transition.
        // Disabling layers is opt-in and limited to this disposable test run.
        var stage = new[] { "BehindTheMenu", "ChirousAstrarium", "TaikoDrumLoft", "Recital" }
            .Select(name => tree.Root.FindChild(name, true, false)).OfType<CanvasItem>().FirstOrDefault();
        ReportLine($"VIEW {tree.Root.GetVisibleRect().Size} renderer={DisplayServer.GetName()} stage={stage?.GetPath()}");
        Engine.MaxFps = suite.Contains("-cap60") ? 60 : 0;
        async Task Sample(string label)
        {
            for (int i=0;i<18;i++) await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var timer = Stopwatch.StartNew();
            var times = new double[suite.Contains("-live") ? 360 : 120];
            long draws = 0;
            for (int i=0;i<times.Length;i++)
            {
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                times[i] = timer.Elapsed.TotalMilliseconds;
                timer.Restart();
                draws += (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            }
            Array.Sort(times);
            ReportLine($"STEADY {label} mean_ms={times.Average():f2} p50_ms={times[times.Length/2]:f2} p95_ms={times[times.Length*95/100-1]:f2} p99_ms={times[(int)Math.Ceiling(times.Length*.99)-1]:f2} peak_ms={times[^1]:f2} draws={draws/times.Length} frames={times.Length} slow25={times.Count(t=>t>25)} slow50={times.Count(t=>t>50)}");
        }
        await Sample("combat");
        if (suite.Contains("-snap") && DisplayServer.GetName() != "headless")
        {
            var report = System.Environment.GetEnvironmentVariable("PIPPI_REPLAY_REPORT")!;
            using var frame = tree.Root.GetTexture().GetImage();
            frame.Resize(960,540,Image.Interpolation.Lanczos);
            frame.SavePng(System.IO.Path.ChangeExtension(report, ".png"));
        }
        if (stage != null && suite.Contains("-cues")) await ProfileMenuMoves(tree, stage);
        if (stage == null || !suite.Contains("-split")) return;
        stage.ProcessMode = Node.ProcessModeEnum.Disabled;
        await Sample("stage-frozen");
        stage.Hide();
        await Sample("stage-hidden");
    }
}
