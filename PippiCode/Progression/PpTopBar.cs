using Godot;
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
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 17);
        label.AddThemeColorOverride("font_color", new Color("def9f4"));
        label.AddThemeColorOverride("font_outline_color", new Color("161923"));
        label.AddThemeConstantOverride("outline_size", 4);
        row.AddChild(icon);
        row.AddChild(label);
        row.AddChild(zenithSeal);
        var silverGrade = new TextureRect
        {
            Name = "SilverGrade",
            CustomMinimumSize = new Vector2(25, 22),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        var payout = (Label)label.Duplicate();
        payout.Visible = false;
        row.AddChild(silverGrade);
        row.AddChild(payout);

        var gold = __instance.Gold;
        var parent = gold.GetParent() as Container ?? __instance.LeftContainer;
        parent.AddChild(row);
        PippiPowerDisplay.AttachWallet(____player, row);
        if (gold.GetParent() == parent)
            parent.MoveChild(row, gold.GetIndex() + 1);

        void Refresh(Player player)
        {
            if (player != ____player)
                return;

            zenithSeal.Visible = zenithSeal.Texture is not null && PpWallet.BlueZenithCount(player) > 0;
            string result = PpWallet.Result(player);
            bool ssh = result.StartsWith("SSH  ", StringComparison.Ordinal);
            bool silver = ssh || result.StartsWith("SH  ", StringComparison.Ordinal);
            silverGrade.Visible = payout.Visible = silver;
            if (silver)
            {
                silverGrade.Texture = GD.Load<Texture2D>($"{MainFile.ResPath}/images/ui/pp_grade_{(ssh ? "ssh" : "sh")}.png");
                label.Text = $"{PpWallet.Balance(player)} pp   ·";
                payout.Text = result[(ssh ? 5 : 4)..];
                return;
            }
            label.Text = result.Length == 0
                ? $"{PpWallet.Balance(player)} pp"
                : $"{PpWallet.Balance(player)} pp   ·   {result}";
        }

        Refresh(____player);
        PpWallet.Changed += Refresh;
        row.TreeExiting += () => PpWallet.Changed -= Refresh;
    }
}
