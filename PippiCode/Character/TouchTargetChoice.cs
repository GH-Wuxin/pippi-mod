using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Character;

internal static class TouchTargetChoice
{
    internal static async Task<Creature?> Pick(PlayerChoiceContext context, Player player, Creature? previous, int tap, int total)
    {
        var enemies = player.Creature.CombatState!.HittableEnemies.Where(CanTap).ToList();
        if (enemies.Count < 2)
            return enemies.FirstOrDefault();

        var run = RunManager.Instance;
        var sync = run.PlayerChoiceSynchronizer;
        uint id = sync.ReserveChoiceId(player);
        await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);
        try
        {
            if (!LocalContext.IsMe(player) || run.NetService.Type == NetGameType.Replay)
            {
                var remote = (await sync.WaitForRemoteChoice(player, id)).AsIndexOrNull();
                return remote is int index ? enemies.ElementAtOrDefault(index) : null;
            }

            var target = await SelectLocal(player, enemies, previous, tap, total);
            sync.SyncLocalChoice(player, id, PlayerChoiceResult.FromIndex(target is null ? null : enemies.IndexOf(target)));
            return target;
        }
        finally
        {
            await context.SignalPlayerChoiceEnded();
        }
    }

    private static async Task<Creature?> SelectLocal(Player player, IReadOnlyList<Creature> enemies, Creature? previous, int tap, int total)
    {
        if (NCombatRoom.Instance is not { } room)
            return null;
        var manager = NTargetManager.Instance;
        var tree = room.GetTree();
        bool Finished() => CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead ||
            !GodotObject.IsInstanceValid(room) || !room.IsInsideTree();
        var text = new LocString("gameplay_ui", "PIPPI_TOUCH_TARGET");
        text.Add("Tap", tap);
        text.Add("Total", total);
        var hint = new Label
        {
            Name = "PippiTouchTarget",
            Text = text.GetFormattedText(),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = 25
        };
        room.AddChild(hint);
        hint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        hint.OffsetTop = 108;
        hint.AddThemeConstantOverride("outline_size", 5);
        try
        {
            while (!Finished())
            {
                // FinishTargeting completes its task before it clears the old arrow and hover state.
                await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                if (Finished())
                    break;
                var living = enemies.Where(CanTap).ToList();
                if (living.Count < 2)
                    return living.FirstOrDefault();
                if (manager.IsInSelection)
                    continue;

                bool controller = NControllerManager.Instance?.IsUsingDirectionalNavigation == true;
                var start = room.GetCreatureNode(player.Creature)?.VfxSpawnPosition ?? room.GlobalPosition;
                manager.StartTargeting(TargetType.AnyEnemy, start, controller ? TargetMode.Controller : TargetMode.ClickMouseToTarget,
                    () => Finished() || living.Count(CanTap) < 2,
                    node => node is NCreature creature && living.Contains(creature.Entity) && CanTap(creature.Entity));
                if (controller)
                    room.GetCreatureNode(previous is not null && living.Contains(previous) ? previous : living[0])?.Hitbox.GrabFocus();
                if (await manager.SelectionFinished() is NCreature picked && living.Contains(picked.Entity) && CanTap(picked.Entity))
                    return picked.Entity;
            }
            return null;
        }
        finally
        {
            if (GodotObject.IsInstanceValid(hint))
                hint.QueueFree();
        }
    }

    private static bool CanTap(Creature enemy) => enemy.IsHittable && Hook.ShouldAllowTargeting(enemy.CombatState!, enemy, out _);
}
