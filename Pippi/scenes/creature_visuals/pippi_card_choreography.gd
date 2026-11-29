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
	Style.TOUCH: [&"cast", Vector4(15,-7,-7,-6), Vector4(30,39,0,8), Vector4(49,19,0,2)],
	Style.OOPARTS: [&"power", Vector4(29,-8,1,-6), Vector4(49,14,-9,5), Vector4(68,8,0,1)],
	Style.HARD_ROCK: [&"arc", Vector4(11,-25,0,-8), Vector4(22,108,-3,12), Vector4(35,78,0,4)],
	Style.SIDE_TO_SIDE: [&"hop", Vector4(12,-34,-10,-8), Vector4(21,94,-7,11), Vector4(34,47,0,2)],
	Style.OVERAIM: [&"tap", Vector4(11,-24,0,-9), Vector4(21,146,-4,13), Vector4(34,112,0,5)],
	Style.PEN_PRY: [&"arc", Vector4(10,5,8,7), Vector4(19,67,-18,-9), Vector4(33,53,0,-3)],
	Style.JUMP: [&"hop", Vector4(13,29,-42,-6), Vector4(18,166,-34,11), Vector4(31,127,0,3)],
	Style.FULL_SCREEN_JUMP: [&"hop", Vector4(13,9,-57,-9), Vector4(18,121,-61,10), Vector4(32,85,0,3)],
	Style.REPEAT_SLIDER: [&"cast", Vector4(14,-13,0,-6), Vector4(25,46,0,9), Vector4(44,17,0,0)],
	Style.RAPID: [&"tap", Vector4(10,-8,0,-5), Vector4(19,36,-2,8), Vector4(23,17,0,-2)],
	Style.HIGH_AR: [&"tap", Vector4(7,-9,0,-4), Vector4(18,75,-2,11), Vector4(30,50,0,2)],
	Style.OPENER: [&"cast", Vector4(12,-10,0,-5), Vector4(25,38,-1,5), Vector4(46,14,0,0)],
	Style.ENDING_SPIKE: [&"hop", Vector4(13,5,-14,-9), Vector4(23,117,1,13), Vector4(32,81,3,6)],
	Style.FARM_PP: [&"cast", Vector4(13,-3,0,-5), Vector4(29,53,-1,7), Vector4(57,17,0,-3)],
	Style.COMBO_X2: [&"arc", Vector4(10,-16,0,-7), Vector4(20,79,-3,11), Vector4(32,52,0,3)],
	Style.FINGER_SWITCH: [&"cast", Vector4(16,-6,0,-7), Vector4(26,36,-4,7), Vector4(36,18,0,-3)],
	Style.FINGERLOCK: [&"tap", Vector4(12,-8,0,-6), Vector4(20,65,1,11), Vector4(29,40,0,2)],
	Style.AIM_LOCK: [&"tap", Vector4(11,3,0,-4), Vector4(18,78,-2,8), Vector4(42,32,0,-2)],
	Style.MAP_BOUNTY: [&"cast", Vector4(14,-5,-2,-5), Vector4(32,54,0,8), Vector4(52,20,0,2)],
	Style.DAIDAI_GENOME: [&"arc", Vector4(10,-19,0,-8), Vector4(22,99,-5,12), Vector4(37,67,0,3)],
	Style.STRIKE: [&"tap", Vector4(10,-11,0,-5), Vector4(18,59,0,7), Vector4(31,32,0,2)],
	Style.COMBO: [&"tap", Vector4(10,-14,0,-7), Vector4(21,83,-3,10), Vector4(32,49,0,2)],
}

const ALTERNATES := {
	Style.SIDE_TO_SIDE: [&"hop", Vector4(12,24,-11,7), Vector4(21,61,-8,-11), Vector4(34,40,0,-1)],
	Style.FULL_SCREEN_JUMP: [&"hop", Vector4(13,64,-42,9), Vector4(19,118,-33,-11), Vector4(34,73,0,-4)],
	Style.REPEAT_SLIDER: [&"cast", Vector4(15,15,0,6), Vector4(39,27,0,-10), Vector4(46,12,0,0)],
	Style.RAPID: [&"tap", Vector4(9,-6,0,4), Vector4(22,28,-2,-7), Vector4(25,10,0,1)],
	Style.COMBO_X2: [&"hop", Vector4(13,7,-25,-7), Vector4(20,113,-15,13), Vector4(34,56,0,4)],
	Style.FINGER_SWITCH: [&"cast", Vector4(16,-8,0,5), Vector4(37,25,-4,-8), Vector4(45,14,0,3)],
	Style.STRIKE: [&"arc", Vector4(10,-17,0,-7), Vector4(19,70,-6,10), Vector4(32,39,0,3)],
}

const STRIKE_HOP := [&"hop", Vector4(13,1,-24,-5), Vector4(18,65,-4,9), Vector4(33,32,0,3)]


static func keys_for(style: int, beat: int) -> Array:
	if style == Style.STRIKE and beat == 2:
		return STRIKE_HOP
	if beat % 2 == 1 and ALTERNATES.has(style):
		return ALTERNATES[style]
	return MOTIONS[style]


static func windup(style: int, keys: Array, age: float) -> Vector4:
	var ready: Vector4 = keys[1]
	var impact: Vector4 = keys[2]
	var prepare := 0.13 if style == Style.HIGH_AR else 0.19
	var plant := smoothstep(0.20, 0.31, age)
	return Vector4.ZERO.lerp(ready, smoothstep(0.0, prepare, age)).lerp(impact, 0.86 * plant)


static func follow_through(style: int, keys: Array, entry: Vector4, age: float) -> Vector4:
	var impact: Vector4 = keys[2]
	var release: Vector4 = keys[3]
	var travel := smoothstep(0.0, 0.058, age)
	var settle := smoothstep(0.065, 0.20 if style == Style.RAPID else 0.23, age)
	return entry.lerp(impact, travel).lerp(release, settle)
