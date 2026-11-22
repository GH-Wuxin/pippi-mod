using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;
using MegaCrit.Sts2.addons.mega_text;

namespace Pippi.PippiCode;

[HarmonyPatch(typeof(NModInfoContainer), nameof(NModInfoContainer.Fill))]
internal static class PippiModInfo
{
    private static void Postfix(NModInfoContainer __instance, Mod mod)
    {
        if (mod.manifest?.id != MainFile.ModId || mod.version is not { Prerelease: ["Beta"] } version)
            return;

        var description = __instance.GetNode<MegaRichTextLabel>("ModDescription");
        const string versionLabel = "[gold]Version[/gold]: ";
        string displayVersion = $"Beta {version.Major}.{version.Minor}.{version.Patch}";
        description.Text = description.Text.Replace(versionLabel + mod.manifest.version, versionLabel + displayVersion);
    }
}
