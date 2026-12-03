extends RefCounted

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const Power := preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const Beat := preload("res://Pippi/scenes/vfx/pippi_power_painting.gd").Beat
const Ink := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const ICE := Color("#91d9f6")
const TEAL := Color("#8deed6")
const CORAL := Color("#ff9a79")
const SUN := Color("#ffda8e")
const MINT := Color("#bdeda0")
const ROSE := Color("#f2a3c7")
const LILAC := Color("#c3a6fa")
const PAPER := Color("#fff3db")


static func draws(kind: int, cue: int) -> bool:
	match kind:
		Power.BURNING_HEART, Power.BURST, Power.SLASH_ALT, Power.BACKHAND_FLICK, Power.AI_NO_SUKIMA, \
				Power.AUTOPILOT, Power.COMPOSURE, Power.NUMBER_ONE, Power.FREEDOM_DIVE, Power.SEE_YOU_NEXT_TIME, Power.VIBRO:
			return cue == Beat.TRIGGER
		Power.KEY_SEQUENCE, Power.GALAXY_COLLAPSE, Power.COMBO_BREAK:
			return cue == Beat.ENERGY or cue == Beat.DRAW
		Power.EASY: return cue == Beat.RESCUE
		Power.MOD_FORM: return cue == Beat.SELECT
		Power.PERFECT: return cue == Beat.SPENT
	return false


static func draw_beat(canvas: Node2D, kind: int, cue: int, origin: Vector2, target: Vector2,
		t: float, value: int) -> void:
	var cover := smoothstep(0.0, 0.08, t) * (1.0 - smoothstep(0.57, 1.0, t))
	var ease_out := 1.0 - pow(1.0 - t, 2.4)
	match kind:
		Power.BURNING_HEART:
			for side in [-1.0, 1.0]:
				var from := origin + Vector2(9 * side, 16)
				var middle := origin + Vector2(33 * side, 2)
				var to := origin + Vector2(22 * side, -47)
				var hue := SUN if side > 0.0 and value > 1 else CORAL
				Ink.trail(canvas, from, middle, to, 0.18 + 1.28 * t, 0.46, 8, Color(hue, cover))
		Power.BURST:
			var axis := origin.direction_to(target)
			var elbow := origin - axis * 17 + Vector2(0, 7)
			var curl := origin + axis * 60 + Vector2(0, -15)
			Ink.trail(canvas, elbow, origin + Vector2(16, -29), curl, 0.26 + 1.67 * t, 0.49, 5.9, Color(CORAL, cover * 0.82))
			for index in range(3):
				var lip := target + axis.orthogonal() * ((index - 1) * 13.0)
				var from := lip - axis * (63.0 + index * 7.0)
				var to := lip + axis.rotated(-0.34 + index * 0.19) * 61.0
				Ink.trail(canvas, from, lip - Vector2(0, 14), to, 0.4 + t * 1.24 - index * 0.06, 0.43,
					7.6 - index * 1.6, Color(CORAL.lerp(PAPER, index * 0.38), cover))
		Power.SLASH_ALT:
			for index in range(2):
				var p := origin + Vector2(26.0 * (index * 2 - 1), -1)
				var beat := t * 1.35 - index * 0.29
				var direction := float(index * 2 - 1)
				var to := p + Vector2(70.0 * direction, -12)
				Ink.trail(canvas, p, p + Vector2(33.0 * direction, 13), to, beat, 0.44, 9.0,
					Color(ROSE if index == 0 else TEAL, cover))
		Power.BACKHAND_FLICK:
			var from := target if target.distance_to(origin) < 580.0 else origin + origin.direction_to(target) * 248.0
			var to := origin + Vector2(24, -32)
			var hinge := from.lerp(to, 0.53) + Vector2(44, -73)
			Ink.trail(canvas, from, hinge, to, 0.10 + 1.18 * ease_out, 0.42, 11.0, Color(ICE, cover))
			var sheet := Ink.curve_point(from, hinge, to, minf(1.0, ease_out + 0.10))
			_page(canvas, sheet, -1.12 + ease_out * 2.6, Color(ICE, cover * 0.89), 25)
		Power.AI_NO_SUKIMA:
			var to := origin.lerp(target, 0.48)
			for index in range(3):
				var start := origin + Vector2(-17 + index * 10, index * 2)
				Ink.trail(canvas, start, start + Vector2(21, -48 - index * 5), to + Vector2(5 * index, -14),
					0.17 + ease_out - index * 0.15, 0.37, 5.7, Color(CORAL.lerp(SUN, index * 0.24), cover))
		Power.AUTOPILOT:
			var ray := origin.direction_to(target)
			var from := target - ray * minf(205.0, origin.distance_to(target))
			var approach := smoothstep(0.0, 0.48, t)
			Ink.trail(canvas, from, from.lerp(target, 0.52) + Vector2(0, -9), target,
				0.18 + 1.18 * approach, 0.43, 5.1, Color(TEAL, cover))
			for j in range(4):
				var radial := Vector2.from_angle(PI / 4.0 + j * PI / 2.0)
				var point := target + radial * lerpf(54.0, 28.0, approach)
				canvas.draw_line(point, point + radial * 10.0, Color(PAPER, cover), 2.8, true)
		Power.KEY_SEQUENCE:
			var to := _short_target(origin, target, 220.0)
			for j in range(3):
				var from := origin + Vector2((j - 1) * 12, -5)
				var bend := from.lerp(to, 0.55) + Vector2(13 * j, -36 - 8 * j)
				Ink.trail(canvas, from, bend, to, 0.28 + 1.2 * t - 0.14 * j, 0.38, 5.5,
					Color(SUN if cue == Beat.ENERGY else ICE, cover))
		Power.COMBO_BREAK:
			var to := _short_target(origin, target, 215.0)
			var curve := origin.lerp(to, 0.52) + Vector2(-42 if cue == Beat.DRAW else 42, -63)
			Ink.trail(canvas, origin, curve, to, 0.24 + 1.08 * t, 0.47, 8,
				Color(ROSE if cue == Beat.DRAW else SUN, cover))
		Power.GALAXY_COLLAPSE:
			_galaxy(canvas, cue, origin, _short_target(origin, target, 205.0), t, cover)
		Power.COMPOSURE:
			for i in range(3):
				var center := origin + Vector2(24, 26)
				var sweep := PackedVector2Array()
				for j in range(16):
					var angle := -1.47 + 2.73 * j / 15.0
					var travel := 26.0 + 39.0 * ease_out - i * 6.0
					sweep.append(center + Vector2.from_angle(angle) * Vector2(travel, travel * 0.89))
				canvas.draw_polyline(sweep, Color(ICE.lerp(PAPER, float(2 - i) * 0.24), cover * (0.69 - i * 0.09)),
					3.2 - i * 0.6, true)
		Power.NUMBER_ONE:
			var to := _short_target(origin, target, 148.0)
			Ink.trail(canvas, origin, origin + Vector2(-43, -27), to, 0.19 + 1.44 * t, 0.44, 6.6, Color(SUN, cover))
		Power.FREEDOM_DIVE:
			for side in [-1.0, 1.0]:
				var foot := origin + Vector2(21 * side, -1)
				var end := foot + Vector2(side * 89, 1)
				Ink.trail(canvas, foot, foot.lerp(end, 0.47) + Vector2(0, 14), end,
					0.30 + 1.36 * t, 0.61, 9.0, Color(ICE, cover))
				Ink.tapered_line(canvas, foot, foot + Vector2(31 * side, -2), 5.3, Color(PAPER, cover * sin(PI * t)))
		Power.MOD_FORM:
			var to := _short_target(origin, target, 235.0)
			var bend := origin.lerp(to, 0.43) + Vector2(29, -84)
			var on := Ink.curve_point(origin, bend, to, ease_out)
			Ink.trail(canvas, origin, bend, to, 0.26 + t * 1.21, 0.37, 6.0, Color(LILAC, cover))
			_page(canvas, on, -0.87 + ease_out * 1.25, Color(LILAC, cover), 43)
		Power.EASY:
			for side in [-1.0, 1.0]:
				var foot := origin + Vector2(side * 47.0, 128.0)
				var to := origin + Vector2(side * 34.0, -31.0)
				Ink.trail(canvas, foot, origin + Vector2(side * 111.0, 39), to,
					0.16 + 1.42 * t, 0.59, 10.5, Color(MINT, cover))
		Power.PERFECT:
			_break_seal(canvas, origin, t)
		Power.SEE_YOU_NEXT_TIME:
			for side in [-1.0, 1.0]:
				var from := origin + Vector2(11 * side, 10)
				var to := origin + Vector2(42 * side, -41)
				Ink.trail(canvas, from, origin + Vector2(64 * side, 0), to, 0.27 + 1.07 * t, 0.44, 6.8,
					Color(MINT.lerp(ROSE, 0.20), cover))
		Power.VIBRO:
			_vibro(canvas, origin, target, t, cover)


static func _short_target(from: Vector2, to: Vector2, distance: float) -> Vector2:
	return from + (to - from).limit_length(distance)


static func draw_seal(canvas: Node2D, center: Vector2, width: float, opacity: float) -> void:
	Art.stamp(canvas, &"GoldSeal", center, Vector2(width, width * 0.545), 0.0, opacity)


# Cut the same painted seal at its center and let the two wings tumble separately.
const RIM := [
	Vector2(0, 0), Vector2(0.38, 0), Vector2(0.58, 0), Vector2(1, 0),
	Vector2(1, 1), Vector2(0.61, 1), Vector2(0.32, 1), Vector2(0, 1),
]


static func _break_seal(canvas: Node2D, center: Vector2, age: float) -> void:
	var snap := smoothstep(0.035, 0.23, age)
	var origin := center + Vector2(22.0 * snap, 2.0 - 4.0 * snap)
	var size := Vector2(29.0, 16.0) * (1.0 + snap * 0.95)
	var flash := smoothstep(0.12, 0.26, age) * (1.0 - smoothstep(0.28, 0.48, age))
	var opacity := 1.0 - smoothstep(0.64, 0.99, age)
	var source: Rect2 = Art.DETAILS[&"GoldSeal"]
	var tint := Color(1.0 + flash, 1.0 + 0.73 * flash, 1.0 + 0.42 * flash, opacity)
	for i in range(RIM.size()):
		var first: Vector2 = RIM[i]
		var last: Vector2 = RIM[(i + 1) % RIM.size()]
		var middle := Vector2(0.51, 0.52)
		var outward := ((first + last) * 0.5 - middle).normalized()
		var t := maxf(0.0, (age - 0.205 - 0.012 * (i % 3)) / 0.77)
		var speed := 1.0 - exp(-4.1 * t)
		var offset := outward * speed * (44.0 + 10.0 * (i % 4))
		offset.y += 126.0 * t * t - 48.0 * t
		var spin := t * (-2.7 if i % 2 == 0 else 3.6)
		var points := PackedVector2Array()
		var uv := PackedVector2Array()
		for corner: Vector2 in [middle, first, last]:
			var piece := (corner - Vector2(0.5, 0.5)) * size
			points.append(origin + offset + piece.rotated(spin))
			uv.append((source.position + source.size * corner) / Art.FITTINGS.get_size())
		canvas.draw_polygon(points, PackedColorArray([tint]), uv, Art.FITTINGS)
		if t > 0.0 and i % 2 == 1:
			var chip := origin + offset * 1.22 + Vector2(0, 24 * t)
			Art.stamp(canvas, &"GoldSplinters", chip, Vector2(25, 23) * (1.0 - 0.6 * t), spin * 1.43, opacity)
	Art.stamp(canvas, &"DirectionSpark", origin, Vector2(178, 83), 0.06, flash)


static func _page(canvas: Node2D, center: Vector2, spin: float, shade: Color, height: float) -> void:
	var half := Vector2(height * 0.34, height * 0.50)
	canvas.draw_set_transform(center, spin)
	canvas.draw_rect(Rect2(-half, half * 2), Color(PAPER, shade.a * 0.31))
	canvas.draw_rect(Rect2(-half, half * 2), shade, false, 1.6, true)
	canvas.draw_line(Vector2(-half.x * 0.60, -half.y * 0.38), Vector2(half.x * 0.55, -half.y * 0.38), shade, 1.65, true)
	canvas.draw_set_transform(Vector2.ZERO)


static func _galaxy(canvas: Node2D, cue: int, source: Vector2, target: Vector2, time: float, cover: float) -> void:
	if cue == Beat.ENERGY:
		var bend := source + Vector2(-54, -67)
		var to := target + Vector2(0, -16)
		Ink.trail(canvas, source, bend, to, 0.15 + 1.21 * time, 0.49, 10.6, Color(SUN, cover))
		return
	for i in range(2):
		var to := target + Vector2(19 + i * 17, -27 - i * 9)
		var bend := source.lerp(to, 0.44) + Vector2(-31 + i * 16, -71)
		Ink.trail(canvas, source, bend, to, 0.27 + time * 1.2 - 0.13 * i, 0.44, 6.7, Color(LILAC, cover))
		var at := Ink.curve_point(source, bend, to, clampf(1.43 * time - 0.16 * i, 0, 1))
		_page(canvas, at, -0.48 + i * 0.52 + 1.6 * time, Color(ICE, cover), 23.0)


static func _vibro(canvas: Node2D, origin: Vector2, target: Vector2, time: float, cover: float) -> void:
	var axis := origin.direction_to(target)
	for j in range(2):
		var wave := PackedVector2Array()
		for i in range(27):
			var u := float(i) / 26.0
			var place := 14.0 + 114.0 * time + 99.0 * u
			var swing := sin(u * TAU * 3.2 - time * 24.0 + j * 1.3) * (6.0 + j * 2.0) * sin(PI * u)
			wave.append(origin + axis * place + axis.orthogonal() * swing)
		canvas.draw_polyline(wave, Color(LILAC if j == 0 else PAPER, cover * (0.88 - j * 0.26)), 3.1 - j, true)
