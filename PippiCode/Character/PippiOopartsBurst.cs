using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Character;

internal static class PippiOopartsBurst
{
    private const string ScenePath = MainFile.ResPath + "/scenes/vfx/pippi_ooparts_burst.tscn";

    internal static void Queue(Creature target, bool groupHit = false)
    {
        if (TestMode.IsOn || target.GetCreatureNode() is not { } actor ||
            target.GetVfxContainer() is not { } canvas || target.GetBackVfxContainer() is not { } backdrop)
            return;

        string name = $"PippiOopartsBurst_{actor.GetInstanceId()}";
        var burst = canvas.GetNodeOrNull<Node2D>(name);
        if (burst?.IsQueuedForDeletion() == true)
        {
            canvas.RemoveChild(burst);
            burst = null;
        }
        if (burst is null)
        {
            if (GD.Load<PackedScene>(ScenePath) is not { } scene)
                return;
            burst = scene.Instantiate<Node2D>();
            burst.Name = name;
            canvas.AddChild(burst);
            burst.Call("attach_backdrop", backdrop, actor.Hitbox);
        }
        burst.SetMeta("pippi_spacing", FastPresentation.OopartSpacing);
        burst.Call("enqueue", actor.VfxSpawnPosition, groupHit);
    }
}
