using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Events.Custom;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Pippi.PippiCode.Character;

[HarmonyPatch]
internal static class PippiMerchantPortrait
{
    private const string TexturePath = MainFile.ResPath + "/images/creature_visuals/pippi/pippi_merchant.png";

    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready)),
        AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation))
    ];

    private static bool Prefix(NMerchantCharacter __instance)
    {
        // BaseLib scene conversion leaves this portrait with a regular Sprite2D child.
        return __instance.FindChild("Visuals", recursive: true, owned: false) is not Sprite2D portrait
            || portrait.Texture?.ResourcePath != TexturePath;
    }
}

[HarmonyPatch(typeof(NFakeMerchant), "StartCharacterAnimation")]
internal static class PippiFakeMerchantPortrait
{
    private const string PortraitPath = MainFile.ResPath + "/images/creature_visuals/pippi/pippi_fake_merchant.png";
    private const string RigPath = MainFile.ResPath + "/scenes/creature_visuals/pippi_battle_rig.gd";

    private static bool Prefix(NCreatureVisuals visuals)
    {
        var rig = visuals.GetNodeOrNull<Node2D>("%Visuals");
        if (rig?.GetScript().AsGodotObject() is not Script { ResourcePath: RigPath })
            return true;

        if (visuals.GetNodeOrNull<Sprite2D>("PippiFakeMerchant") is null)
        {
            var portrait = new Sprite2D
            {
                Name = "PippiFakeMerchant",
                Texture = GD.Load<Texture2D>(PortraitPath),
                Centered = false,
                Offset = new Vector2(-503, -1519),
                Scale = Vector2.One * 0.178f
            };
            visuals.AddChild(portrait);
        }
        rig.Hide();
        rig.ProcessMode = Node.ProcessModeEnum.Disabled;
        return false;
    }
}
