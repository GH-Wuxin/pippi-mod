using Godot;
using MegaCrit.Sts2.Core.Rooms;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using Pippi.PippiCode.Character;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Progression;

[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
internal static class PpTopBar
{
    private static void Postfix(NTopBar __instance, Player ____player)
    {
        if (____player.Character is not PippiCharacter)
            return;

        var row = new HBoxContainer
        {
            Name = "PippiPpWallet",
            MouseFilter = Control.MouseFilterEnum.Pass,
            TooltipText = new LocString("gameplay_ui", "PIPPI_PP.tip").GetFormattedText(),
        };
        var icon = new TextureRect
        {
            Texture = GD.Load<Texture2D>(PpWallet.IconPath),
            CustomMinimumSize = new Vector2(27, 27),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var zenithSeal = new TextureRect
        {
            Name = "BlueZenithSeal",
            CustomMinimumSize = new Vector2(34, 30),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        if (ResourceLoader.Exists(MainFile.ResPath + "/images/vfx/power/props.png"))
        {
            zenithSeal.Texture = new AtlasTexture
            {
                Atlas = GD.Load<Texture2D>(MainFile.ResPath + "/images/vfx/power/props.png"),
                Region = new Rect2(1090, 86, 358, 346),
                FilterClip = true
            };
        }
        var label = new Label { Name = "PpBalance", MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 17);
        label.AddThemeColorOverride("font_color", new Color("def9f4"));
        label.AddThemeColorOverride("font_outline_color", new Color("161923"));
        label.AddThemeConstantOverride("outline_size", 4);
        row.AddChild(icon);
        row.AddChild(label);
        var badge = new TextureRect
        {
            Name = "GradeBadge",
            CustomMinimumSize = new Vector2(48, 24),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        var payout = (Label)label.Duplicate();
        payout.Name = "PpPayout";
        payout.Visible = false;
        row.AddChild(badge);
        row.AddChild(payout);
        row.AddChild(zenithSeal);

        var gold = __instance.Gold;
        var parent = gold.GetParent() as Container ?? __instance.LeftContainer;
        parent.AddChild(row);
        PippiPowerDisplay.AttachWallet(____player, row);
        if (gold.GetParent() == parent)
            parent.MoveChild(row, gold.GetIndex() + 1);

        // The base game mutates round and health on different hook schedules.
        // Only refresh labels/translated tooltips when their input changes;
        // never roll a reward or touch combat state while drawing UI.
        var priorState = (Fight: (PippiFight?)null, Turns: -1, Loss: -1, Result: default(PpResult));
        var shown = (Balance: -1, Result: "");
        Tween? down = null;
        static int Rank(string? grade) => grade switch
        { "SS" or "SSH" => 0, "S" or "SH" => 1, "A" => 2, "B" => 3, "C" => 4, "D" => 5, _ => -1 };
        void Refresh(Player player)
        {
            if (player != ____player)
                return;

            zenithSeal.Visible = zenithSeal.Texture is not null && PpWallet.BlueZenithCount(player) > 0;
            string result = PpWallet.Result(player);
            if (LightMode.For(player))
            {
                var fight = PippiFight.For(player.Creature);
                bool live = fight is { Scored: false } && player.RunState.CurrentRoom is CombatRoom { IsPreFinished: false }
                    && player.Creature.CombatState is not null;
                if (live)
                {
                    var room = (CombatRoom)player.RunState.CurrentRoom!;
                    int round = Math.Max(1, player.Creature.CombatState!.RoundNumber);
                    var preview = fight!.PreviewBase(player, room, round);
                    var next = (Fight: fight, Turns: round, Loss: fight.HealthLost, Result: preview);
                    if (priorState != next)
                    {
                        var tip = new LocString("gameplay_ui", "PIPPI_PP.liveTip");
                        tip.Add("Round", round);
                        tip.Add("Loss", fight.HealthLost);
                        row.TooltipText = tip.GetFormattedText();
                        if (priorState.Fight == fight && Rank(preview.Grade) > Rank(priorState.Result.Grade))
                        {
                            down?.Kill();
                            label.SelfModulate = payout.SelfModulate = new Color("ff905f");
                            down = label.CreateTween();
                            down.TweenInterval(.5);
                            down.TweenProperty(label, "self_modulate", Colors.White, .65);
                            down.Parallel().TweenProperty(payout, "self_modulate", Colors.White, .65);
                        }
                        priorState = next;
                    }
                    result = $"{preview.Grade}  +{preview.Points} pp";
                }
                else if (priorState.Fight is not null)
                {
                    priorState = (null, -1, -1, default);
                    row.TooltipText = new LocString("gameplay_ui", "PIPPI_PP.tip").GetFormattedText();
                }
            }

            // Live estimates and saved results share the wallet's "grade  +N pp" format.
            // Keep the save format and special labels such as Blue Zenith intact.
            int balance = PpWallet.Balance(player);
            if (shown == (balance, result)) return;
            shown = (balance, result);
            int split = result.IndexOf("  +", StringComparison.Ordinal);
            string grade = split > 0 ? result[..split] : "";
            if (Rank(grade) >= 0)
            {
                var path = $"{MainFile.ResPath}/images/ui/pp_grade_{grade.ToLowerInvariant()}.png";
                if (badge.Texture?.ResourcePath != path)
                    badge.Texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
                if (badge.Texture is not null)
                {
                    label.Text = $"{balance} pp ·";
                    payout.Text = result[(split + 2)..];
                    badge.Visible = payout.Visible = true;
                    return;
                }
            }
            badge.Visible = payout.Visible = false;
            label.Text = result.Length == 0 ? $"{balance} pp" : $"{balance} pp · {result.Replace("  ", " ")}";
        }

        if (LightMode.For(____player))
        {
            var pulse = new Godot.Timer { Name = "PippiLiveGrade", WaitTime = .2, Autostart = true };
            pulse.Timeout += () => Refresh(____player);
            row.AddChild(pulse);
            void Animate(Player owner, PpCombatReward reward) { if (owner == ____player) reward.AnimateAt(icon); }
            PpWallet.AutoSettled += Animate;
            row.TreeExiting += () => PpWallet.AutoSettled -= Animate;
        }
        Refresh(____player);
        PpWallet.Changed += Refresh;
        row.TreeExiting += () => PpWallet.Changed -= Refresh;
    }
}
