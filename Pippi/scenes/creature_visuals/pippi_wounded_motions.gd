extends RefCounted

# Texture, shoe anchor, scale, speech portrait crop. All anchors are in source pixels.
const DRAWINGS := {
	&"wounded_die_1": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_1.png"), Vector2(162, 723), 0.283, Rect2(95, 6, 262, 233)],
	&"wounded_die_2": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_2.png"), Vector2(156, 628), 0.283, Rect2(109, 16, 248, 221)],
	&"wounded_die_3": [preload("res://Pippi/images/creature_visuals/pippi/wounded/die_3.png"), Vector2(146, 521), 0.283, Rect2(75, 31, 254, 226)],
}

# Frame numbers use the same 60 FPS timeline as the healthy combat clips and their effects.
const KEYS := {
	&"die": [[0, &"low_health"], [4, &"wounded_die_1"], [33, &"wounded_die_2"], [63, &"wounded_die_3"]],
}

static func pose_for(motion: StringName, frame: int) -> StringName:
	var pose: StringName = &"low_health"
	for key in KEYS.get(motion, []):
		if frame < key[0]:
			break
		pose = key[1]
	return pose
