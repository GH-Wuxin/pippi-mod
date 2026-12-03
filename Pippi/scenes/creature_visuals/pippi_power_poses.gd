extends "res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd"

enum Power {
	BURNING_HEART = 1, BURST, BP_FIFTY, SLASH_ALT, REST_SLIDER, KEY_SEQUENCE, BACKHAND_FLICK, SUPPORTER, COMBO_BREAK, AI_NO_SUKIMA,
	AUTOPILOT, COMPOSURE, EASY, HALF_TIME, HIDDEN, MOD_FORM, NIGHTCORE, NUMBER_ONE, PERFECT, PP_REWORK, SEE_YOU_NEXT_TIME,
	SPUN_OUT, SUDDEN_DEATH, FREEDOM_DIVE, BLUE_ZENITH, GALAXY_COLLAPSE, HARUMACHI, VIBRO,
}

# All actions select registered normal and wounded cels from the combat rig.
const ACTIONS := {
	Power.BURNING_HEART: [0.58, true, false, [[&"gather", 0, 0, 0, -1], [&"gather", 0, 0, 0, -1], [&"open_hands", 0, 0, 0, 2], [&"gather", 0, 0, 0, 0]]],
	Power.BURST: [0.62, true, false, [[&"gather", 0, -3, 1, -3], [&"gather", 0, -1, 3, -1], [&"brace_open", 0, 2, 2, 1], [&"combo_ready", 0, 6, 3, 2], [&"fist", 0, 4, 0, 1]]],
	Power.BP_FIFTY: [0.57, true, false, [[&"offer", 0, -7, 1, -5], [&"catch", 0, 7, -5, 3], [&"gather", 0, 8, 2, 5], [&"offer", 0, 5, 1, 1]]],
	Power.SLASH_ALT: [0.57, true, false, [[&"brace_open", 0, -9, 3, -4], [&"pedal", 0, 5, 3, 2], [&"pedal", 0, 8, 3, 4], [&"brace_open", 0, 1, 1, -2], [&"palm_guard", 0, 7, 2, 1]]],
	Power.REST_SLIDER: [0.72, false, false, [[&"cast", 13, -27, 5, -6], [&"cast", 23, -18, 8, -1], [&"cast", 40, 12, 9, 5], [&"cast", 51, 30, 9, 7], [&"block", 50, 12, 4, 1]]],
	Power.KEY_SEQUENCE: [0.61, true, false, [[&"key_left", 0, 1, 3, -4], [&"key_right", 0, 8, 5, 2], [&"key_left", 0, 2, 4, -2], [&"palm_guard", 0, 7, 2, 1]]],
	Power.BACKHAND_FLICK: [0.59, true, false, [[&"fist", 0, -18, 3, -7], [&"reach", 0, 5, 1, 0], [&"release", 0, 23, -4, 6], [&"catch", 0, -15, 2, -7], [&"fist", 0, -6, 1, -1]]],
	Power.SUPPORTER: [0.65, true, false, [[&"offer", 0, -8, 3, -4], [&"catch", 0, 1, -4, -1], [&"gather", 0, 1, 3, 1], [&"gather", 0, 0, 1, 0], [&"brace_open", 0, 3, 0, 1]]],
	Power.COMBO_BREAK: [0.61, true, false, [[&"gather", 0, 0, 0, 0], [&"fist", 0, 0, 0, -2], [&"gather", 0, 0, 0, 0]]],
	Power.AI_NO_SUKIMA: [0.62, true, false, [[&"brace_open", 0, -4, 3, -3], [&"gather", 0, -1, 4, -2], [&"offer", 0, 3, 3, -1], [&"open_hands", 0, 5, -2, 3], [&"brace_open", 0, 2, 1, 0]]],
	Power.AUTOPILOT: [0.63, true, false, [[&"fist", 0, -10, 1, -4], [&"reach", 0, 4, 2, 1], [&"point", 0, 24, -9, 7], [&"point", 0, 28, -9, 7], [&"brace_open", 0, 7, 2, 0]]],
	Power.COMPOSURE: [0.81, true, false, [[&"brace_open", 0, -3, 3, -3], [&"gather", 0, -3, 5, -2], [&"gather", 0, -2, 7, -1], [&"gather", 0, -1, 7, 0], [&"offer", 0, 2, 3, 1], [&"gather", 0, 1, 2, 0]]],
	Power.EASY: [0.62, true, false, [[&"brace_open", 0, 3, 4, -3], [&"palm_guard", 0, 17, -1, 6], [&"open_hands", 0, 8, -9, -3], [&"offer", 0, 1, 0, 0]]],
	Power.HALF_TIME: [0.76, true, false, [[&"gather", 0, -3, 1, -2], [&"offer", 0, 3, 2, 1], [&"catch", 0, 6, -2, 2], [&"offer", 0, 3, 0, 0], [&"gather", 0, -3, 1, -1]]],
	Power.HIDDEN: [0.70, true, false, [[&"startled", 0, 0, 0, -2], [&"open_hands", 0, 0, 0, -4], [&"open_hands", 0, 0, 0, -2], [&"brace_open", 0, 0, 0, 2], [&"gather", 0, 0, 0, 0]]],
	Power.MOD_FORM: [0.66, true, false, [[&"offer", 0, -11, -3, -4], [&"open_hands", 0, 8, -7, 6], [&"reach", 0, 24, -8, 3], [&"point", 0, 29, -4, 4], [&"catch", 0, 16, -2, 0]]],
	Power.NIGHTCORE: [0.62, true, false, [[&"open_hands", 0, -5, 0, -2], [&"catch", 0, 6, -4, 3], [&"catch", 0, 13, -4, 4], [&"open_hands", 0, 11, -2, 4], [&"offer", 0, 2, 0, 1]]],
	Power.NUMBER_ONE: [0.54, true, false, [[&"fist", 0, -11, 3, -3], [&"reach", 0, 6, -1, 5], [&"release", 0, 15, -13, 10], [&"offer", 0, 10, -4, 1]]],
	Power.PERFECT: [0.73, true, false, [[&"offer", 0, -3, 1, -2], [&"open_hands", 0, 0, -3, 1], [&"gather", 0, 1, 2, 1], [&"gather", 0, 0, 0, 0], [&"brace_open", 0, 0, 0, -1]]],
	Power.PP_REWORK: [0.62, true, false, [[&"open_hands", 0, -12, 0, -3], [&"key_right", 0, 9, 4, 6], [&"key_left", 0, 4, 3, 3], [&"reach", 0, 27, -5, 8], [&"catch", 0, 16, 0, 2]]],
	Power.SEE_YOU_NEXT_TIME: [0.76, true, false, [[&"gather", 0, -7, 2, -3], [&"offer", 0, 1, -2, -1], [&"lower_hands", 0, 6, -4, 2], [&"reach", 0, 9, -5, 3], [&"offer", 0, 4, -2, 1]]],
	Power.SPUN_OUT: [0.71, true, false, [[&"point", 0, -2, 2, -2], [&"pedal", 0, 6, 4, 3], [&"pedal", 0, 14, 5, 8], [&"release", 0, 10, 1, 4], [&"catch", 0, 6, 0, 1], [&"brace_open", 0, -1, 0, -1]]],
	Power.SUDDEN_DEATH: [0.68, true, false, [[&"startled", 0, -14, 0, -6], [&"brace_open", 0, -10, 5, -5], [&"combo_ready", 0, 3, 2, -3], [&"reach", 0, 17, 1, 7], [&"fist", 0, 7, 2, 1]]],
	Power.FREEDOM_DIVE: [0.69, false, false, [[&"hop", 3, -5, 1, -3], [&"hop", 9, -7, 1, -6], [&"hop", 14, 13, -65, -4], [&"hop", 18, 72, -32, 11], [&"block", 25, 49, 6, 10], [&"block", 47, 20, 3, 2]]],
	Power.BLUE_ZENITH: [0.66, true, false, [[&"gather", 0, -7, 7, -6], [&"offer", 0, 3, -5, -2], [&"catch", 0, 10, -14, 0], [&"point", 0, 22, -9, 7], [&"offer", 0, 9, 0, 1]]],
	Power.GALAXY_COLLAPSE: [0.79, true, false, [[&"gather", 0, -12, 8, -6], [&"open_hands", 0, 1, 2, 0], [&"power", 37, 11, -20, 3], [&"power", 53, 18, -24, 5], [&"power", 73, 16, -13, 3], [&"open_hands", 0, 11, -6, 2]]],
	Power.HARUMACHI: [0.84, true, false, [[&"offer", 0, -4, -3, -3], [&"lower_hands", 0, 0, 1, 0], [&"bend_knees", 0, 7, 3, 3], [&"reach_down", 0, 13, 7, 4], [&"reach_down", 0, 14, 8, 4], [&"bend_knees", 0, 9, 4, 3], [&"gather", 0, 4, 1, 1], [&"offer", 0, 8, -2, 3]]],
	Power.VIBRO: [0.52, true, false, [[&"key_left", 0, 3, 4, 4], [&"key_right", 0, 8, 5, 7], [&"key_left", 0, 7, 4, 5], [&"key_right", 0, 10, 4, 8], [&"key_left", 0, 7, 4, 5], [&"key_right", 0, 11, 4, 8], [&"key_left", 0, 7, 3, 4]]],
}
const RESCUE := [0.69, true, false, [[&"hurt", 4, -7, 2, -4], [&"hurt", 10, -22, 8, -9], [&"hurt", 23, -22, 8, -8], [&"hurt", 43, -15, 5, -5], [&"brace_open", 0, -10, 5, -6], [&"palm_guard", 0, 8, 0, 4], [&"gather", 0, 4, 1, 0]]]
const COMBO_RECOVERY := [0.60, true, false, [[&"startled", 0, 0, 0, -4], [&"brace_open", 0, 0, 0, -2],
	[&"gather", 0, 0, 0, 0], [&"brace_open", 0, 0, 0, 1]]]

func acquire(style: int, rescue: bool) -> void:
	var profile: Array = ACTIONS[style]
	if rescue:
		profile = COMBO_RECOVERY if style == Power.COMBO_BREAK else RESCUE
	start_profile(style, profile)
	finish()
