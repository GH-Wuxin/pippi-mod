using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Monsters;

public static partial class ReplayCheck
{
    private static async Task CheckAncientFixes(Player player, string suite)
    {
        var manager = RunManager.Instance;
        var run = manager.DebugOnlyGetState()!;
        if (suite.EndsWith("-portraits"))
        {
            await VerifyAncientPortraits(player, suite.Contains("-visual-"));
            return;
        }
        using var select = manager.CardSelectorStack.UseSelector(player, new Choices { Count = 1 });
        if (suite == "light-146-seven")
        {
            var seven = await RelicCmd.Obtain<SevenKey>(player);
            var before = player.Relics.ToArray();
            // Cross the threshold in a normal victory hook. A counter of seven on its
            // own is insufficient: the original failure happened after the increment.
            for (int win = 1; win <= 8; win++)
            {
                await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                    ModelDb.Encounter<SpringCloverFight>().ToMutable(), false);
                await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "Clover turn");
                var room = (CombatRoom)run.CurrentRoom!;
                await CreatureCmd.Kill(room.CombatState.Enemies.Where(e => e.IsAlive).ToArray(), force: true);
                await CombatManager.Instance.CheckWinCondition();
                await WaitFor(() => room.IsPreFinished && NOverlayStack.Instance?.Peek() is NRewardsScreen,
                    $"Rewards on victory {win}");
                Check($"7k counter at victory {win}", seven.WinsForSeven, Math.Min(7, win));
                Check($"Relics gained at victory {win}", player.Relics.Count - before.Length, win >= 7 ? 1 : 0);
            }
            var gift = player.Relics.Except(before).Single();
            Check("7k grants an owned rare", gift.IsMutable && gift.Owner == player && gift.Rarity == RelicRarity.Rare ? 1 : 0, 1);
            return;
        }
        if (suite == "light-146-harvest")
        {
            var harvest = await RelicCmd.Obtain<Harvest>(player);
            var before = player.Relics.ToArray();
            var marked = run.Map!.GetAllMapPoints()
                .Where(p => harvest.PippiBerryRooms.Contains(p.coord.row * 100 + p.coord.col))
                .OrderBy(p => p.coord.row).Take(6).ToArray();
            Check("Enough marked rooms for two payouts", marked.Length, 6);
            for (int i = 0; i < marked.Length; i++)
            {
                // Pick the room type to avoid unrelated combat rewards. Use actual
                // marked coordinates and the engine's room entry hooks.
                await manager.EnterMapCoordDebug(marked[i].coord, RoomType.RestSite,
                    MapPointType.RestSite, showTransition: false);
                Check($"Berry {i + 1}", harvest.PippiBerries, i + 1);
                await harvest.AfterRoomEntered(run.CurrentRoom!);
                Check("No repeat credit for the same room", harvest.PippiBerries, i + 1);
                Check("One rare per three berries", player.Relics.Count - before.Length, (i + 1) / 3);
            }
            Check("Harvest awards two owned rares", player.Relics.Except(before).Count(r =>
                r.IsMutable && r.Owner == player && r.Rarity == RelicRarity.Rare), 2);
            var restored = RunState.FromSerializable(manager.ToSave(null)).Players.Single();
            var saved = restored.GetRelic<Harvest>()!;
            Check("Harvest counter after reload", saved.PippiBerries, 6);
            Check("Remaining strawberries after reload", saved.PippiBerryRooms.Length, 6);
            Check("Harvest inventory after reload", restored.Relics.Count, before.Length + 2);
            return;
        }
        throw new ArgumentException("Unknown ancient test " + suite);
    }

    private static async Task VerifyAncientPortraits(Player player, bool capture)
    {
        var manager = RunManager.Instance;
        var run = player.RunState;
        var tree = (SceneTree)Engine.GetMainLoop();
        var root = tree.Root;
        if (run.CurrentRoom is not EventRoom { LocalMutableEvent: ManiMari })
            await manager.EnterMapCoord(run.Map!.StartingMapPoint.coord);
        var twins = (ManiMari)manager.EventSynchronizer.GetLocalEvent()!;
        var type = typeof(ManiMari).Assembly.GetType("Pippi.PippiCode.Ancients.AncientChats")!;
        var compose = AccessTools.Method(type, "Compose");
        var casts = (Dictionary<string, string>)AccessTools.Field(type, "Voices").GetValue(null)!;
        var actors = new Dictionary<char, string> { ['m'] = "mani_reply.wav", ['r'] = "mari_reply.wav", ['t'] = "twins_reply.wav" };
        var mocha = (Mocha)ModelDb.AncientEvent<Mocha>().ToMutable();
        var yuzu = (Yuzu)ModelDb.AncientEvent<Yuzu>().ToMutable();
        foreach (var a in new AncientEventModel[] { mocha, yuzu })
            AccessTools.Property(typeof(EventModel), "Owner").SetValue(a, player);
        foreach (var (key, cast) in casts)
        {
            AncientEventModel ancient = cast.Contains('d') ? mocha : cast.Contains('y') ? yuzu : twins;
            var lines = (AncientDialogueLine[])compose.Invoke(null, [key])!;
            bool ok = lines.Length == cast.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var row = NAncientDialogueLine.Create(line, ancient, player.Character);
                root.AddChild(row);
                row.SetSpeakerIconVisible();
                var text = row.GetNode("%Text").Get("text").AsString();
                var actor = cast[i];
                bool character = actor == 'p';
                var side = row.GetNode<Control>(character ? "%CharacterIcon" : "%AncientIcon");
                var face = side.GetNode<TextureRect>("Icon");
                ok &= side.Visible && face.Texture != null && !string.IsNullOrWhiteSpace(text) &&
                    !text.Contains('\u3000') && !text.Contains("PIPPI.chat.") && text == line.LineText!.GetFormattedText() &&
                    (i == lines.Length - 1 ? line.NextButtonText == null :
                        !string.IsNullOrWhiteSpace(line.NextButtonText?.GetFormattedText()));
                if (actors.TryGetValue(actor, out var file))
                {
                    ok &= line.GetSfxOrFallbackPath().EndsWith(file) && ResourceLoader.Exists(line.GetSfxOrFallbackPath());
                    if (actor == 't') ok &= face.Texture == twins.RunHistoryIcon && face.Material == null;
                    else ok &= face.Material is ShaderMaterial mat &&
                        (mat.GetShaderParameter("face_center").AsVector2().X < 0.5f) == (actor == 'm');
                }
                else
                {
                    ok &= face.Texture == (character ? player.Character.IconTexture : ancient.RunHistoryIcon);
                    if (!character) ok &= ResourceLoader.Exists(line.GetSfxOrFallbackPath());
                }
                root.RemoveChild(row);
                row.QueueFree();
            }
            Check($"Rendered text, icons and cues for {key}", ok ? 1 : 0, 1);
        }
        // Exercise the actual SetDialogue patches together, including visit history.
        var layout = root.FindChildren("*", "", true, false).OfType<NAncientEventLayout>().Single();
        var stats = SaveManager.Instance.Progress.GetOrCreateAncientStats(twins.Id);
        while (stats.GetVisitsAs(player.Character.Id) < 2) stats.IncrementWin(player.Character.Id);
        var path = $"user://pippi-dialogues-{SaveManager.Instance.CurrentProfileId}.cfg";
        using var config = new ConfigFile();
        config.SetValue(twins.Id.Entry, "run", $"{run.Rng.Seed}-{player.NetId}");
        foreach (var (key, expected) in new[] { ("fingers", "pmr"), ("middle", "ptp") })
        {
            config.SetValue(twins.Id.Entry, "last", key);
            config.Save(path);
            layout.ClearDialogue();
            layout.SetDialogue([]);
            // Containers calculate row offsets at frame boundaries.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            layout.OnSetupComplete();
            var rows = layout.GetNode<VBoxContainer>("%DialogueContainer").GetChildren().OfType<NAncientDialogueLine>().ToArray();
            Check("Reopened " + key, rows.Length, expected.Length);
            var cue = (AudioStreamPlayer)root.FindChild("TwinRoomCue", true, false);
            for (int i = 0; i < rows.Length; i++)
            {
                if (i > 0)
                {
                    await tree.ToSignal(tree.CreateTimer(0.35, ignoreTimeScale: true), SceneTreeTimer.SignalName.Timeout);
                    AccessTools.Method(typeof(NAncientEventLayout), "OnDialogueHitboxClicked").Invoke(layout, [null]);
                }
                if (actors.TryGetValue(expected[i], out var file))
                    Check("Room plays " + file, PlayingAsset(cue, file) ? 1 : 0, 1);
                ReportLine("BUBBLE " + rows[i].GetNode("%Text").Get("text").AsString());
            }
            if (!capture) continue;
            foreach (var row in rows) row.FadeInStaleDialogue();
            // Let the name banner and room entrance animations finish even at 4x.
            await tree.ToSignal(tree.CreateTimer(3.2, ignoreTimeScale: true), SceneTreeTimer.SignalName.Timeout);
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var options = layout.FindChildren("*", "", true, false).OfType<NEventOptionButton>().ToArray();
            Check("All three gifts visible after " + key, options.Count(b => b.IsVisibleInTree() &&
                b.GetGlobalRect().End.Y <= root.GetVisibleRect().End.Y + 1), 3);
            using var frame = root.GetTexture().GetImage();
            Check("Saved " + key, (int)frame.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!, key + ".png")), 0);
        }
    }
}
