extends RefCounted

# The IDs are shared with PippiSignatureAttack. These are visual beats, not effects on the cards.
enum Style {
	TOUCH = 6, OOPARTS, HARD_ROCK, SIDE_TO_SIDE, OVERAIM, PEN_PRY,
	JUMP, FULL_SCREEN_JUMP, REPEAT_SLIDER, RAPID, HIGH_AR, OPENER, ENDING_SPIKE, FARM_PP,
	COMBO_X2, FINGER_SWITCH, FINGERLOCK, AIM_LOCK, MAP_BOUNTY, DAIDAI_GENOME, STRIKE, COMBO, OVERAIM_BOUNCE
}

# Each key is the drawn frame, horizontal and vertical movement in game units, and lean in degrees.
# Translation and lean are applied to the whole cel, with the shoes as the pivot.
const MOTIONS := {
	Style.TOUCH: [&"key_left", Vector4(0,0,0,0), Vector4(0,0,0,0), Vector4(0,0,0,0)],
	Style.OOPARTS: [&"power", Vector4(29,-8,1,-6), Vector4(49,14,-9,5), Vector4(68,8,0,1)],
	Style.HARD_ROCK: [&"arc", Vector4(11,-25,0,-8), Vector4(22,108,-3,12), Vector4(35,78,0,4)],
	Style.SIDE_TO_SIDE: [&"reach", Vector4(0,0,0,-4), Vector4(0,0,0,3), Vector4(0,0,0,-1)],
	Style.OVERAIM: [&"tap", Vector4(11,-24,0,-9), Vector4(21,146,-4,13), Vector4(34,112,0,5)],
	Style.PEN_PRY: [&"cast", Vector4(19,0,0,3), Vector4(30,0,0,4), Vector4(45,0,0,-3)],
	Style.JUMP: [&"hop", Vector4(7,29,-42,-6), Vector4(18,166,-34,11), Vector4(43,127,0,3)],
	Style.FULL_SCREEN_JUMP: [&"brace_open", Vector4(0,-6,0,-5), Vector4(0,58,-39,7), Vector4(0,22,0,-2)],
	Style.REPEAT_SLIDER: [&"cast", Vector4(16,-11,0,-5), Vector4(41,39,0,6), Vector4(46,20,0,2)],
	Style.RAPID: [&"tap", Vector4(9,-12,0,-5), Vector4(19,42,0,6), Vector4(24,21,0,1)],
	Style.HIGH_AR: [&"reach", Vector4(0,0,0,0), Vector4(0,0,0,3), Vector4(0,0,0,-1)],
	Style.OPENER: [&"cast", Vector4(12,0,0,-2), Vector4(27,0,0,3), Vector4(46,0,0,0)],
	Style.ENDING_SPIKE: [&"release", Vector4(0,0,0,-2), Vector4(0,0,0,4), Vector4(0,0,0,1)],
	Style.FARM_PP: [&"cast", Vector4(13,-3,0,-5), Vector4(29,53,-1,7), Vector4(57,17,0,-3)],
	Style.COMBO_X2: [&"point", Vector4(0,0,0,-3), Vector4(0,0,0,3), Vector4(0,0,0,2)],
	Style.FINGER_SWITCH: [&"key_left", Vector4(0,-5,0,-3), Vector4(0,16,0,5), Vector4(0,9,0,1)],
	Style.FINGERLOCK: [&"tap", Vector4(12,-8,0,-6), Vector4(20,65,1,11), Vector4(29,40,0,2)],
	Style.AIM_LOCK: [&"cast", Vector4(18,0,0,-4), Vector4(30,0,0,3), Vector4(37,0,0,0)],
	Style.MAP_BOUNTY: [&"cast", Vector4(14,-5,-2,-5), Vector4(32,54,0,8), Vector4(52,20,0,2)],
	Style.DAIDAI_GENOME: [&"arc", Vector4(10,-19,0,-8), Vector4(22,99,-5,12), Vector4(37,67,0,3)],
	Style.COMBO: [&"combo_ready", Vector4(0,-9,0,-4), Vector4(0,17,0,6), Vector4(0,3,0,0)],
}

const ALTERNATES := {
	Style.SIDE_TO_SIDE: [&"palm_guard", Vector4(0,0,0,2), Vector4(0,0,0,-3), Vector4(0,0,0,0)],
	Style.REPEAT_SLIDER: [&"cast", Vector4(46,20,0,3), Vector4(23,-14,0,-5), Vector4(17,-9,0,-2)],
	Style.RAPID: [&"tap", Vector4(23,15,0,2), Vector4(13,-6,0,-3), Vector4(10,-11,0,-4)],
	Style.COMBO_X2: [&"release", Vector4(0,0,0,2), Vector4(0,0,0,3), Vector4(0,0,0,0)],
	Style.FINGER_SWITCH: [&"key_right", Vector4(0,9,0,1), Vector4(0,-9,0,-4), Vector4(0,-3,0,-1)],
	Style.FULL_SCREEN_JUMP: [&"open_hands", Vector4(0,4,0,2), Vector4(0,-9,0,-5), Vector4(0,0,0,0)],
}

# A quick thrust, a low-to-high cut and an airborne downstroke.
const STRIKES := [
	[&"tap", Vector4(8,-9,0,-4), Vector4(18,53,0,5), Vector4(31,23,0,1)],
	[&"arc", Vector4(8,-14,0,-6), Vector4(18,78,0,6), Vector4(29,35,0,2)],
	[&"hop", Vector4(6,15,-21,-5), Vector4(19,96,-20,7), Vector4(43,66,0,2)],
]

# Opening, hit and follow-through drawings. An empty entry uses the attack sheet in the motion key.
const POSES := {
	Style.TOUCH: [&"key_right", &"key_left", &"key_left"],
	Style.OOPARTS: [&"gather", &"palm_guard", &"offer"],
	Style.HARD_ROCK: [&"block", &"arc", &"arc"],
	Style.SIDE_TO_SIDE: [&"gather", &"reach", &"brace_open"],
	Style.OVERAIM: [&"fist", &"release", &"catch"],
	Style.PEN_PRY: [&"", &"", &""],
	Style.JUMP: [&"", &"", &""],
	Style.FULL_SCREEN_JUMP: [&"", &"open_hands", &"brace_open"],
	Style.REPEAT_SLIDER: [&"", &"", &""],
	Style.RAPID: [&"", &"", &""],
	Style.HIGH_AR: [&"reach", &"point", &"fist"],
	Style.OPENER: [&"gather", &"cast", &"offer"],
	Style.ENDING_SPIKE: [&"reach", &"release", &"brace_open"],
	Style.FARM_PP: [&"cast", &"cast", &"offer"],
	Style.COMBO_X2: [&"point", &"release", &"release"],
	Style.FINGERLOCK: [&"reach", &"fist", &"brace_open"],
	Style.AIM_LOCK: [&"", &"", &""],
	Style.MAP_BOUNTY: [&"gather", &"cast", &"catch"],
	Style.DAIDAI_GENOME: [&"", &"", &"open_hands"],
	Style.STRIKE: [&"", &"", &""],
	Style.COMBO: [&"combo_ready", &"combo_contact", &"gather"],
}

static func pose_for(style: int, beat: int, phase: int, fallback: StringName) -> StringName:
	if style == Style.TOUCH and beat % 2 == 1:
		return &"key_left" if phase == 0 else &"key_right"
	if style == Style.FINGER_SWITCH:
		var right := (beat % 2 == 0) == (phase != 0)
		return &"key_right" if right else &"key_left"
	if style == Style.FULL_SCREEN_JUMP and beat % 2 == 1:
		return [&"open_hands", &"brace_open", &"gather"][phase]
	if style == Style.SIDE_TO_SIDE and beat % 2 == 1:
		return [&"brace_open", &"release", &"palm_guard"][phase]
	if style == Style.COMBO_X2 and beat > 0:
		return [&"release", &"open_hands", &"brace_open"][phase]
	var clip: StringName = POSES[style][phase]
	return fallback if clip == &"" else clip


static func keys_for(style: int, beat: int) -> Array:
	if style == Style.STRIKE:
		return STRIKES[beat % STRIKES.size()]
	if beat % 2 == 1 and ALTERNATES.has(style):
		return ALTERNATES[style]
	return MOTIONS[style]


static func windup(style: int, keys: Array, progress: float) -> Vector4:
	var ready: Vector4 = keys[1]
	var impact: Vector4 = keys[2]
	var load := 0.58
	if style in [Style.RAPID, Style.OPENER, Style.HIGH_AR, Style.FINGER_SWITCH]:
		load = 0.47
	# The hit event belongs at the end of the swing, not at its beginning.
	var start := Vector4.ZERO.lerp(ready, smoothstep(0.0, load, progress))
	return start.lerp(impact, smoothstep(load - 0.08, 1.02, progress))


static func follow_through(keys: Array, entry: Vector4, age: float, duration: float) -> Vector4:
	var impact: Vector4 = keys[2]
	var release: Vector4 = keys[3]
	var t := age / duration
	var follow := entry.lerp(impact, smoothstep(0.0, 0.26, t))
	return follow.lerp(release, smoothstep(0.13, 1.0, t))
