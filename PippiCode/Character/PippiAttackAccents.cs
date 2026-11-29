using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace Pippi.PippiCode.Character;

internal enum AttackAccent
{
    Fracture = 1, MetalFlecks, ShieldChip, CardDraw, FarmTicket,
    InkStamp, BountyPaid, UpgradeEmber, ArtifactClasp, StrengthDust, CostTurn
}

internal static class PippiAttackAccents
{
    internal static void Show(Creature subject, AttackAccent accent, float size = 1f)
    {
        if (TestMode.IsOn)
            return;
        var room = NCombatRoom.Instance;
        var node = subject.GetCreatureNode() ?? room?.GetCreatureNodeIncludingDying(subject);
        var canvas = subject.GetVfxContainer() ?? room?.CombatVfxContainer;
        if (node is null || canvas is null)
            return;
        Create(canvas, node.VfxSpawnPosition, accent, size);
    }

    internal static void ShowCostTurn(CardModel card)
    {
        if (TestMode.IsOn || NPlayerHand.Instance?.GetCard(card) is not Control view || !view.IsInsideTree())
            return;
        var rect = view.GetGlobalRect();
        var anchor = view.GetNodeOrNull<Control>("%EnergyLabel")?.GetGlobalRect().GetCenter() ??
            rect.Position + new Vector2(0.07f * rect.Size.X, 0.09f * rect.Size.Y);
        Create(view, anchor, AttackAccent.CostTurn, 1f);
    }

    internal static async Task ApplyVulnerable(PlayerChoiceContext context, Creature target,
        decimal amount, Creature dealer, CardModel source)
    {
        int before = target.GetPowerAmount<VulnerablePower>();
        await PowerCmd.Apply<VulnerablePower>(context, target, amount, dealer, source);
        if (target.GetPowerAmount<VulnerablePower>() > before)
            Show(target, AttackAccent.Fracture);
    }

    internal static void Recoil(Creature pippi)
    {
        if (!TestMode.IsOn && !pippi.IsDead && pippi.GetCreatureNode()?.Body is { } actor &&
            GodotObject.IsInstanceValid(actor) && actor.HasMethod("accent_recoil"))
            actor.Call("accent_recoil");
    }

    private static void Create(Node parent, Vector2 anchor, AttackAccent accent, float size)
    {
        const string path = PippiSignatureAttack.CardStagePath;
        if (!ResourceLoader.Exists(path) || GD.Load<PackedScene>(path) is not { } scene)
            return;
        var effect = scene.Instantiate<Node2D>();
        if (!effect.HasMethod("accent"))
        {
            effect.Free();
            return;
        }
        parent.AddChildSafely(effect);
        effect.Call("accent", (int)accent, anchor, size);
    }
}
