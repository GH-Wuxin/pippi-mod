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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;
using Rng = MegaCrit.Sts2.Core.Random.Rng;

public static partial class ReplayCheck
{
    private static bool loggingDrums;
    private static void MarkDrum(string data) =>
        ReportLine($"FRAME {Engine.GetProcessFrames()} {Engine.GetFramesDrawn()} {data}");

    // MovieWriter records Godot buses. Keep a separate frame log for native
    // FMOD one-shots, which go through a different mixer.
    private static void NativeDrumSound(string __0, Dictionary<string, float> __1, float __2)
    {
        if (loggingDrums)
            MarkDrum("FMOD " + System.Text.Json.JsonSerializer.Serialize(new { path = __0, parameters = __1, volume = __2 }));
    }

    private static async Task VerifyDrums(NGame game, bool light)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        bool movie = !string.IsNullOrWhiteSpace(Engine.GetWriteMoviePath());
        string mode = light ? "light" : "normal";
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        ActModel first = light ? ModelDb.Act<Overgrowth>() : ModelDb.Act<Underdocks>();
        var run = await game.StartNewSingleplayerRun(player, false,
            [first, ModelDb.Act<Hive>(), ModelDb.Act<Glory>()], [], "TAIKOPAIR", GameMode.Standard, false, 0, null);
        var ctx = new ThrowingPlayerChoiceContext();
        var flags = ModType("Difficulty.ChallengeMode");
        int Mask(string name) => (int)Enum.Parse(flags, name);
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        Engine.TimeScale = movie ? 1 : 2;
        if (movie)
        {
            // Only unmute the file writer. Never route recorded audio to a device.
            ReportLine($"Movie {Engine.GetWriteMoviePath()} driver={AudioServer.GetDriverName()}");
            if (AudioServer.GetDriverName() != "Dummy") throw new InvalidOperationException("Expected the dummy movie driver");
            Engine.GetSingleton("FmodServer").Call("mute_all_events");
            AudioServer.SetBusVolumeDb(0, 0);
            AudioServer.SetBusMute(0, false);
            if (!loggingDrums)
                new Harmony("pippi.test.drum.movie").Patch(AccessTools.Method(typeof(NAudioManager), "PlayOneShot",
                    [typeof(string), typeof(Dictionary<string, float>), typeof(float)]),
                    prefix: new HarmonyMethod(typeof(ReplayCheck), nameof(NativeDrumSound)));
            loggingDrums = true;
        }
        async Task Pause(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        async Task Turn()
        {
            int turn = player.PlayerCombatState!.TurnNumber;
            CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
            await WaitFor(() => player.PlayerCombatState?.TurnNumber > turn &&
                player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "drum next turn");
            await Pause(.45);
        }
        async Task Finish(Creature c)
        {
            await CreatureCmd.Damage(ctx, new[] { c }, c.CurrentHp, ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, null, null);
            await Pause(1.06);
        }
        void Intent(Creature c, string id, int[] damage, int guards = 0, int buffs = 0)
        {
            var m = c.Monster!.NextMove;
            Check($"main move {id} got {m.Id}", m.Id == id ? 1 : 0, 1);
            var node = c.GetCreatureNode()!;
            var intents = (IReadOnlyList<AbstractIntent>)AccessTools.Method(ModType("Difficulty.PippiTempoCombat"), "Preview")
                .Invoke(null, [m, node])!;
            int[] actual = intents.OfType<AttackIntent>().Select(i => i.GetTotalDamage([player.Creature], c)).ToArray();
            Check($"attack totals {string.Join('/', actual)} vs {string.Join('/', damage)}", actual.SequenceEqual(damage) ? 1 : 0, 1);
            Check("defend intents", intents.OfType<DefendIntent>().Count(), guards);
            Check("buff intents", intents.OfType<BuffIntent>().Count(), buffs);
            Check("rendered intents", node.IntentContainer.GetChildCount(), intents.Count);
        }
        foreach (bool white in movie ? new[] { !light } : new[] { false, true })
        {
            bool fast = !movie && white;
            ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, fast);
            string speed = light ? "Nightcore" : "DoubleTime";
            SetChallenges(run, white ? Mask("Whitecar") | Mask(speed) : 0);
            await CreatureCmd.Heal(player.Creature, player.Creature.MaxHp);
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                ModelDb.Encounter<DrumBeastPair>().ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "drum room");
            var enemies = player.Creature.CombatState!.Enemies.ToArray();
            Check("two drums", enemies.Length, 2);
            var red = enemies[0];
            var blue = enemies[1];
            Check("red then blue", red.Monster is RedDrumBeast && blue.Monster is BlueDrumBeast ? 1 : 0, 1);
            Check("red hp", red.MaxHp, light ? 23 : 26);
            Check("blue hp", blue.MaxHp, light ? 20 : 23);
            Check("left to right", red.GetCreatureNode()!.GlobalPosition.X < blue.GetCreatureNode()!.GlobalPosition.X ? 1 : 0, 1);
            int single = light ? 5 : 6, guard = light ? 4 : 5, heavy = light ? 11 : 13;
            var clips = new List<string>();
            var started = new List<string>();
            foreach (var c in enemies)
            {
                var node = c.GetCreatureNode()!;
                var body = node.Visuals.GetNode<Node2D>("%Visuals");
                Check("three named moves", c.Monster!.GenerateBestiaryMoveList(node.Visuals).Count, 3);
                ReportLine($"{c.Monster.Title.GetFormattedText()} at {body.GlobalPosition}");
                body.ChildEnteredTree += child =>
                {
                    if (child is not AudioStreamPlayer voice) return;
                    string clip = Path.GetFileNameWithoutExtension(voice.Stream.ResourcePath);
                    MarkDrum($"CLIP {clip} {body.Get("motion")} {body.Get("age").AsDouble():F3}");
                    clips.Add(clip);
                    Check("SFX bus " + clip, voice.Bus.ToString() == "PippiBeatmapSfx" ? 1 : 0, 1);
                    Callable.From(() => { if (GodotObject.IsInstanceValid(voice) && voice.Playing) started.Add(clip); }).CallDeferred();
                };
            }
            MarkDrum($"BEGIN {mode} white={white} speed={(white ? speed : "off")}");
            if (movie)
            {
                AudioServer.SetBusVolumeDb(0, 0);
                AudioServer.SetBusMute(0, false);
                int bus = AudioServer.GetBusIndex("PippiBeatmapSfx");
                ReportLine($"Movie SFX dB={AudioServer.GetBusVolumeDb(bus)} muted={AudioServer.IsBusMute(bus)}");
            }
            await Pause(1.25);
            Intent(red, "DON_MOVE", white && light ? [single, single] : [single]);
            Intent(blue, "BRACE_MOVE", [], 1);
            var victim = light ? red : blue;
            await PlayTestCard(player, player.Creature.CombatState!.CreateCard(ModelDb.Card<StrikePippi>(), player), victim);
            await Pause(.45);
            MarkDrum("TURN 1");
            await Turn();
            Check("brace protects red", red.Block, guard);
            Check("brace protects blue", blue.Block, guard);
            Intent(red, "GATHER_MOVE", [], buffs: 1);
            Intent(blue, "KATS_MOVE", [white ? 9 : 6], white ? 1 : 0);
            Check("actual Kat count in intent", blue.Monster!.NextMove.Intents.OfType<MultiAttackIntent>().Single().Repeats, white ? 3 : 2);
            int hp = player.Creature.CurrentHp, block = player.Creature.Block;
            MarkDrum("TURN 2");
            await Turn();
            Check("Kat damage", hp - player.Creature.CurrentHp, Math.Max(0, (white ? 9 : 6) - block));
            Check("red gathered Strength", red.GetPowerAmount<StrengthPower>(), 2);
            Check("bonus brace protects both", red.Block, white ? guard : 0);
            bool dt = white && !light;
            Intent(red, "BIG_DON_MOVE", dt ? [heavy, single + 4] : [heavy], buffs: white ? 1 : 0);
            Intent(blue, "RIM_MOVE", [single], dt ? 1 : 0);
            hp = player.Creature.CurrentHp;
            block = player.Creature.Block;
            MarkDrum("TURN 3");
            await Turn();
            Check("big hit then Strength then possible Don", hp - player.Creature.CurrentHp,
                Math.Max(0, heavy + single + (dt ? single + 4 : 0) - block));
            Check("post-hit Strength", red.GetPowerAmount<StrengthPower>(), white ? 4 : 2);
            Check("red back to Don", red.Monster!.NextMove.Id == "DON_MOVE" ? 1 : 0, 1);
            Check("blue fourth turn branch", blue.Monster.NextMove.Id is "BRACE_MOVE" or "RIM_MOVE" ? 1 : 0, 1);
            Check("left Kat count", clips.Count(x => x == "kat_left"), white ? 2 : 1);
            Check("right Kat count", clips.Count(x => x == "kat_right"), 1);
            Check("one rim", clips.Count(x => x == "rim"), 1);
            Check("one heavy", clips.Count(x => x == "big_don"), 1);
            Check("alternating rims", string.Join(" ", clips.Where(x => x.StartsWith("kat_"))) ==
                (white ? "kat_left kat_right kat_left" : "kat_left kat_right") ? 1 : 0, 1);
            Check("Don count incl. bonus", clips.Count(x => x.StartsWith("don_")), white ? 2 : 1);
            Check("brace count incl. bonus", clips.Count(x => x == "brace"), dt ? 3 : white ? 2 : 1);
            CheckBlueBranches(blue);
            MarkDrum("FINISH RED");
            await Finish(red);
            if (!movie || light)
            {
                if (blue.Monster.NextMove.Id == "RIM_MOVE") await Turn();
                Check("must brace after second rim", blue.Monster.NextMove.Id == "BRACE_MOVE" ? 1 : 0, 1);
                await Turn();
                Check("lone blue still guards", blue.Block, guard);
            }
            MarkDrum("FINISH BLUE");
            await Finish(blue);
            Check("both fall cues", clips.Count(x => x == "fall"), 2);
            Check("all clips started", started.Count, clips.Count);
            MarkDrum($"END {mode}");
            await Pause(.6);
        }
        CheckBugPools<Overgrowth>(GameMode.Standard, true, false);
        CheckBugPools<Underdocks>(GameMode.Dread, true, false);
        CheckBugPools<Overgrowth>(GameMode.Standard, false, false);
        CheckBugPools<Underdocks>(GameMode.Standard, true, true);
        Check("pair absent from act 2", ModelDb.Act<Hive>().AllEncounters.OfType<DrumBeastPair>().Count(), 0);
        Check("pair absent from act 3", ModelDb.Act<Glory>().AllEncounters.OfType<DrumBeastPair>().Count(), 0);
    }

    private static void CheckBlueBranches(Creature blue)
    {
        var machine = blue.Monster!.MoveStateMachine!;
        var log = machine.StateLog;
        var backup = log.ToArray();
        var rim = machine.States["RIM_MOVE"];
        var branch = machine.States["AFTER_RIM"];
        var rng = new Rng(271828, "drum-branch-test");
        try
        {
            log.Clear();
            log.Add(rim);
            Check("opening rim forces brace", branch.GetNextState(blue, rng) == "BRACE_MOVE" ? 1 : 0, 1);
            log.Add(rim);
            Check("two rims force brace", branch.GetNextState(blue, rng) == "BRACE_MOVE" ? 1 : 0, 1);
            log.Clear();
            log.Add(machine.States["KATS_MOVE"]);
            log.Add(rim);
            var coin = machine.States[branch.GetNextState(blue, rng)];
            int again = Enumerable.Range(0, 1024).Count(_ => coin.GetNextState(blue, rng) == "RIM_MOVE");
            Check($"equal-weight choices ({again}/1024 repeat)", again is > 440 and < 584 ? 1 : 0, 1);
        }
        finally
        {
            log.Clear();
            log.AddRange(backup);
        }
    }
}
