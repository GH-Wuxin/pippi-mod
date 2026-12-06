using System.Reflection;
using System.Reflection.Emit;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Pippi.PippiCode.Difficulty;

// Never change MoveState, targetability, Block, health, power lists or outgoing network data.
internal static class FlashlightDisplay
{
    private static readonly IReadOnlyList<AbstractIntent> One = [new UnknownIntent()];
    private static readonly IReadOnlyList<AbstractIntent> Two = [new UnknownIntent(), new UnknownIntent()];
    internal static bool MaskIntent(Creature c) => c.IsEnemy && PippiChallengeModes.Flashlight(c.CombatState?.RunState);
    private static bool MaskStats(Creature c) => MaskIntent(c) && PippiChallengeModes.Whitecar(c.CombatState?.RunState);
    internal static IReadOnlyList<AbstractIntent> UnknownActions(bool extra) => extra ? Two : One;

    [HarmonyPatch(typeof(Creature), nameof(Creature.HoverTips), MethodType.Getter)]
    private static class EnemyTips
    {
        // Whitecar has no real monster intent or power tooltip to show, even with the controller.
        private static bool Prefix(Creature __instance, ref IEnumerable<IHoverTip> __result)
        {
            if (!MaskStats(__instance)) return true;
            __result = [];
            return false;
        }

        // Ordinary FL keeps all native power tips. Remove only the list of intents
        // at its presentation callsite rather than removing arbitrary tooltip positions.
        private static IReadOnlyList<AbstractIntent> ForTips(MoveState move, Creature owner) =>
            MaskIntent(owner) ? Array.Empty<AbstractIntent>() :
                owner.Monster is Monsters.RattleOni or Monsters.MainMenuBoss or Monsters.HiveEliteActor or Monsters.LaneGuard or Monsters.Ippongi or Monsters.AgentJay or Monsters.Chirou or Monsters.Taikonator
                    ? PippiTempoCombat.ForecastFor(move,owner) : move.Intents;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> body)
        {
            var getter = AccessTools.PropertyGetter(typeof(MoveState), nameof(MoveState.Intents));
            foreach (var op in body)
            {
                if (op.Calls(getter))
                {
                    var owner = new CodeInstruction(OpCodes.Ldarg_0);
                    owner.labels.AddRange(op.ExtractLabels());
                    owner.blocks.AddRange(op.ExtractBlocks());
                    yield return owner;
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(EnemyTips), nameof(ForTips)));
                }
                else yield return op;
            }
        }
    }

    [HarmonyPatch(typeof(NCreatureStateDisplay), nameof(NCreatureStateDisplay.SetCreature))]
    private static class Stats
    {
        private static void Postfix(NCreatureStateDisplay __instance, Creature creature, NHealthBar ____healthBar,
            NPowerContainer ____powerContainer, Control ____hpBarHitbox)
        {
            if (!MaskStats(creature)) return;
            // Hide the whole native subtrees so fill widths, forecasts, zero Block, icon counts
            // and per-power mouseovers cannot reveal values. Leave their updates intact.
            ____healthBar.Hide();
            ____powerContainer.Hide();
            var masked = new Godot.Label
            {
                Name = "WhitecarMaskedStats",
                Text = new LocString("gameplay_ui", "PIPPI_CHALLENGE.masked_stats").GetFormattedText(),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore, FocusMode = Control.FocusModeEnum.None
            };
            masked.AddThemeConstantOverride("outline_size", 4);
            masked.AddThemeColorOverride("font_outline_color", Colors.Black);
            // The original hitbox can itself be below a hidden health-bar parent.
            // Keep the replacement under the animated creature display and mirror its bounds.
            __instance.AddChild(masked);
            void Position()
            {
                masked.GlobalPosition = ____hpBarHitbox.GlobalPosition;
                masked.Size = ____hpBarHitbox.Size;
            }
            ____hpBarHitbox.ItemRectChanged += Position;
            masked.TreeExiting += () => ____hpBarHitbox.ItemRectChanged -= Position;
            Position();
        }
    }

    [HarmonyPatch]
    private static class PowerPopups
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(NPowerAppliedVfx), "Create");
            yield return AccessTools.DeclaredMethod(typeof(NPowerRemovedVfx), "Create");
            yield return AccessTools.DeclaredMethod(typeof(NPowerFlashVfx), "Create");
        }
        // These nullable visual factories already return null in the game's test mode.
        // Resolve the owner, not the applier: the player's own buffs remain readable.
        private static bool Prefix(PowerModel __0) => __0.Owner is not { } owner || !MaskStats(owner);
    }
}
