extends RefCounted

# Texture, shoe anchor, scale, speech portrait crop. All anchors are in source pixels.
const DRAWINGS := {
	&"wounded_hurt_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/hurt_1.png"), Vector2(124, 712), 0.343, Rect2(94, 2, 207, 194)],
	&"wounded_hurt_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/hurt_2.png"), Vector2(184, 705), 0.343, Rect2(22, 0, 244, 218)],
	&"wounded_hurt_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/hurt_3.png"), Vector2(127, 711), 0.343, Rect2(94, 11, 205, 189)],
	&"wounded_block_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/block_1.png"), Vector2(186, 723), 0.315, Rect2(118, 11, 231, 206)],
	&"wounded_block_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/block_2.png"), Vector2(196, 711), 0.315, Rect2(108, 17, 244, 218)],
	&"wounded_block_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/block_3.png"), Vector2(249, 706), 0.315, Rect2(16, 8, 246, 219)],
	&"wounded_attack_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/attack_1.png"), Vector2(130, 722), 0.326, Rect2(88, 12, 242, 216)],
	&"wounded_attack_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/attack_2.png"), Vector2(153, 725), 0.326, Rect2(117, 5, 225, 201)],
	&"wounded_attack_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/attack_3.png"), Vector2(147, 725), 0.326, Rect2(52, 4, 233, 207)],
	&"wounded_cast_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/cast_1.png"), Vector2(97, 715), 0.36, Rect2(43, 2, 201, 180)],
	&"wounded_cast_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/cast_2.png"), Vector2(114, 716), 0.36, Rect2(62, 3, 199, 177)],
	&"wounded_cast_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/cast_3.png"), Vector2(117, 711), 0.36, Rect2(74, 11, 204, 182)],
	&"wounded_power_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/power_1.png"), Vector2(120, 706), 0.357, Rect2(105, 7, 194, 178)],
	&"wounded_power_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/power_2.png"), Vector2(108, 714), 0.357, Rect2(27, 0, 187, 167)],
	&"wounded_power_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/power_3.png"), Vector2(116, 691), 0.357, Rect2(87, 10, 197, 180)],
	&"wounded_die_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_1.png"), Vector2(162, 723), 0.283, Rect2(95, 6, 262, 233)],
	&"wounded_die_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_2.png"), Vector2(156, 628), 0.283, Rect2(109, 16, 248, 221)],
	&"wounded_die_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_3.png"), Vector2(146, 521), 0.283, Rect2(75, 31, 254, 226)],
}

# Frame numbers use the same 60 FPS timeline as the healthy combat clips and their effects.
const KEYS := {
	&"hurt": [[0, &"low_health"], [2, &"wounded_hurt_1"], [6, &"wounded_hurt_2"], [28, &"wounded_hurt_3"], [44, &"low_health"]],
	&"block": [[0, &"low_health"], [3, &"wounded_block_1"], [12, &"wounded_block_2"], [38, &"wounded_block_3"], [52, &"wounded_block_1"], [58, &"low_health"]],
	&"attack": [[0, &"low_health"], [2, &"wounded_attack_1"], [16, &"wounded_attack_2"], [33, &"wounded_attack_3"], [43, &"wounded_attack_1"], [51, &"low_health"]],
	&"cast": [[0, &"low_health"], [4, &"wounded_cast_1"], [12, &"wounded_cast_2"], [20, &"wounded_cast_3"], [51, &"wounded_cast_2"], [62, &"wounded_cast_1"], [70, &"low_health"]],
	&"power": [[0, &"low_health"], [5, &"wounded_power_1"], [25, &"wounded_power_2"], [58, &"wounded_power_3"], [79, &"wounded_power_1"], [89, &"low_health"]],
	&"die": [[0, &"low_health"], [4, &"wounded_die_1"], [33, &"wounded_die_2"], [63, &"wounded_die_3"]],
}

static func pose_for(motion: StringName, frame: int) -> StringName:
	var pose: StringName = &"low_health"
	for key in KEYS.get(motion, []):
		if frame < key[0]:
			break
		pose = key[1]
	return pose
