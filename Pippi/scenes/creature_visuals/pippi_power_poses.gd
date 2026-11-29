extends "res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd"

enum Power {
	BURNING_HEART = 1, BURST, BP_FIFTY, SLASH_ALT, REST_SLIDER, KEY_SEQUENCE, BACKHAND_FLICK, SUPPORTER, COMBO_BREAK, AI_NO_SUKIMA,
	AUTOPILOT, COMPOSURE, EASY, HALF_TIME, HIDDEN, MOD_FORM, NIGHTCORE, NUMBER_ONE, PERFECT, PP_REWORK, SEE_YOU_NEXT_TIME,
	SPUN_OUT, SUDDEN_DEATH, FREEDOM_DIVE, BLUE_ZENITH, GALAXY_COLLAPSE, HARUMACHI, VIBRO,
}

# All actions select registered normal and wounded cels from the combat rig.
const ACTIONS := {
	Power.BURNING_HEART: [0.46, true, false, [[&"power", 8, -9, -2, -4], [&"power", 16, 12, 1, 5], [&"power", 12, 12, 4, 7]]],
	Power.BURST: [0.39, true, false, [[&"power", 14, 1, -2, 2], [&"power", 23, 14, -7, 7], [&"power", 17, 5, 2, 4], [&"power", 22, 12, 0, 6]]],
	Power.BP_FIFTY: [0.54, true, false, [[&"power", 11, -13, 4, -5], [&"power", 23, -5, -17, -2], [&"power", 34, 12, -13, 5]]],
	Power.SLASH_ALT: [0.46, true, false, [[&"power", 11, 3, 1, -4], [&"power", 24, 12, 4, 4], [&"power", 14, 4, 1, -2], [&"power", 23, 15, 4, 6]]],
	Power.REST_SLIDER: [0.66, false, false, [[&"cast", 13, -22, 3, -5], [&"cast", 24, -8, 4, 0], [&"cast", 40, 15, 4, 3], [&"cast", 53, 24, 4, 5]]],
	Power.KEY_SEQUENCE: [0.55, true, false, [[&"power", 8, -6, -5, 1], [&"power", 17, 4, 3, 4], [&"power", 23, 16, 6, 7], [&"power", 18, 8, 1, 2]]],
	Power.BACKHAND_FLICK: [0.49, false, false, [[&"cast", 12, -7, 2, -4], [&"arc", 12, 12, -7, -7], [&"arc", 23, 9, -9, 2], [&"block", 23, -10, 4, -5]]],
	Power.SUPPORTER: [0.61, true, false, [[&"power", 11, -7, -2, -4], [&"power", 31, 4, -12, 4], [&"power", 49, 15, -6, 3], [&"power", 62, 7, 0, 1]]],
	Power.COMBO_BREAK: [0.47, true, false, [[&"power", 12, 17, 1, 4], [&"power", 21, -13, -8, -7], [&"power", 27, -23, -4, -6], [&"power", 19, -8, 2, -2]]],
	Power.AI_NO_SUKIMA: [0.54, true, false, [[&"power", 11, 7, 1, 6], [&"power", 20, 16, -6, 3], [&"power", 38, 9, -15, -4], [&"power", 53, 6, -7, -2]]],
	Power.AUTOPILOT: [0.56, false, false, [[&"cast", 17, -6, 2, -2], [&"cast", 27, 6, 2, 4], [&"cast", 45, 11, -2, 4], [&"cast", 65, 3, 0, 0]]],
	Power.COMPOSURE: [0.62, false, false, [[&"idle", 139, -3, -2, -3], [&"cast", 12, -6, 2, -3], [&"cast", 23, 2, 7, 7], [&"idle", 84, -2, 3, 2]]],
	Power.EASY: [0.57, true, false, [[&"power", 12, 7, 8, 6], [&"power", 23, 12, -2, 6], [&"power", 35, 9, -17, -4], [&"power", 44, 2, -10, -2]]],
	Power.HALF_TIME: [0.57, false, false, [[&"cast", 13, -7, -3, -5], [&"cast", 22, 16, 5, 7], [&"cast", 25, 16, 5, 7], [&"cast", 30, 8, 1, 3]]],
	Power.HIDDEN: [0.58, true, false, [[&"power", 12, -4, -2, -5], [&"power", 26, 8, -8, 8], [&"power", 40, 23, -8, 7], [&"power", 52, 22, -3, 5]]],
	Power.MOD_FORM: [0.62, true, false, [[&"power", 10, -5, 6, -5], [&"power", 16, 9, 2, 8], [&"power", 24, 27, -8, 8], [&"power", 41, 18, -14, 3]]],
	Power.NIGHTCORE: [0.53, true, false, [[&"power", 20, -4, -2, -5], [&"power", 38, 4, -9, -4], [&"power", 48, 11, -17, 4], [&"power", 58, 10, -8, 3]]],
	Power.NUMBER_ONE: [0.52, false, false, [[&"cast", 12, -7, 5, -4], [&"cast", 24, 10, -2, 5], [&"cast", 44, 17, -13, 5], [&"cast", 59, 10, -6, 3]]],
	Power.PERFECT: [0.51, true, false, [[&"power", 10, -8, -2, -4], [&"power", 20, 8, 5, 6], [&"power", 24, 9, 6, 7], [&"power", 34, 4, 0, 1]]],
	Power.PP_REWORK: [0.55, true, false, [[&"power", 11, -4, 4, -5], [&"power", 25, 18, -6, 8], [&"power", 18, 5, 3, 2], [&"power", 30, 17, -7, 5]]],
	Power.SEE_YOU_NEXT_TIME: [0.65, true, false, [[&"power", 15, -3, 0, -3], [&"power", 34, 2, -11, -2], [&"power", 48, 10, -11, 5], [&"power", 57, 7, -6, 0]]],
	Power.SPUN_OUT: [0.64, false, false, [[&"arc", 8, -16, 5, -7], [&"arc", 16, 9, 7, 8], [&"arc", 27, 23, 7, 9], [&"cast", 25, 12, 5, 6]]],
	Power.SUDDEN_DEATH: [0.49, false, false, [[&"cast", 11, -16, -2, -7], [&"cast", 27, 19, 2, 9], [&"cast", 41, 28, -10, 7], [&"cast", 53, 19, -5, 4]]],
	Power.FREEDOM_DIVE: [0.58, false, false, [[&"cast", 12, -8, -5, -5], [&"cast", 49, 10, -12, 5], [&"cast", 28, 25, 4, 10], [&"cast", 23, 12, 4, 6]]],
	Power.BLUE_ZENITH: [0.61, true, false, [[&"power", 13, -8, -2, -6], [&"power", 26, 3, -10, -4], [&"power", 18, 22, 4, 9], [&"power", 20, 13, 2, 5]]],
	Power.GALAXY_COLLAPSE: [0.66, true, false, [[&"power", 11, -11, 1, -6], [&"power", 20, -7, 4, -4], [&"power", 37, 11, -11, 4], [&"power", 53, 25, -13, 6]]],
	Power.HARUMACHI: [0.66, true, false, [[&"power", 9, -7, 3, -5], [&"power", 19, 1, 1, 3], [&"power", 32, 6, -12, 6], [&"power", 49, 5, -14, 4]]],
	Power.VIBRO: [0.54, true, false, [[&"power", 10, 2, 3, 4], [&"power", 17, 6, 4, 6], [&"power", 14, 5, 2, 4], [&"power", 18, 8, 4, 7], [&"power", 14, 6, 2, 5], [&"power", 20, 8, 4, 6], [&"power", 16, 4, 2, 3]]],
}
const RESCUE := [0.63, false, false, [[&"hurt", 19, -24, 9, -9], [&"block", 27, -10, 6, -6], [&"power", 21, 3, -7, 4], [&"power", 42, 10, -17, 4]]]

func acquire(style: int, rescue: bool) -> void:
	start_profile(style, RESCUE if rescue else ACTIONS[style])
	finish()
