using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Character;

internal enum TargetMark { Fingerlock = 1, Bounty, CycleHit, Bookmark }

internal static class PippiTargetMark
{
    private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_target_mark.tscn";

    internal static Node2D? Attach(Creature target, TargetMark style, int amount)
    {
        if (TestMode.IsOn || target.GetCreatureNode() is not { Body: Node2D figure } creature ||
            !ResourceLoader.Exists(ScenePath) || GD.Load<PackedScene>(ScenePath) is not { } scene)
            return null;

        var badge = scene.Instantiate<Node2D>();
        figure.AddChildSafely(badge);
        var floor = creature.Visuals?.GlobalPosition ?? figure.GlobalPosition;
        badge.Call("mount", (int)style, figure.ToLocal(creature.VfxSpawnPosition), figure.ToLocal(floor), amount);
        return badge;
    }

    internal static void Remaining(Node2D? badge, int amount)
    {
        if (badge is not null && GodotObject.IsInstanceValid(badge))
            badge.Call("remaining", amount);
    }

    internal static void React(Node2D? badge)
    {
        if (badge is not null && GodotObject.IsInstanceValid(badge))
            badge.Call("react");
    }

    internal static void Release(Node2D? badge)
    {
        if (badge is not null && GodotObject.IsInstanceValid(badge))
            badge.Call("release");
    }
}
