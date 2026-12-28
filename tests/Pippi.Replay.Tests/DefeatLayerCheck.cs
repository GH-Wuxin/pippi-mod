using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Monsters;

public static partial class ReplayCheck
{
    private static async Task VerifyDefeatLayers(Player player, bool visual)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var manager = RunManager.Instance;
        var run = manager.DebugOnlyGetState()!;
        Engine.TimeScale = visual ? 1 : 2;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        SaveManager.Instance.Progress.MarkFtueAsComplete("obtain_relic_ftue");
        SaveManager.Instance.Progress.MarkFtueAsComplete("map_select_ftue");
        using var select = manager.CardSelectorStack.UseSelector(player, new Choices { Count = 1 });

        void Capture(string name)
        {
            if (!visual) return;
            RenderingServer.ForceDraw(false, 1.0 / 60);
            using var shot = tree.Root.GetTexture().GetImage();
            Check("Saved " + name, (int)shot.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!, name + ".png")), 0);
        }

        static int Depth(CanvasItem item)
        {
            int depth = item.ZIndex;
            while (item.ZAsRelative && !item.TopLevel && item.GetParent() is CanvasItem parent)
            {
                depth += parent.ZIndex;
                item = parent;
            }
            return depth;
        }

        EncounterModel[] encounters = [ModelDb.Encounter<OffsetFight>(), ModelDb.Encounter<AgentsFight>(),
            ModelDb.Encounter<FourKeys>(), ModelDb.Encounter<KeyPair>(), ModelDb.Encounter<GhostCursorFight>(),
            ModelDb.Encounter<SpringCloverFight>()];
        foreach (var encounter in encounters)
        {
            await manager.EnterRoomDebug(encounter.RoomType, encounter.RoomType == RoomType.Elite ?
                MapPointType.Elite : MapPointType.Monster, encounter.ToMutable(), false);
            await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "start " + encounter.Id);
            var room = (CombatRoom)run.CurrentRoom!;
            var enemies = room.CombatState.Enemies.Where(e => e.IsAlive).ToArray();
            var actors = enemies.Select(e => e.GetCreatureNode()!.Visuals.GetNode<Node2D>("%Visuals")).ToArray();
            string id = encounter.Id.Entry;
            var frames = 0;
            int maxZ = int.MinValue;
            int limit = Depth(actors[0].GetParent<CanvasItem>());
            bool mid = false, settled = false;
            float lateTime = encounter switch { OffsetFight => 2.5f, FourKeys => 1.9f, _ => .73f };
            void Sample()
            {
                var active = actors.Where(a => GodotObject.IsInstanceValid(a) && a.IsVisibleInTree() && a.Get("dead").AsBool()).ToList();
                if (active.Count == 0) return;
                float age = active[0].Get("death_age").AsSingle();
                if (frames == 0 || !mid && age >= .3f || !settled && age >= lateTime)
                {
                    foreach (var actor in active)
                    {
                        maxZ = Math.Max(maxZ, Depth(actor));
                        foreach (var part in actor.FindChildren("*", "CanvasItem", true, false).OfType<CanvasItem>())
                            if (part.IsVisibleInTree()) maxZ = Math.Max(maxZ, Depth(part));
                    }
                    if (!mid && age >= .3f)
                    {
                        mid = true;
                        Capture(id + "-fall");
                    }
                    if (!settled && age >= lateTime)
                    {
                        settled = true;
                        if (encounter is OffsetFight or AgentsFight or FourKeys) Capture(id + "-late");
                    }
                }
                frames++;
            }
            tree.ProcessFrame += Sample;
            try
            {
                // Stress the overlap even when the local client would finish removing
                // the actor before rewards. The headless suite uses normal removal.
                bool hold = visual && encounter is OffsetFight or AgentsFight or FourKeys;
                if (hold)
                    foreach (var enemy in enemies) enemy.GetCreatureNode()!.StartDeathAnim(false);
                await CreatureCmd.Kill(enemies, force: true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(() => room.IsPreFinished && NOverlayStack.Instance?.Peek() is NRewardsScreen, "rewards " + id);
                await tree.ToSignal(tree.CreateTimer(.7), SceneTreeTimer.SignalName.Timeout);
                Capture(id + "-rewards");
                if (hold)
                {
                    var cards = player.Deck.Cards.Take(3).Select(c => new CardCreationResult(c)).ToArray();
                    var screen = NCardRewardSelectionScreen.ShowScreen(cards, [])!;
                    await tree.ToSignal(tree.CreateTimer(.65), SceneTreeTimer.SignalName.Timeout);
                    Capture(id + "-cards");
                    Check(id + " corpse still present behind card selection",
                        actors.Count(n => GodotObject.IsInstanceValid(n) && n.IsVisibleInTree()), actors.Length);
                    NOverlayStack.Instance!.Remove(screen);
                }
            }
            finally { tree.ProcessFrame -= Sample; }
            ReportLine($"{id} defeat frames {frames}, peak Z {maxZ}, battle Z {limit}");
            Check(id + " defeat visible at start and after impact", frames > 0 && mid && settled ? 1 : 0, 1);
            Check(id + " stays within combat layer", maxZ <= limit ? 1 : 0, 1);
        }
    }
}
