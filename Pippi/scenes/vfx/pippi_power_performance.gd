extends RefCounted

const Paint := preload("res://Pippi/scenes/vfx/pippi_deck_particles.gd")
const Path := Paint.Path
const Keys := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const Power := preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const Beat := preload("res://Pippi/scenes/vfx/pippi_power_painting.gd").Beat


static func guard(front: Paint, kind: int, feet: Vector2, collar: Vector2) -> void:
	match kind:
		Power.BURNING_HEART:
			var ember := collar + Vector2(14, 23)
			front.play(&"AmberWake", Path.SKIM, ember + Vector2(49, 65), ember,
				Vector2(112, 67), 0.40, -0.85).scatter(&"WarmFragment", 4)
		Power.SLASH_ALT:
			for side in [-1.0, 1.0]:
				var ankle := feet + Vector2(side * 28, -26)
				var stroke := front.play(&"SlashAlt", Path.CUT, ankle + Vector2(side * 60, -48), ankle,
					Vector2(89, 74), 0.36, side * 0.66, 0.07 if side > 0 else 0.0)
				stroke.mirror = side > 0


static func acquire(front: Paint, back: Paint, kind: int, feet: Vector2, collar: Vector2, wrist: Vector2) -> void:
	var belt := feet + Vector2(0, -112)
	var palm := collar + Vector2(62, 39)
	match kind:
		Power.BURNING_HEART:
			back.play(&"BurningHeart", Path.GATHER, collar + Vector2(0, 57), collar, Vector2(155, 144), 0.57)
			front.play(&"PowerGlint", Path.IMPACT, collar + Vector2(-12, 12), collar, Vector2(65, 65), 0.27, 0.0, 0.28)
		Power.BURST:
			for i in range(3):
				var source := wrist + Vector2(-65 + i * 23, 38 + i * 12)
				front.play(&"Stud", Path.CARRY, source, wrist, Vector2(13, 13), 0.31, 0.0, i * 0.052)
			front.play(&"Burst", Path.IMPACT, wrist, wrist, Vector2(96, 85), 0.32, -0.2, 0.21)
		Power.BP_FIFTY:
			for i in range(3):
				front.play(&"Ticket", Path.TURN, palm + Vector2(8 * i, -16 * i), belt + Vector2(18, 0),
					Vector2(37, 28), 0.48, -0.27, i * 0.077)
		Power.SLASH_ALT:
			for side in [-1.0, 1.0]:
				var heel := feet + Vector2(side * 28, -7)
				front.play(&"SlashAlt", Path.SKIM, heel, heel + Vector2(side * 47, -19),
					Vector2(97, 48), 0.39, 0.0, 0.08 if side > 0 else 0.0).mirror = side < 0
		Power.BACKHAND_FLICK:
			front.play(&"RetrievalCard", Path.TURN, belt + Vector2(88, 44), wrist, Vector2(44, 61), 0.36)
			front.play(&"BackhandFlick", Path.SKIM, wrist, palm + Vector2(38, -27), Vector2(135, 92), 0.38, 0.0, 0.21)
		Power.SUPPORTER:
			front.play(&"RoseMist", Path.SKIM, palm, collar + Vector2(-14, 15), Vector2(41, 58), 0.43)
			front.play(&"PowerGlint", Path.IMPACT, collar, collar, Vector2(67, 48), 0.29, 0.0, 0.36)
		Power.AI_NO_SUKIMA:
			for i in range(3):
				var foot := belt + Vector2(-23 + 22 * i, 22)
				front.play(&"PinkPetal", Path.FALL, collar + Vector2(48 - 23 * i, -16), foot,
					Vector2(25, 30), 0.64, i * 0.4, 0.067 * i)
		Power.AUTOPILOT:
			front.play(&"AutopilotMod", Path.GATHER, palm + Vector2(54, -17), palm,
				Vector2(107, 107), 0.44).opacity = 0.76
		Power.COMPOSURE:
			back.play(&"Composure", Path.RISE, feet - Vector2(0, 23), belt, Vector2(192, 126), 0.68)
		Power.EASY:
			for side in [-1.0, 1.0]:
				front.play(&"EasyMod", Path.SKIM, belt + Vector2(side * 88, 23), collar + Vector2(-21, 17),
					Vector2(47, 53), 0.54, side * 0.3, 0.12 if side > 0 else 0.0).mirror = side > 0
		Power.MOD_FORM:
			for i in range(3):
				var spread := float(i - 1)
				front.play(&"RetrievalCard", Path.TURN, belt, palm + Vector2(spread * 32, absf(spread) * 9),
					Vector2(42, 56), 0.52, spread * 0.36, 0.05 * i)
		Power.NUMBER_ONE:
			back.play(&"NumberOne", Path.RISE, belt, collar + Vector2(0, -78), Vector2(127, 97), 0.62)
		Power.PERFECT:
			for side in [-1.0, 1.0]:
				var wing := back.play(&"Wing", Path.CARRY, collar + Vector2(side * 82, 44), collar + Vector2(side * 8, 32),
					Vector2(48, 36), 0.36, side * 0.38)
				wing.mirror = side < 0.0
			front.play(&"DirectionSpark", Path.IMPACT, collar, collar, Vector2(150, 81), 0.35, 0.0, 0.27)
		Power.PP_REWORK:
			var prism := front.play(&"PpRework", Path.TURN, palm, belt + Vector2(17, 0), Vector2(66, 58), 0.51)
			prism.scatter(&"ColdFragment", 4)
		Power.SEE_YOU_NEXT_TIME:
			back.play(&"SeeYouNextTime", Path.RISE, belt, collar, Vector2(154, 136), 0.65).scatter(&"PinkPetal", 6)
		Power.FREEDOM_DIVE:
			for side in [-1.0, 1.0]:
				var foot := feet + Vector2(side * 24, -8)
				back.play(&"FreedomDive", Path.RISE, foot, foot + Vector2(side * 53, -105),
					Vector2(110, 159), 0.48, side * 0.22).mirror = side < 0.0
		Power.BLUE_ZENITH:
			back.play(&"IceFan", Path.RISE, feet, belt, Vector2(196, 192), 0.61).scatter(&"ColdFragment", 5)
			front.play(&"Sapphire", Path.CARRY, palm + Vector2(12, 7), collar - Vector2(31, 34), Vector2(16, 27), 0.53)
		Power.HARUMACHI:
			for i in range(4):
				var offset := Vector2.from_angle(i * PI * 0.5) * 79.0
				front.play(&"Leaf", Path.CARRY, belt + offset, collar - Vector2(26, 44), Vector2(30, 29), 0.49, i * PI * 0.5, i * 0.043)
		Power.VIBRO:
			for i in range(5):
				front.play(&"Vibro", Path.CUT, wrist, palm + Vector2(30, (i - 2) * 9), Vector2(120, 49),
					0.19, 0.0, i * 0.075).opacity = 0.62


static func finger_key(front: Paint, fingertip: Vector2, middle: bool) -> void:
	var base := fingertip + Vector2(0, 26 if middle else 21)
	front.play(&"Switch", Path.PRESS, base, base + Vector2(0, 2), Vector2.ONE * 21, 0.29)
	front.play(&"KeyX" if middle else &"KeyZ", Path.PRESS, base - Vector2(0, 16),
		base - Vector2(0, 4), Vector2(32, 29), 0.34, -0.10 if middle else 0.08)


# Inputs arrive before the next card's pose. The switches unfold from the
# lit pleat so the player can keep both hands free for that card's action.
static func key_pair(canvas: Node2D, hem: Vector2, now: float, taps: Array[Vector2]) -> void:
	if taps.is_empty():
		return
	var current: Vector2 = taps.back()
	var age := now - current.x
	var opened := smoothstep(0.0, 0.068, now - taps[0].x) * (1.0 - smoothstep(0.35, 0.55, age))
	if opened <= 0.001:
		return
	var root := hem + Vector2((current.y - 1.0) * 17.0, 0)
	var dock := hem + Vector2(80, 11) * opened
	var axis := dock - root
	var link := Vector2(axis.length() + 16.0, 19.0 + 11.0 * sin(PI * opened))
	Keys.stamp(canvas, &"DirectionSpark", root.lerp(dock, 0.5), link, axis.angle(), 0.74 * opened)
	var flow := smoothstep(0.08, 0.33, age)
	Keys.stamp(canvas, &"PowerGlint", dock.lerp(root, flow), Vector2(39, 32), age * 5.0, opened)
	for k in range(2):
		var t := 1.0
		for tap in taps:
			if (tap.y == 2.0) == (k == 1):
				t = now - tap.x
		var press := smoothstep(0.025, 0.098, t) * (1.0 - smoothstep(0.14, 0.25, t))
		var impact := smoothstep(0.046, 0.103, t) * (1.0 - smoothstep(0.13, 0.34, t))
		var rebound := sin((t - 0.17) * 31.0) * exp(-11.0 * maxf(0.0, t - 0.17)) if t > 0.17 else 0.0
		var slot := dock + Vector2(-18 if k == 0 else 18, 3 * k) * opened
		var turn := 0.12 + (1.0 - opened) * (0.53 if k == 1 else -0.53)
		var cap := slot - Vector2(0, (16.0 - 13.0 * press + 5.0 * rebound) * opened)
		var alpha := opened * (0.57 if t > 0.5 else 1.0)
		Keys.stamp(canvas, &"Switch", slot, Vector2(30, 27) * opened, turn, alpha)
		Keys.stamp(canvas, &"KeyX" if k == 1 else &"KeyZ", cap, Vector2(39, 35 - 4 * press) * opened, turn, alpha)
		if impact <= 0.001:
			continue
		Keys.stamp(canvas, &"PowerGlint", slot, Vector2(68, 26), turn, impact * opened)
		var count := 6 if current.y == 3.0 else 3
		for i in range(count):
			var angle := -PI + (i + 0.5) * PI / count
			var offset := Vector2.from_angle(angle) * (12.0 + 170.0 * maxf(0.0, t - 0.09))
			Keys.stamp(canvas, &"PinkPetal" if k == 1 else &"ColdFragment", slot + offset,
				Vector2(9, 13), angle + 6.0 * t, impact * opened)


static func trigger(front: Paint, kind: int, cue: int, source: Vector2, target: Vector2) -> void:
	match kind:
		Power.BURST:
			if cue == Beat.TRIGGER:
				front.play(&"DirectionSpark", Path.CUT, source, source + Vector2(22, -8), Vector2(64, 43), 0.18)
				front.play(&"Burst", Path.IMPACT, target, target, Vector2(98, 79), 0.22).opacity = 0.77
		Power.BURNING_HEART:
			if cue == Beat.TRIGGER:
				front.play(&"BurningHeart", Path.IMPACT, source, source - Vector2(0, 18), Vector2(82, 79), 0.35).opacity = 0.76
		Power.AI_NO_SUKIMA:
			if cue == Beat.TRIGGER:
				front.play(&"PinkPetal", Path.CARRY, source, source + Vector2(58, -64), Vector2(27, 23), 0.41)
		Power.BACKHAND_FLICK:
			if cue == Beat.TRIGGER:
				front.play(&"BackhandFlick", Path.SKIM, source, source + Vector2(82, -17), Vector2(110, 87), 0.33)
		Power.NUMBER_ONE:
			if cue == Beat.TRIGGER:
				front.play(&"TurnStar", Path.RISE, source, source + Vector2(-44, -32), Vector2(64, 52), 0.29)
		Power.EASY:
			if cue == Beat.RESCUE:
				front.play(&"EasyMod", Path.ORBIT, source, source, Vector2(127, 124), 0.56).scatter(&"Leaf", 5)
		Power.SEE_YOU_NEXT_TIME:
			if cue == Beat.TRIGGER:
				front.play(&"PinkPetal", Path.RISE, source, source + Vector2(-47, -64), Vector2(42, 38), 0.56)
		Power.FREEDOM_DIVE:
			if cue == Beat.TRIGGER:
				front.play(&"FreedomDive", Path.RISE, source, source + Vector2(0, -56), Vector2(100, 98), 0.36)
		Power.KEY_SEQUENCE:
			if cue == Beat.ENERGY or cue == Beat.DRAW:
				var to := source + (target - source).limit_length(219.0)
				front.play(&"TurnStar" if cue == Beat.ENERGY else &"RetrievalCard", Path.CARRY,
					source, to, Vector2(41, 44), 0.38)
