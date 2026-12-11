using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyAuthoredDefeats(NGame game, bool fast)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        string? frames = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
        Engine.TimeScale = frames is null ? 2.0 : 1.0;
        SaveManager.Instance.PrefsSave.FastMode = fast ? FastModeType.Fast : FastModeType.Normal;
        SaveManager.Instance.Progress.MarkFtueAsComplete("obtain_relic_ftue");
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        await game.StartNewSingleplayerRun(player, false,
            [ModelDb.Act<Overgrowth>(), ModelDb.Act<Hive>(), ModelDb.Act<Glory>()],
            [], "AUTHORED-DEFEATS", GameMode.Standard, false, 0, null);
        var manager = RunManager.Instance;
        await manager.EnterAct(2, false);
        var playerCreature = player.Creature;
        var context = new ThrowingPlayerChoiceContext();
        var lengths = new Dictionary<string, double>
        {
            ["short"] = 1.30, ["long"] = 2.166, ["mage"] = 4.80,
            ["guardd"] = 2.48, ["guardf"] = 2.48, ["guardj"] = 2.48, ["guardk"] = 2.48,
            ["ryuta"] = 4.30, ["taiko"] = 5.30
        };
        var seen = new HashSet<string>();
        EncounterModel[] rooms =
        [
            ModelDb.Encounter<NotePair>(), ModelDb.Encounter<OffsetFight>(), ModelDb.Encounter<FourKeys>(),
            ModelDb.Encounter<OuendanFight>(), ModelDb.Encounter<TaikoFinalFight>()
        ];

        async Task Pause(double duration) =>
            await tree.ToSignal(tree.CreateTimer(duration), SceneTreeTimer.SignalName.Timeout);

        void Capture(string label)
        {
            if (frames is null) return;
            RenderingServer.ForceDraw(false, 1.0 / 60);
            using var image = tree.Root.GetTexture().GetImage();
            Check("rendered " + label, image is not null && !image.IsEmpty() &&
                image.SavePng(Path.Combine(frames, label + ".png")) == Error.Ok ? 1 : 0, 1);
        }

        foreach (var encounter in rooms)
        {
            var roomType = encounter.RoomType;
            MapPointType point = roomType switch
            {
                RoomType.Boss => MapPointType.Boss,
                RoomType.Elite => MapPointType.Elite,
                _ => MapPointType.Monster
            };
            await manager.EnterRoomDebug(roomType, point, encounter.ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "entered " + encounter.Id);
            await Pause(.30);

            foreach (var enemy in playerCreature.CombatState!.Enemies.Where(c => c.IsAlive).ToArray())
            {
                var actor = enemy.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals");
                string species = actor.Get("species").AsString();
                double expected = lengths[species];
                seen.Add(species);
                var defeat = actor.GetNode<Node2D>("AuthoredDefeat");
                var clip = defeat.GetChild<Node2D>(0);
                var animation = clip.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
                bool guard = species.StartsWith("guard", StringComparison.Ordinal);
                Check(species + " defeat hidden before a hit", defeat.IsVisibleInTree() ? 1 : 0, 0);
                Check(species + " clip length", Math.Abs(defeat.Get("_length").AsDouble() - expected) < .015 ? 1 : 0, 1);
                if (guard)
                    Check(species + " uses its own rig lane", clip.Get("lane").AsInt32(), "dfjk".IndexOf(species[^1]));

                var strike = player.PlayerCombatState!.Hand.Cards.OfType<StrikePippi>().FirstOrDefault();
                if (strike == null)
                {
                    strike = playerCreature.CombatState!.CreateCard<StrikePippi>(player);
                    await CardPileCmd.AddGeneratedCardToCombat(strike, PileType.Hand, player);
                }
                if (!strike.CanPlay()) await PlayerCmd.GainEnergy(5, player);
                if (enemy.Block > 0) await CreatureCmd.LoseBlock(context, enemy, enemy.Block, playerCreature);
                await CreatureCmd.SetCurrentHp(enemy, 1);
                Capture(species + "-0-idle");
                var action = new PlayCardAction(strike, enemy);
                var deadlines = new Queue<(double Age, string Label)>(
                    [(.07, "1-start"), (expected * .51, "2-middle"), (expected - .045, "3-end")]);
                double visibleAge = 0;
                bool poseAdvanced = false;

                void Sample()
                {
                    if (!GodotObject.IsInstanceValid(defeat) || !defeat.IsVisibleInTree()) return;
                    double age = actor.Get("death_age").AsDouble();
                    visibleAge = Math.Max(visibleAge, age);
                    poseAdvanced |= clip is AnimatedSprite2D sprite ? sprite.Frame > 1 :
                        animation is not null ? animation.CurrentAnimationPosition > .2 :
                        guard ? clip.Get("cap_pose_at_dt").AsVector2() != Vector2.Zero :
                        clip.Get("_frame").AsInt32() > 1;
                    if (frames != null && deadlines.TryPeek(out var frame) && age >= frame.Age)
                    {
                        deadlines.Dequeue();
                        Capture(species + "-" + frame.Label);
                    }
                }

                tree.ProcessFrame += Sample;
                try
                {
                    manager.ActionQueueSynchronizer.RequestEnqueue(action);
                    await WaitFor(() => action.State.ToString() is "Finished" or "Canceled", "defeated " + species);
                    await Pause(expected + .15);
                }
                finally
                {
                    tree.ProcessFrame -= Sample;
                }
                Check(species + " killed by queued strike", action.State.ToString() == "Finished" && !enemy.IsAlive ? 1 : 0, 1);
                Check(species + " authored pose advanced", poseAdvanced ? 1 : 0, 1);
                ReportLine(FormattableString.Invariant($"DEFEAT {species} visible age {visibleAge:F3}s out of {expected:F3}s"));
                Check(species + " visible through the end", visibleAge >= expected - .075 ? 1 : 0, 1);
            }
            await WaitFor(() => !CombatManager.Instance.IsInProgress, "won " + encounter.Id);
        }
        Check("all distinct defeat models", seen.Count, lengths.Count);
    }
}
