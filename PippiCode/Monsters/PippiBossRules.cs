using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode.Monsters;

// Travels with the host's other run settings. RoomSet saves both actual
// encounters, so changing this preference cannot reroll an existing save.
public sealed class PippiBossRules : ModifierModel
{
    public override bool ShouldReceiveCombatHooks => false;
    protected override string IconPath => MainFile.ResPath + "/images/monsters/main_menu/map.png";

    internal static void Apply(RunState run)
    {
        if (run.IsCustomGame || run.GameMode is not (GameMode.Standard or GameMode.Dread) ||
            !run.Modifiers.Any(m => m is PippiBossRules) ||
            EncounterSettings.Blocks(run, ExcludedEncounter.Bosses)) return;

        if (run.Acts.Count > 0 && run.Acts[0] is Overgrowth or Underdocks)
            run.Acts[0].SetBossEncounter(ModelDb.Encounter<MainMenuEncounter>());
        if (run.Acts.Count > 1 && run.Acts[1] is Hive)
            run.Acts[1].SetBossEncounter(ModelDb.Encounter<ChirouFight>());
        if (run.Acts.Count < 3 || run.Acts[2] is not Glory glory) return;

        var taiko = ModelDb.Encounter<TaikoFinalFight>();
        if (glory.SecondBossEncounter is not { } second)
        {
            glory.SetBossEncounter(taiko);
            return;
        }

        // Vanilla already drew two distinct bosses. Keep its first choice
        // unless that was Taiko, in which case simply swap the two.
        if (glory.BossEncounter.Id == taiko.Id) glory.SetBossEncounter(second);
        glory.SetSecondBossEncounter(taiko);
    }

    // Run after discovery order and the A10 second roll, before map creation
    // and Dread dominion selection. Do not change encounter pools or consume RNG.
    [HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
    private static class SelectBosses
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(RunManager __instance)
        {
            if (__instance.DebugOnlyGetState() is { } run) Apply(run);
        }
    }
}
