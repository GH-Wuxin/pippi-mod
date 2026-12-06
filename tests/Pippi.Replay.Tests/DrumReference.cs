using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    // Record native enemies under the same camera, presentation speed and
    // movie clock as the drum pair. Do not replace their animation or AI.
    private static async Task RecordDrumReference(NGame game)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        await game.StartNewSingleplayerRun(player, false,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()],
            [], "TAIKOREFERENCE", GameMode.Standard, false, 0, null);
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, false);
        Engine.TimeScale = 1;
        Engine.GetSingleton("FmodServer").Call("mute_all_events");
        new Harmony("pippi.test.native.movie").Patch(AccessTools.Method(typeof(NAudioManager), "PlayOneShot",
            [typeof(string), typeof(Dictionary<string, float>), typeof(float)]),
            prefix: new HarmonyMethod(typeof(ReplayCheck), nameof(NativeDrumSound)));
        loggingDrums = true;
        async Task Pause(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        foreach (EncounterModel encounter in new EncounterModel[] { ModelDb.Encounter<BowlbugsWeak>(), ModelDb.Encounter<ExoskeletonsWeak>() })
        {
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, encounter.ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "reference opening");
            var enemies = player.Creature.CombatState!.Enemies.ToArray();
            foreach (var c in enemies)
            {
                var node = c.GetCreatureNode()!;
                var sprite = node.Visuals.GetNode<Node2D>("%Visuals");
                MarkDrum($"NATIVE {c.Monster!.Id} {sprite.GetClass()} at {sprite.GetGlobalTransformWithCanvas().Origin}");
                if (sprite.HasMethod("get_skeleton"))
                {
                    var skeleton = sprite.Call("get_skeleton").AsGodotObject();
                    if (skeleton != null && skeleton.HasMethod("get_bones"))
                        ReportLine($"BONES {skeleton.Call("get_bones").AsGodotArray().Count}");
                }
            }
            MarkDrum("BEGIN " + encounter.Id);
            await Pause(2.6);
            for (int round = 1; round <= 2; round++)
            {
                MarkDrum("TURN " + round);
                int turn = player.PlayerCombatState!.TurnNumber;
                CombatManager.Instance.SetReadyToEndTurn(player, canBackOut: false);
                await WaitFor(() => player.PlayerCombatState?.TurnNumber > turn &&
                    player.PlayerCombatState.Phase == PlayerTurnPhase.Play, "reference turn");
                await Pause(.5);
            }
            MarkDrum("FINISH");
            foreach (var c in enemies.Where(c => c.IsAlive))
                await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), new[] { c }, c.CurrentHp,
                    ValueProp.Unpowered | ValueProp.Unblockable, player.Creature, null, null);
            await Pause(1.25);
            MarkDrum("END " + encounter.Id);
        }
    }
}
