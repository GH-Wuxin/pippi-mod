using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode;

internal static class PippiModCompatibility
{
    private static readonly AccessTools.FieldRef<NRelic, RelicModel?> RelicModelField =
        AccessTools.FieldRefAccess<NRelic, RelicModel?>("_model");
    private static FieldInfo? _mintyLabel;
    private static WeakReference<NMerchantSlot>? _focusedSlot;

    public static void Install(Harmony harmony)
    {
        void OnLoaded(Mod mod)
        {
            foreach (var assembly in mod.assemblies)
            {
                switch (mod.manifest?.id)
                {
                    case "MintySpire2":
                        var preview = assembly.GetType("MintySpire2.MintySpire2Code.ShopCostPreview")
                            ?? assembly.GetType("MintySpire2.ShopCostPreview");
                        if (preview?.GetField("CostPreviewLabel", BindingFlags.Static | BindingFlags.NonPublic) is { } field)
                        {
                            _mintyLabel = field;
                            harmony.Patch(AccessTools.DeclaredMethod(typeof(NMerchantSlot), "OnFocus"),
                                postfix: Method(nameof(OnShopFocus)));
                            harmony.Patch(AccessTools.DeclaredMethod(typeof(NMerchantSlot), "OnUnfocus"),
                                postfix: Method(nameof(OnShopUnfocus)));
                        }
                        break;
                    case "OrchisNecrobinderSkinMod":
                        var cookie = assembly.GetType("OrchisNecrobinderSkinMod.Scripts.RelicIconPatch");
                        if (cookie?.GetMethod("TryGetReplacementIcon", BindingFlags.Static | BindingFlags.NonPublic,
                                [typeof(RelicModel), typeof(Texture2D).MakeByRefType()]) is { } replacement)
                            harmony.Patch(replacement, prefix: Method(nameof(KeepPippiCookie)));

                        var readyPatch = assembly.GetType("OrchisNecrobinderSkinMod.Scripts.NRelicReadyPatch");
                        if (readyPatch?.GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic, [typeof(NRelic)]) is { } ready)
                            harmony.Patch(ready, prefix: Method(nameof(HasRelicModel)));
                        break;
                }
            }
        }

        ModManager.OnModDetected += OnLoaded;
        foreach (var mod in ModManager.GetLoadedMods())
            OnLoaded(mod);
    }

    private static HarmonyMethod Method(string name) => new(typeof(PippiModCompatibility), name);

    private static bool KeepPippiCookie(RelicModel __0, ref Texture2D? __1, ref bool __result)
    {
        if (!PippiYummyCookieArt.UsesPippiArt(__0))
            return true;
        __1 = null;
        __result = false;
        return false;
    }

    private static bool HasRelicModel(NRelic __0) => RelicModelField(__0) != null;

    private static void OnShopFocus(NMerchantSlot __instance)
    {
        _focusedSlot = null;
        if (!PpMerchant.Supports(__instance.Entry))
            return;
        _focusedSlot = new WeakReference<NMerchantSlot>(__instance);
        RefreshMintyPreview(__instance.Entry.Player);
    }

    private static void OnShopUnfocus(NMerchantSlot __instance)
    {
        if (_focusedSlot?.TryGetTarget(out var focused) == true && focused == __instance)
            _focusedSlot = null;
    }

    internal static void RefreshMintyPreview(Player player)
    {
        if (_focusedSlot?.TryGetTarget(out var slot) != true || !GodotObject.IsInstanceValid(slot) ||
            slot.Entry is not { } entry || entry.Player != player ||
            _mintyLabel?.GetValue(null) is not MegaLabel label || !GodotObject.IsInstanceValid(label))
            return;

        if (!entry.IsStocked)
        {
            label.Visible = false;
            return;
        }
        var quote = PpMerchant.Quote(player, entry.Cost);
        label.Visible = quote.Affordable;
        if (label.Visible)
            label.SetTextAutoSize($"↳ {player.Gold - quote.Gold}");
    }
}

