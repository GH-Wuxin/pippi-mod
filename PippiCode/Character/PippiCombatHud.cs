using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi.Activate))]
internal static class PippiCombatHud
{
    private static void Postfix(NCombatUi __instance, CombatState state)
    {
        var player = LocalContext.GetMe(state);
        if (player?.Character is not Pippi || player.PlayerCombatState is not { } combat)
            return;
        const string name = "PippiBalanceStatus";
        if (__instance.GetNodeOrNull<Control>(name) is { } old)
        {
            __instance.RemoveChild(old);
            old.QueueFree();
        }
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Pass,
            TooltipText = new LocString("gameplay_ui", "PIPPI_BALANCE.tooltip").GetFormattedText()
        };
        label.AddThemeFontSizeOverride("font_size", 17);
        label.AddThemeColorOverride("font_color", new Color("def9f4"));
        label.AddThemeColorOverride("font_outline_color", new Color("161923"));
        label.AddThemeConstantOverride("outline_size", 4);
        __instance.AddChild(label);
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        label.Position = new Vector2(24, __instance.Size.Y - 340);
        string previous = "";
        void Refresh()
        {
            if (player.PlayerCombatState != combat)
            {
                label.Visible = false;
                return;
            }
            var turn = PippiTurnBonuses.For(combat);
            var text = new LocString("gameplay_ui", "PIPPI_BALANCE.status");
            text.Add("Bpm", player.Creature.GetPowerAmount<BpmPower>());
            text.Add("Peak", PippiBalance.PeakBpm(player));
            text.Add("Tier", PippiBalance.PeakTier(player));
            text.Add("Growth", PippiBalance.Growth(player));
            text.Add("Discounts", turn.BpmDiscountsRemaining);
            text.Add("Blocks", turn.BpmBlocksRemaining);
            text.Add("Draws", turn.ExtraDrawsRemaining);
            string current = text.GetFormattedText();
            if (current != previous)
                label.Text = previous = current;
        }
        var timer = new Godot.Timer { WaitTime = 0.15, Autostart = true };
        timer.Timeout += Refresh;
        label.AddChild(timer);
        Refresh();
    }
}
