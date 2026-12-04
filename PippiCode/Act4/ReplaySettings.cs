using BaseLib.Patches.Saves;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Pippi.PippiCode.Act4;

// The game builds new player objects when it writes an anonymized replay.
// BaseLib carries the run fields over, but its player fields live on the old
// objects. Copy only known gameplay values and keep the game's anonymized IDs.
[HarmonyPatch(typeof(SerializablePlayer), nameof(SerializablePlayer.Anonymized))]
internal static class ReplaySettings
{
    private static readonly string[] Numbers =
    [
        "PippiAct4SettingsStat", "PippiAct4SettingsPage", "PippiAct4Freemod",
        "BalancePp", "BlueZenithContracts", "BlueZenithUpgradedContracts", "ChallengeOpeningDrawLoss"
    ];

    private static void Postfix(SerializablePlayer __instance, SerializablePlayer __result)
    {
        var fields = ExtendedSaveHandlers<Player, SerializablePlayer>.ExtendedData;
        var source = fields[__instance];
        var destination = fields[__result];
        foreach (var name in Numbers)
            Copy<int>(name);
        Copy<string>("PippiAct4PurifiedGift");

        void Copy<T>(string name)
        {
            string key = "spirefield_Player_" + name;
            if (source.DictForType<T>().TryGetValue(key, out var value))
                destination.DictForType<T>()[key] = value;
        }
    }
}
