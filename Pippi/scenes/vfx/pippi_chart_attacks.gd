extends RefCounted

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const SHADE := Color("#243143")
const GOLD := Color("#ffc664")
const WHITE := Color("#fff1c5")
const GREEN := Color("#a8ef94")
const PINE := Color("#456e5b")
const FROST := Color("#cad8cf")
const SLIDER := Color("#7ad5f5")
const DARK_BLUE := Color("#26496f")
const ROSE := Color("#fa97ba")
const INDIGO := Color("#a69dec")


static func aim(canvas: Node2D, from: Vector2, to: Vector2, t: float) -> void:
	var a := smoothstep(0.02, 0.22, t) * (1.0 - smoothstep(0.73, 1.0, t))
	if a <= 0.002:
		return
	var bend := from.lerp(to, 0.51) + Vector2(21, 59)
	var reach := smoothstep(0.09, 0.72, t)
	_rail(canvas, from, bend, to, reach, 6.2, GOLD, a * 0.91)
	var head := Pigment.curve_point(from, bend, to, reach)
	var radius := lerpf(33.0, 15.0, reach)
	_note(canvas, head, radius, GOLD, a)
	if reach >= 0.83:
		canvas.draw_circle(head, 3.2, Color(WHITE, a), true, -1.0, true)


static func aim_hit(canvas: Node2D, at: Vector2, from: Vector2, t: float, a: float) -> void:
	var u := ease(t, 0.54)
	var axis := (at - from).normalized()
	if axis.is_zero_approx():
		axis = Vector2.RIGHT
	var cross := axis.orthogonal()
	var settle := 1.0 - smoothstep(0.28, 1.0, t)
	_note(canvas, at, lerpf(15.0, 34.0, u), GOLD, a * settle)
	for side: float in [-1.0, 1.0]:
		var start := at - axis * (62.0 - 33.0 * u) + cross * (side * (6.0 + 23.0 * u))
		var hit := at + axis * (6.0 + 42.0 * u) + cross * side * 3.0
		Pigment.tapered_line(canvas, start, hit, 4.6, Color(WHITE, a * 0.88))


static func jump_windup(canvas: Node2D, from: Vector2, at: Vector2, t: float) -> void:
	var a := smoothstep(0.08, 0.20, t) * (1.0 - smoothstep(0.70, 1.0, t))
	var first := from.lerp(at, 0.12) + Vector2(-12, 13)
	var next := from.lerp(at, 0.44) + Vector2(0, -56)
	_note(canvas, first, 17.0, GREEN, a)
	_note(canvas, next, lerpf(30.0, 17.0, smoothstep(0.3, 0.66, t)), GREEN, a * smoothstep(0.20, 0.55, t))
	if a > 0.001:
		var guide := first + Vector2(24, -41)
		Pigment.trail(canvas, first, guide, next, smoothstep(0.25, 0.66, t), 0.62, 3.4, Color(GREEN, a * 0.64))


static func jump_hit(canvas: Node2D, at: Vector2, from: Vector2, t: float, a: float) -> void:
	var u := ease(t, 0.61)
	var guide := from.lerp(at, 0.62) - Vector2(15, 127)
	Pigment.trail(canvas, from, guide, at, 1.0, lerpf(0.37, 0.10, u), 8.6, Color(GREEN, a * 0.85))
	_note(canvas, at, 21.0 + 22.0 * u, GREEN, a)
	var shaft := (at - guide).normalized()
	for side: float in [-1.0, 1.0]:
		var ray := shaft.rotated(side * 0.41)
		Pigment.tapered_line(canvas, at + ray * (12.0 + 28.0 * u), at + ray * (27.0 + 43.0 * u), 3.5,
			Color(WHITE, a))


static func screen_sweep(canvas: Node2D, from: Vector2, left: Vector2, right: Vector2, beat: int, t: float) -> void:
	var fade := smoothstep(0.0, 0.13, t) * (1.0 - smoothstep(0.28, 1.0, t))
	if fade <= 0.002:
		return
	var origin := from.lerp(left, 0.64) + Vector2(-29, -45)
	var end := right + Vector2(66, 47)
	if beat % 2 == 1:
		origin = right + Vector2(60, -47)
		end = left + Vector2(-88, 56)
	var span := end - origin
	var cross := span.normalized().orthogonal()
	var reach := smoothstep(0.0, 0.60, t)
	for i in range(4):
		var shift := (i - 1.5) * 13.0
		var seat := cross * shift
		var hi := origin + span * clampf(reach + i * 0.055, 0.0, 1.0)
		var lo := origin + span * maxf(0.0, reach - 0.52 - i * 0.06)
		Pigment.tapered_line(canvas, lo + seat, hi + seat, 4.2 - i * 0.55,
			Color(PINE, 0.73 * fade))
		Pigment.tapered_line(canvas, lo + seat * 0.92, hi + seat * 0.92, 1.55,
			Color(FROST if beat % 2 == 0 else GREEN, fade * (1.0 - i * 0.12)))


static func screen_hit(canvas: Node2D, at: Vector2, beat: int, t: float, a: float) -> void:
	var radius := lerpf(23.0, 42.0, ease(t, 0.62))
	var ink := FROST if beat % 2 == 0 else GREEN
	var center := at + Vector2(0, 13)
	for corner: float in [-1.0, 1.0]:
		var tip := center + Vector2(corner * radius, -corner * (radius + 6.0))
		var frame := PackedVector2Array([tip + Vector2(-20 * corner, 0), tip, tip + Vector2(0, 18 * corner)])
		canvas.draw_polyline(frame, Color(SHADE, a * 0.88), 5.2, true)
		canvas.draw_polyline(frame, Color(ink, a), 2.6, true)


static func slider_beat(canvas: Node2D, left: Vector2, right: Vector2, distance: float, fade: float) -> void:
	if fade < 0.003:
		return
	var start := left + Vector2(-48, 22)
	var finish := right + Vector2(48, 22)
	var middle := start.lerp(finish, 0.5) + Vector2(0, -52)
	var travel := pingpong(distance, 1.0)
	var reverse := int(floor(distance)) % 2 == 1
	var center := Pigment.curve_point(start, middle, finish, travel)
	_rail(canvas, start, middle, finish, 1.0, 10.5, SLIDER, fade * 0.61)
	var trail_head := 1.0 - travel if reverse else travel
	Pigment.trail(canvas, finish if reverse else start, middle, start if reverse else finish,
		trail_head, 0.40, 12.0, Color(SLIDER, fade * 0.92))
	var bounce := pow(absf(2.0 * travel - 1.0), 5.0)
	var size := Vector2.ONE * (47.0 + bounce * 18.0)
	Art.stamp(canvas, &"TouchDeviceMod", center, size, distance * 2.8, fade)
	Art.stamp(canvas, &"PowerGlint", center, size * 0.76, -distance * 2.1, fade)
	var tip := finish if not reverse else start
	Art.stamp(canvas, &"RepeatSlider", tip, Vector2(43, 34), 0, fade * (0.57 + 0.43 * travel), not reverse)


static func slider_hit(canvas: Node2D, at: Vector2, beat: int, t: float, a: float) -> void:
	var side := -1.0 if beat % 2 == 1 else 1.0
	var center := at + Vector2(side * 33.0 * t, 18)
	var radius := 18.0 + 19.0 * t
	var start := PI - 1.38 if side > 0.0 else -1.38
	canvas.draw_arc(center, radius, start, start + 2.76, 24, Color(DARK_BLUE, a), 5.0, true)
	canvas.draw_arc(center, radius, start, start + 2.76, 24, Color(SLIDER, a), 2.65, true)


static func combo_sweep(canvas: Node2D, from: Vector2, to: Vector2, t: float) -> void:
	var a := smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.53, 1.0, t))
	var u := smoothstep(0.0, 0.63, t)
	for dir: float in [-1.0, 1.0]:
		var start := from + Vector2(0, dir * 36.0)
		var end := to + Vector2(48, -dir * 37.0)
		var control := start.lerp(end, 0.51) + Vector2(0, dir * 10)
		Pigment.trail(canvas, start, control, end, u, 0.53, 9.3, Color(INDIGO if dir < 0 else ROSE, a))
		var head := Pigment.curve_point(start, control, end, u)
		_note(canvas, head, 13.0 - 3.0 * u, WHITE, a * 0.71)


static func combo_hit(canvas: Node2D, at: Vector2, splash: bool, t: float, a: float) -> void:
	if splash:
		var offset := Vector2(0, 19)
		_note(canvas, at + offset, 17.0 + 15.0 * t, INDIGO, a * 0.86)
		return
	var scale := 1.0 + 0.65 * t
	for dir: float in [-1.0, 1.0]:
		var right := at + Vector2(29, 20 * dir) * scale
		var left := at - Vector2(35, 23 * dir) * scale
		Pigment.tapered_line(canvas, left, right, 9.0 * (1.0 - 0.60 * t), Color(SHADE, a))
		Pigment.tapered_line(canvas, left, right, 3.8 * (1.0 - 0.47 * t), Color(ROSE if dir > 0.0 else WHITE, a))
	_note(canvas, at, 18.0 + 13.0 * t, ROSE, a * 0.73)


static func _rail(canvas: Node2D, from: Vector2, middle: Vector2, to: Vector2, u: float,
		width: float, tint: Color, a: float) -> void:
	if u <= 0.004 or a <= 0.003:
		return
	var nodes := PackedVector2Array()
	for i in range(31):
		nodes.append(Pigment.curve_point(from, middle, to, u * i / 30.0))
	var offset := (to - from).normalized().orthogonal() * width * 0.49
	canvas.draw_polyline(nodes, Color(SHADE, a * 0.88), width + 3.3, true)
	for side: float in [-1.0, 1.0]:
		var edge := PackedVector2Array()
		for point in nodes:
			edge.append(point + offset * side)
		canvas.draw_polyline(edge, Color(tint, a * 0.98), 2.1, true)


static func _note(canvas: Node2D, at: Vector2, radius: float, ink: Color, a: float) -> void:
	if a <= 0.003:
		return
	canvas.draw_circle(at, radius, Color(SHADE, a * 0.49), true, -1.0, true)
	canvas.draw_arc(at, radius, 0.0, TAU, 40, Color(SHADE, a * 0.87), 5.7, true)
	canvas.draw_arc(at, radius, 0.0, TAU, 40, Color(ink, a), 2.35, true)
	canvas.draw_arc(at, radius - 3.8, -2.31, -0.19, 15, Color(WHITE, a * 0.70), 1.3, true)
