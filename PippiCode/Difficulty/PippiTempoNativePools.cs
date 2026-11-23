using MegaCrit.Sts2.Core.Models.Monsters;

namespace Pippi.PippiCode.Difficulty;

/// <summary>Verified native delegates with no phase-changing or persistent visual side effects.</summary>
internal static class PippiTempoNativePools
{
    internal static void Register()
    {
        PippiTempoCombat.RegisterNativePool<Nibbit>("BUTT_MOVE", "SLICE_MOVE", "HISS_MOVE");
        PippiTempoCombat.RegisterNativePool<BowlbugEgg>("BITE_MOVE");
        PippiTempoCombat.RegisterNativePool<Chomper>("CLAMP_MOVE", "SCREECH_MOVE");
        PippiTempoCombat.RegisterNativePool<SewerClam>("PRESSURIZE_MOVE", "JET_MOVE");
        PippiTempoCombat.RegisterNativePool<VineShambler>("GRASPING_VINES_MOVE", "SWIPE_MOVE", "CHOMP_MOVE");
        PippiTempoCombat.RegisterNativePool<Byrdonis>("PECK_MOVE", "SWOOP_MOVE");
        PippiTempoCombat.RegisterNativePool<Axebot>(["BOOT_UP_MOVE"], true, "ONE_TWO_MOVE", "HAMMER_UPPERCUT_MOVE");
        PippiTempoCombat.RegisterNativePool<TerrorEel>("CRASH_MOVE", "THRASH_MOVE");
        PippiTempoCombat.RegisterNativePool<HunterKiller>(["TENDERIZING_GOOP_MOVE"], true, "BITE_MOVE", "PUNCTURE_MOVE");
        PippiTempoCombat.RegisterNativePool<Mawler>(["ROAR_MOVE"], true, "RIP_AND_TEAR_MOVE", "CLAW_MOVE");
        PippiTempoCombat.RegisterNativePool<TheLost>("DEBILITATING_SMOG", "EYE_LASERS");
        PippiTempoCombat.RegisterNativePool<Wriggler>("NASTY_BITE_MOVE", "WRIGGLE_MOVE");
        PippiTempoCombat.RegisterNativePool<BowlbugNectar>(["BUFF_MOVE"], true, "THRASH_MOVE", "THRASH2_MOVE");
        PippiTempoCombat.RegisterNativePool<PhrogParasite>("INFECT_MOVE", "LASH_MOVE");
        PippiTempoCombat.RegisterNativePool<SlimedBerserker>("VOMIT_ICHOR_MOVE", "LEECHING_HUG_MOVE", "SMOTHER_MOVE", "FURIOUS_PUMMELING_MOVE");
        PippiTempoCombat.RegisterNativePool<Ovicopter>("SMASH_MOVE", "TENDERIZER_MOVE");
        PippiTempoCombat.RegisterNativePool<TheInsatiable>("THRASH_MOVE", "THRASH_MOVE_2", "LUNGING_BITE_MOVE", "SALIVATE_MOVE");
        PippiTempoCombat.RegisterNativePool<Fabricator>("DISINTEGRATE_MOVE");
        PippiTempoCombat.RegisterNativePool<SpinyToad>("TONGUE_LASH_MOVE");
        PippiTempoCombat.RegisterNativePool<LeafSlimeS>("TACKLE_MOVE", "GOOP_MOVE");
        PippiTempoCombat.RegisterNativePool<LeafSlimeM>("CLUMP_SHOT", "STICKY_SHOT");
        PippiTempoCombat.RegisterNativePool<DampCultist>(["INCANTATION_MOVE"], true, "DARK_STRIKE_MOVE");
        PippiTempoCombat.RegisterNativePool<CorpseSlug>("WHIP_SLAP_MOVE", "GLOMP_MOVE", "GOOP_MOVE");
        PippiTempoCombat.RegisterNativePool<GlobeHead>("THUNDER_STRIKE", "SHOCKING_SLAP", "GALVANIC_BURST");
        PippiTempoCombat.RegisterNativePool<ShrinkerBeetle>(["SHRINKER_MOVE"], true, "CHOMP_MOVE", "STOMP_MOVE");
        PippiTempoCombat.RegisterNativePool<KinPriest>(["RITUAL_MOVE"], true, "ORB_OF_FRAILTY_MOVE", "ORB_OF_WEAKNESS_MOVE", "BEAM_MOVE");
        PippiTempoCombat.RegisterNativePool<KinFollower>("QUICK_SLASH_MOVE", "BOOMERANG_MOVE", "POWER_DANCE_MOVE");
        PippiTempoCombat.RegisterNativePool<ScrollOfBiting>("CHOMP", "CHEW", "MORE_TEETH");
        PippiTempoCombat.RegisterNativePool<SoulNexus>("SOUL_BURN_MOVE", "MAELSTROM_MOVE", "DRAIN_LIFE_MOVE");
        PippiTempoCombat.RegisterNativePool<SkulkingColony>("ZOOM_MOVE", "ZOOM_MOVE_2", "INERTIA_MOVE", "PIERCING_STABS_MOVE");
        PippiTempoCombat.RegisterNativePool<Queen>("OFF_WITH_YOUR_HEAD_MOVE", "EXECUTION_MOVE", "ENRAGE_MOVE");
        PippiTempoCombat.RegisterNativePool<Entomancer>("BEES_MOVE", "SPEAR_MOVE");
        PippiTempoCombat.RegisterNativePool<SludgeSpinner>(allowSame: false, "OIL_SPRAY_MOVE", "SLAM_MOVE", "RAGE_MOVE");
        PippiTempoCombat.RegisterNativePool<TheAdversaryMkOne>(false, "SMASH_MOVE", "BEAM_MOVE", "BARRAGE_MOVE");
        PippiTempoCombat.RegisterNativePool<TheAdversaryMkTwo>(false, "BASH_MOVE", "FLAME_BEAM_MOVE", "BARRAGE_MOVE");
        PippiTempoCombat.RegisterNativePool<TheAdversaryMkThree>(false, "CRASH_MOVE", "FLAME_BEAM_MOVE", "BARRAGE_MOVE");
    }
}
