using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

// One isolated client. Run with light-approach-bug or normal-approach-bug.
// The optional rendered capture uses the existing replay runner's 60 fps clock.
public static partial class ReplayCheck
{
    private static async Task VerifyApproachBugs(NGame game, bool light)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        ActModel first = light ? ModelDb.Act<Overgrowth>() : ModelDb.Act<Underdocks>();
        var run = await game.StartNewSingleplayerRun(player, false,
            [first, ModelDb.Act<Hive>(), ModelDb.Act<Glory>()],
            [], "APPROACHBUG", GameMode.Standard, false, 0, null);
        var ctx = new ThrowingPlayerChoiceContext();
        string? directory = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, false);
        // The audio mixer advances in real time even in a headless game.
        Engine.TimeScale = 1;
        using var audio = new BugAudioCheck(tree);
        int frame = 0;
        string take = "";
        string mode = light ? "light" : "normal";
        ReportLine($"Checking {mode} in {first.Id}");
        void Grab()
        {
            if (directory == null || take == "" || frame >= 3600 || frame++ % 2 != 0) return;
            using var image = tree.Root.GetTexture().GetImage();
            image.SaveJpg(Path.Combine(directory, $"{take}-{frame / 2:D4}.jpg"), .93f);
        }
        async Task Pause(double seconds) =>
            await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        async Task Turn()
        {
            int turn = player.PlayerCombatState!.TurnNumber;
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
            await WaitFor(() => player.PlayerCombatState?.TurnNumber > turn &&
                player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "approach next turn");
            await Pause(.43);
        }
        void Intent(Creature c, string expected, int attacks, int firstDamage = 0)
        {
            var m = c.Monster!.NextMove;
            Check($"Intent {m.Id} expected {expected}", m.Id == expected ? 1 : 0, 1);
            var preview = (IReadOnlyList<AbstractIntent>)AccessTools.Method(ModType("Difficulty.PippiTempoCombat"), "Preview")
                .Invoke(null, [m, c.GetCreatureNode()!])!;
            var hits = preview.OfType<AttackIntent>().ToArray();
            Check("visible attacks including extra", hits.Length, attacks);
            Check("rendered intent nodes", c.GetCreatureNode()!.IntentContainer.GetChildCount(),
                m.Intents.Count + Math.Max(0, attacks - 1));
            if (hits.Length > 0) Check("main attack with Strength", hits[0].GetTotalDamage([player.Creature], c), firstDamage);
        }
        async Task<Creature[]> Enter(EncounterModel encounter, int mask)
        {
            SetChallenges(run, mask);
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, encounter.ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "approach opening");
            await Pause(.85);
            var enemies = player.Creature.CombatState!.Enemies.ToArray();
            ReportLine($"ROOM {encounter.Id} {encounter.Title.GetFormattedText()}");
            for (int i = 0; i < enemies.Length; i++)
            {
                var c = enemies[i];
                var node = c.GetCreatureNode()!;
                var body = node.Visuals.GetNode<Node2D>("%Visuals");
                audio.Watch(body, enemies.Length == 1 ? "solo" : $"pair{i + 1}");
                ReportLine($"BUG {i + 1} {c.Monster!.Title.GetFormattedText()} at {body.GlobalPosition}, intent {node.Visuals.IntentPosition.GlobalPosition}");
                Check("number", body.Get("number").AsInt32(), i + 1);
                Check("has animation", body.HasMethod("begin_move") ? 1 : 0, 1);
                Check("max HP", c.MaxHp, light ? 43 : 49);
                Check("bestiary moves", c.Monster.GenerateBestiaryMoveList(node.Visuals).Count, 3);
            }
            if (enemies.Length == 2)
                Check("number 1 stands left of 2", enemies[0].GetCreatureNode()!.GlobalPosition.X <
                    enemies[1].GetCreatureNode()!.GlobalPosition.X ? 1 : 0, 1);
            return enemies;
        }
        async Task Finish(Creature c)
        {
            await CreatureCmd.Damage(ctx, new[] { c }, c.CurrentHp, ValueProp.Unpowered | ValueProp.Unblockable,
                player.Creature, null, null);
            await Pause(.90);
        }

        int tap = light ? 6 : 7, heavy = light ? 12 : 14;
        if (directory != null) RenderingServer.FramePostDraw += Grab;
        try
        {
            var solo = (await Enter(ModelDb.Encounter<ApproachBugWeak>(), 0)).Single();
            take = mode + "-solo";
            await Pause(.8);
            Intent(solo, "TAP_MOVE", 1, tap);
            await PlayTestCard(player, player.Creature.CombatState!.CreateCard(ModelDb.Card<StrikePippi>(), player), solo);
            await Pause(.4);
            await Turn();
            Intent(solo, "CLOSE_MOVE", 0);
            await Turn();
            Check("normal charge", solo.GetPowerAmount<StrengthPower>(), 2);
            Check("ring seated after charge", solo.GetCreatureNode()!.Body.Get("charged").AsBool() ? 1 : 0, 1);
            Intent(solo, "PERFECT_MOVE", 1, heavy + 2);
            await Turn();
            Intent(solo, "TAP_MOVE", 1, tap + 2);
            Check("ring reopens after 300", solo.GetCreatureNode()!.Body.Get("charged").AsBool() ? 1 : 0, 0);
            await Finish(solo);
            take = "";
            await Pause(.8);

            await CreatureCmd.Heal(player.Creature, player.Creature.MaxHp);
            var flags = ModType("Difficulty.ChallengeMode");
            int Mask(string name) => (int)Enum.Parse(flags, name);
            string speed = light ? "Nightcore" : "DoubleTime";
            var pair = await Enter(ModelDb.Encounter<ApproachBugsNormal>(), Mask("Whitecar") | Mask(speed));
            frame = 0;
            take = mode + "-pair";
            await Pause(.85);
            Check("pair size", pair.Length, 2);
            var left = pair[0];
            var right = pair[1];
            Intent(left, "TAP_MOVE", light ? 2 : 1, tap);
            Intent(right, "CLOSE_MOVE", 0);
            int hp = player.Creature.CurrentHp;
            int block = player.Creature.Block;
            await Turn();
            Check(speed + " first turn after starting Block", hp - player.Creature.CurrentHp,
                Math.Max(0, tap * (light ? 2 : 1) - block));
            Check("whitecar charge", right.GetPowerAmount<StrengthPower>(), 4);
            Intent(left, "CLOSE_MOVE", 0);
            Intent(right, "PERFECT_MOVE", 2, heavy + 4);
            hp = player.Creature.CurrentHp;
            block = player.Creature.Block;
            await Turn();
            Check("300 followed by tap", hp - player.Creature.CurrentHp, Math.Max(0, heavy + tap + 8 - block));
            Check("left charge only once", left.GetPowerAmount<StrengthPower>(), 4);
            Intent(left, "PERFECT_MOVE", light ? 1 : 2, heavy + 4);
            Intent(right, "TAP_MOVE", light ? 1 : 2, tap + 4);
            await Finish(left);
            Check("survivor keeps number", right.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals").Get("number").AsInt32(), 2);
            Intent(right, "TAP_MOVE", light ? 1 : 2, tap + 4);
            await Finish(right);
            take = "";
            await Pause(.8);
        }
        finally
        {
            if (directory != null) RenderingServer.FramePostDraw -= Grab;
        }

        audio.Verify(light);
        Check("shared encounter tag", ModelDb.Encounter<ApproachBugWeak>()
            .SharesTagsWith(ModelDb.Encounter<ApproachBugsNormal>()) ? 1 : 0, 1);
        Check("absent from Hive", ModelDb.Act<Hive>().AllEncounters.OfType<ApproachBugEncounter>().Count(), 0);
        Check("absent from Glory", ModelDb.Act<Glory>().AllEncounters.OfType<ApproachBugEncounter>().Count(), 0);
        CheckBugPools<Overgrowth>(GameMode.Standard, true, false);
        CheckBugPools<Underdocks>(GameMode.Dread, true, false);
        CheckBugPools<Overgrowth>(GameMode.Standard, false, false);
        CheckBugPools<Underdocks>(GameMode.Standard, true, true);
    }

    // Observe the real players and event instances without adding diagnostic
    // state or playback hooks to the shipped monster.
    private sealed class BugAudioCheck : IDisposable
    {
        private readonly SceneTree tree;
        private readonly Dictionary<string, List<string>> cues = new();
        private readonly Dictionary<string, GodotObject> events = new();
        private readonly HashSet<string> active = new();
        private int started;

        public BugAudioCheck(SceneTree tree)
        {
            this.tree = tree;
            var fm = Engine.GetSingleton("FmodServer");
            foreach (string path in new[] {
                "enemy_attacks/workbug_rock/workbug_rock_attack",
                "enemy_attacks/giant_louse/giant_louse_curl",
                "enemy_attacks/slumbering_beetle/slumbering_beetle_roll",
                "enemy_attacks/roaches/roaches_die",
                "enemy_impact_dmg_value/enemy_impact_insect_dmg",
                "enemy_impact_enemy_size/enemy_impact_insect" })
            {
                var description = fm.Call("get_event", "event:/sfx/enemy/" + path).AsGodotObject();
                if (description != null) events.Add(path, description);
            }
            tree.ProcessFrame += Observe;
        }

        public void Watch(Node2D body, string actor)
        {
            cues[actor] = [];
            var sound = (Node)body.Get("sound").AsGodotObject();
            sound.ChildEnteredTree += child =>
            {
                if (child is not AudioStreamPlayer player) return;
                string clip = Path.GetFileNameWithoutExtension(player.Stream.ResourcePath);
                double age = body.Get("age").AsDouble();
                ReportLine($"SOUND {actor} {clip} age={age:F3} bus={player.Bus}");
                cues[actor].Add(clip);
                Check($"SFX bus {clip}", player.Bus.ToString() == "PippiBeatmapSfx" ? 1 : 0, 1);
                double expected = clip switch
                {
                    "lock" => .50, "judge" => .46, "crack" => .29, "settle" => .455, _ => .27
                };
                Check($"on motion {clip}", age + .001 >= expected && age < expected + .10 ? 1 : 0, 1);
                // ChildEnteredTree runs just before play(). Check at the end
                // of the same frame so a short accent cannot finish between polls.
                Callable.From(() =>
                {
                    bool playing = GodotObject.IsInstanceValid(player) && player.Playing;
                    Check($"started {actor} {clip}", playing ? 1 : 0, 1);
                    if (playing) started++;
                }).CallDeferred();
            };
        }

        private void Observe()
        {
            foreach (var (path, description) in events)
                if (!active.Contains(path) && description.Call("get_instance_count").AsInt32() > 0)
                {
                    active.Add(path);
                    ReportLine("FMOD active " + path);
                }
        }

        public void Verify(bool light)
        {
            void Sequence(string actor, string expected) =>
                Check($"{actor} sound order {string.Join(" ", cues[actor])}", string.Join(" ", cues[actor]) == expected ? 1 : 0, 1);
            Sequence("solo", "tap_1 lock judge crack settle");
            Sequence("pair1", light ? "tap_1 tap_2 lock crack settle" : "tap_1 lock crack settle");
            Sequence("pair2", "lock judge tap_2 crack settle");
            Check("accent players started", started, light ? 15 : 14);
            Check("native events observed", active.Count, 6);
            foreach (var (path, description) in events)
                if (path.EndsWith("_roll")) Check("no lingering roll", description.Call("get_instance_count").AsInt32(), 0);
        }

        public void Dispose() => tree.ProcessFrame -= Observe;
    }

    private static void CheckBugPools<T>(GameMode mode, bool pippi, bool custom) where T : ActModel
    {
        bool eligible = pippi && !custom;
        bool weak = false, pair = false, drums = false, restored = false;
        for (int seed = 0; seed < 16; seed++)
        {
            var act = ModelDb.Act<T>().ToMutable();
            var player = pippi ? Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1) :
                Player.CreateForNewRun<Ironclad>(UnlockState.all, 1);
            var run = RunState.CreateForNewRun([player],
                [act, ModelDb.Act<Hive>().ToMutable(), ModelDb.Act<Glory>().ToMutable()],
                [], mode, custom, 0, "RING" + seed);
            act.GenerateRooms(run);
            var rooms = act.GetRoomsDebug().normalEncounters;
            weak |= rooms.Take(3).Any(e => e is ApproachBugWeak);
            drums |= rooms.Take(3).Any(e => e is DrumBeastPair);
            pair |= rooms.Skip(3).Any(e => e is ApproachBugsNormal);
            if (!restored && rooms.Any(e => e is ApproachBugEncounter))
            {
                var copy = ActModel.FromSave(act.ToSave()).GetRoomsDebug().normalEncounters;
                restored = rooms.Select(e => e.Id).SequenceEqual(copy.Select(e => e.Id));
            }
        }
        string label = $"{typeof(T).Name} {mode} pippi={pippi} custom={custom}";
        Check(label + " weak pool", weak ? 1 : 0, eligible ? 1 : 0);
        Check(label + " drum pair pool", drums ? 1 : 0, eligible ? 1 : 0);
        Check(label + " regular pool", pair ? 1 : 0, eligible ? 1 : 0);
        Check(label + " save round trip", restored ? 1 : 0, eligible ? 1 : 0);
    }
}
