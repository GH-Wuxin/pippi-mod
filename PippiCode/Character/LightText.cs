using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(LocTable), nameof(LocTable.GetRawText))]
internal static class LightText
{
    private static readonly Dictionary<string, HashSet<string>> Keys = new(StringComparer.Ordinal)
    {
        ["enchantments"] = new(StringComparer.Ordinal) { "PIPPI-CHORD_LINK.title", "PIPPI-CHORD_LINK.description" },
        ["card_keywords"] = new(StringComparer.Ordinal) { "PIPPI-BEATMAP.description" },
        ["powers"] = new(StringComparer.Ordinal)
        {
            "PIPPI-PPY_LIFE_POWER.description",
            "PIPPI-PPY_SPINNER_POWER.description",
            "PIPPI-NO_FAIL_MOD_POWER.description",
            "PIPPI-NO_FAIL_MOD_POWER.smartDescription",
            "PIPPI-UNFORGIVING_SHELL_POWER.description",
            "PIPPI-UNFORGIVING_SHELL_POWER.smartDescription",
            "PIPPI-AI_NO_SUKIMA_POWER.description",
            "PIPPI-AI_NO_SUKIMA_POWER.smartDescription",
            "PIPPI-BLUE_ZENITH_POWER.description",
            "PIPPI-BLUE_ZENITH_POWER.smartDescription",
            "PIPPI-BOOKMARK_POWER.description",
            "PIPPI-BOOKMARK_POWER.smartDescription",
            "PIPPI-SPECTATE_POWER.description",
            "PIPPI-SPECTATE_POWER.smartDescription",
            "PIPPI-MUTUAL_POWER.description",
            "PIPPI-MUTUAL_POWER.smartDescription",
            "PIPPI-READY_POWER.description",
            "PIPPI-READY_POWER.smartDescription",
            "PIPPI-GRIP_TAPE_POWER.description",
            "PIPPI-GRIP_TAPE_POWER.smartDescription",
            "PIPPI-CHIMERA_POWER.description",
            "PIPPI-CHIMERA_POWER.smartDescription",
            "PIPPI-PRAYER_POWER.description",
            "PIPPI-PRAYER_POWER.smartDescription",
            "PIPPI-FREEDOM_DIVE_POWER.description",
            "PIPPI-FREEDOM_DIVE_POWER.smartDescription",
            "PIPPI-BPM_POWER.description",
            "PIPPI-BPM_POWER.smartDescription",
            "PIPPI-BP_FIFTY_POWER.description",
            "PIPPI-BP_FIFTY_POWER.smartDescription",
            "PIPPI-BURNING_HEART_POWER.description",
            "PIPPI-BURNING_HEART_POWER.smartDescription",
            "PIPPI-BURST_HIT_POWER.description",
            "PIPPI-BURST_HIT_POWER.smartDescription",
            "PIPPI-COMBO_POWER.description",
            "PIPPI-COMBO_POWER.lazerDescription",
            "PIPPI-COMBO_POWER.peppyDescription",
            "PIPPI-COMBO_POWER.smartDescription",
            "PIPPI-DOUBLETAP_POWER.description",
            "PIPPI-DOUBLETAP_POWER.smartDescription",
            "PIPPI-EASY_MOD_POWER.description",
            "PIPPI-EASY_MOD_POWER.smartDescription",
            "PIPPI-FULL_COMBO_POWER.description",
            "PIPPI-FULL_COMBO_POWER.lazerDescription",
            "PIPPI-FULL_COMBO_POWER.peppyDescription",
            "PIPPI-FULL_COMBO_POWER.smartDescription",
            "PIPPI-GALAXY_COLLAPSE_POWER.description",
            "PIPPI-GALAXY_COLLAPSE_POWER.smartDescription",
            "PIPPI-HALF_TIME_MOD_POWER.description",
            "PIPPI-HALF_TIME_MOD_POWER.smartDescription",
            "PIPPI-KEY_SEQUENCE_POWER.description",
            "PIPPI-KEY_SEQUENCE_POWER.smartDescription",
            "PIPPI-MOD_FORM_POWER.description",
            "PIPPI-MOD_FORM_POWER.smartDescription",
            "PIPPI-MOD_FORM_POWER.upgradedDescription",
            "PIPPI-GAP_CHORD_POWER.description",
            "PIPPI-GAP_CHORD_POWER.smartDescription",
            "PIPPI-COMPOSE_POWER.description",
            "PIPPI-COMPOSE_POWER.smartDescription",
            "PIPPI-BACKHAND_FLICK_POWER.description",
            "PIPPI-BACKHAND_FLICK_POWER.smartDescription",
            "PIPPI-SPUN_OUT_MOD_POWER.description",
            "PIPPI-SPUN_OUT_MOD_POWER.smartDescription",
            "PIPPI-PEN_DEFENSE_POWER.description",
            "PIPPI-PEN_DEFENSE_POWER.smartDescription",
            "PIPPI-PERFECT_MOD_POWER.description",
            "PIPPI-PERFECT_MOD_POWER.smartDescription",
            "PIPPI-PP_REWORK_POWER.description",
            "PIPPI-PP_REWORK_POWER.smartDescription",
            "PIPPI-SLASH_ALT_POWER.description",
            "PIPPI-SLASH_ALT_POWER.smartDescription",
            "PIPPI-SUDDEN_DEATH_MOD_POWER.description",
            "PIPPI-SUDDEN_DEATH_MOD_POWER.smartDescription",
            "PIPPI-SUPPORTER_POWER.description",
            "PIPPI-SUPPORTER_POWER.smartDescription",
        },
        ["relics"] = new(StringComparer.Ordinal)
        {
            "PIPPI-CATCHER_PLATTER.description",
            "PIPPI-FRESH_BOX.description",
            "PIPPI-PITTING.description",
            "PIPPI-HYPERDASH.description",
            "PIPPI-FULL_PLATTER.description",
            "PIPPI-EMPTY_PLATTER.description",
            "PIPPI-BANANA_SHOWER.description",
            "PIPPI-HARVEST.description",
            "PIPPI-FINISH_LINE.description",
            "PIPPI-SCORE_SWAP.description",
            "PIPPI-TUNING.description",
            "PIPPI-FIRST_PICK.description",
            "PIPPI-DON_KAT.description",
            "PIPPI-BIG_NOTE.description",
            "PIPPI-DRUM_ROLL.description",
            "PIPPI-KIAI.description",
            "PIPPI-TWIN_STICKS.description",
            "PIPPI-REHEARSAL.description",
            "PIPPI-PERFORMANCE_FEE.description",
            "PIPPI-CHORD.description",
            "PIPPI-DAN_TRIAL.description",
            "PIPPI-FOUR_KEY.description",
            "PIPPI-JUDGMENT_LINE.description",
            "PIPPI-LONG_NOTE.description",
            "PIPPI-MAGNETIC_SWITCH.description",
            "PIPPI-MECHANICAL_KEYBOARD.description",
            "PIPPI-MISSING_KEYS.description",
            "PIPPI-PRACTICE_TICKET.description",
            "PIPPI-RICE.description",
            "PIPPI-SEVEN_KEY.description",
            "PIPPI-STACKING.description",
            "PIPPI-WOOTING_KEYBOARD.description",
            "PIPPI-DRAWING_TABLET.description",
            "PIPPI-HEADPHONES.description",
            "PIPPI-LAZER.description",
            "PIPPI-MOUSE.description",
            "PIPPI-ONE_NOTE.description",
            "PIPPI-OSU_STABLE.description",
            "PIPPI-PEPPY.description",
            "PIPPI-RETRY_RELIC.description",
            "PIPPI-SAYO_KEYPAD.description",
            "PIPPI-TABLET_STYLUS.description",
        },
        ["potions"] = new(StringComparer.Ordinal)
        {
            "PIPPI-SPECIAL727.description", "PIPPI-WELCOME_TO_OSU.description", "PIPPI-OSU_DIRECT.description",
        },
        ["gameplay_ui"] = new(StringComparer.Ordinal)
        {
            "PIPPI_PP.tip",
            "PIPPI_PP_SHOP.substitute_tip",
            "PIPPI_PP_SHOP.rate",
            "PIPPI_PP_SHOP.supporter_rate",
        },
    };

    // LocStrings can be created in the menu and reused in a different run.
    [HarmonyPriority(Priority.First)]
    private static void Prefix(string ____name, ref string __0)
    {
        if (Keys.TryGetValue(____name, out var keys) && keys.Contains(__0) && LightMode.Current)
        {
            if (__0.StartsWith("PIPPI-PPY_", StringComparison.Ordinal) &&
                Difficulty.PippiChallengeModes.Whitecar(MegaCrit.Sts2.Core.Runs.RunManager.Instance.DebugOnlyGetState())) return;
            __0 += ".light";
        }
    }
}
