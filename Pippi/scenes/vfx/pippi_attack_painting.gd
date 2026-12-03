extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Brush := Pigment.Brush
const Style := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd").Style
const Chart := preload("res://Pippi/scenes/vfx/pippi_chart_attacks.gd")

const BONE := Color("#ffe8bb")
const BLUE := Color("#a5c7e2")
const ROSE := Color("#ef9eb0")
const HONEY := Color("#f2b47d")
const PLUM := Color("#78618b")
const ASH := Color("#9e879d")
const DARK := Color("#524150")
const TAP_TEAL := Color("#5fe0cc")
const APPROACH_ROSE := Color("#e7829e")
const SHIELD_GLASS := Color("#6d9ede")
const HIGH_AR_MINT := Color("#6bf2c6")
const OPENER_ROSE := Color("#e38fb7")
const FINISHER := Color("#ff8059")

enum Signature { YOMI = 1, BLACK, FLASHLIGHT, STREAM, APPROACH }

static func windup(canvas: Node2D, kind: int, from: Vector2, target: Vector2, t: float) -> void:
	var fade := smoothstep(0.01, 0.13, t) * (1.0 - smoothstep(0.65, 1.01, t))
	if fade <= 0.003:
		return
	match kind:
		Style.AIM_LOCK:
			Chart.aim(canvas, from, target, t)
		Style.JUMP:
			Chart.jump_windup(canvas, from, target, t)
		Style.HIGH_AR:
			var squeeze := smoothstep(0.045, 0.31, t)
			for i in range(3):
				var radius := lerpf(82.0 + i * 15.0, 19.0 + i * 3.5, squeeze)
				canvas.draw_arc(target + Vector2(0, 9), radius, 0.0, TAU, 64,
					Color(HIGH_AR_MINT, fade * (0.86 - i * 0.21)), 1.9 if i == 0 else 1.2, true)
		Style.ENDING_SPIKE:
			_final_phrase(canvas, target, t, fade)
		Style.COMBO:
			var near := from + Vector2(4, 5)
			_input_ring(canvas, near, 13.0 + 5.0 * t, fade * 0.65, ROSE)
			_input_ring(canvas, near + Vector2(31, -12), 15.0 + 4.0 * t, fade * smoothstep(0.22, 0.51, t), ROSE)


static func contact(canvas: Node2D, kind: int, at: Vector2, floor: Vector2,
		from: Vector2, beat: int, phase: int, t: float) -> void:
	var rise := smoothstep(0.0, 0.11, t)
	var flash := rise * (1.0 - smoothstep(0.30, 0.66, t))
	var fade := smoothstep(0.0, 0.20, t) * (1.0 - smoothstep(0.32, 1.0, t))
	var travel := ease(t, 0.69)
	var side := -1.0 if (beat + phase) % 2 == 1 else 1.0
	match kind:
		Signature.YOMI:
			_cut(canvas, at, 1.13, Vector2(308, 144), ROSE, travel, flash)
			_crack(canvas, at, 1.18, 122.0, travel, fade, BONE)
		Signature.BLACK:
			_ground(canvas, floor, 320.0, DARK, travel, fade)
			Pigment.stamp(canvas, Brush.INK, at + Vector2(0, 34.0 - 38.0 * travel),
				Vector2(239, 106 + 21.0 * travel), Color(Color("#a183aa"), fade * 0.91), -0.08)
			_crack(canvas, at + Vector2(8, 19), 1.76, 108.0, travel, flash, ASH)
		Signature.FLASHLIGHT:
			var center := at + Vector2(0, 12)
			canvas.draw_arc(center, 19.0 + 29.0 * travel, -0.92, PI * 1.43, 40, Color(HONEY, fade), 2.35, true)
			canvas.draw_circle(center, lerpf(9.0, 3.0, travel), Color(BONE, flash), true, -1.0, true)
		Signature.STREAM:
			var end := at + Vector2(34, -15)
			var origin := from if from.distance_squared_to(at) > 36.0 * 36.0 else at + Vector2(-58, -26 * side)
			_route(canvas, origin, origin.lerp(end, 0.57) - Vector2(0, 33.0 * side), end, 8.2, ROSE, t)
			_cut(canvas, at, -0.36 * side, Vector2(109, 49), ROSE, travel, flash)
		Signature.APPROACH:
			_approach_snap(canvas, at, phase, travel, flash)
		Style.TOUCH:
			_route(canvas, from, from.lerp(at, 0.53) + Vector2(9, -63), at, 6.5, TAP_TEAL, t)
			_touch_press(canvas, at, travel, flash, fade)
		Style.HARD_ROCK:
			_crush(canvas, at, floor, 1.0, travel, flash, fade)
		Style.SIDE_TO_SIDE:
			_cut(canvas, at, -0.48 if side > 0.0 else PI - 0.36, Vector2(263, 106), BLUE, travel, flash)
			_route(canvas, at - Vector2(side * 130.0, 30), at - Vector2(0, 78),
				at + Vector2(side * 118.0, -2), 12.0, BLUE, t)
		Style.OVERAIM:
			_crush(canvas, at, floor, 0.76, travel, flash, fade)
		Style.PEN_PRY:
			_pried_shield(canvas, at, phase, travel, flash, fade)
		Style.JUMP:
			Chart.jump_hit(canvas, at, from, t, fade)
		Style.FULL_SCREEN_JUMP:
			Chart.screen_hit(canvas, at, beat, t, fade)
		Style.REPEAT_SLIDER:
			Chart.slider_hit(canvas, at, beat, t, fade)
		Style.RAPID:
			var line := at + Vector2(12 * (beat % 3) - 13, -23 + 10 * (beat % 5))
			var direction := Vector2(0.96, -0.27)
			Pigment.tapered_line(canvas, line - direction * (42.0 - 22.0 * travel), line + direction * (6.0 + 33.0 * travel),
				5.2, Color(DARK, fade * 0.89))
			Pigment.tapered_line(canvas, line - direction * (40.0 - 25.0 * travel), line + direction * (5.0 + 27.0 * travel),
				2.8, Color(BONE.lerp(HONEY, 0.54), fade))
			canvas.draw_circle(line + direction * (6.0 + 12.0 * travel), 4.4 * flash, Color(BONE, flash), true, -1.0, true)
		Style.HIGH_AR:
			_high_ar_snap(canvas, at + Vector2(0, 9), phase > 0, travel, flash, fade)
		Style.OPENER:
			_first_tap(canvas, at, phase > 0, travel, flash, fade)
		Style.ENDING_SPIKE:
			_cut(canvas, at + Vector2(-7, 7), 0.72, Vector2(283, 89), FINISHER, travel, flash)
			canvas.draw_arc(at + Vector2(0, 12), 25.0 + 38.0 * travel, -0.21, 4.17, 42,
				Color(FINISHER.lerp(BONE, 0.47), 0.85 * fade), 3.0, true)
		Style.FARM_PP:
			_cut(canvas, at, -0.29, Vector2(174, 70), HONEY, travel, flash)
			canvas.draw_arc(at + Vector2(4, 11), 19.0 + 27.0 * travel, -2.5, 0.07, 27, Color(BONE, fade), 2.45, true)
		Style.COMBO_X2:
			Chart.combo_hit(canvas, at, phase > 0, t, fade)
		Style.FINGER_SWITCH:
			_cut(canvas, at + Vector2(0, side * 13), -0.66 * side, Vector2(166, 76), BLUE.lerp(ROSE, beat % 3 * 0.5), travel, flash)
			Pigment.facets(canvas, at, -0.5 * side, 30.0 + travel * 56.0, fade, BLUE, 3)
		Style.FINGERLOCK:
			var stop := at + Vector2(4, 17)
			var close := 10.0 + 13.0 * (1.0 - flash)
			for gap: float in [-1.0, 1.0]:
				var crest := stop + Vector2(gap * close, -11)
				var pressure := PackedVector2Array([crest + Vector2(gap * 19, -12), crest,
					crest + Vector2(-3 * gap, 20), crest + Vector2(17 * gap, 25)])
				canvas.draw_polyline(pressure, Color(DARK, fade), 6.2, true)
				canvas.draw_polyline(pressure, Color(ROSE.lerp(PLUM, 0.33), fade), 2.45, true)
		Style.AIM_LOCK:
			Chart.aim_hit(canvas, at, from, t, fade)
		Style.MAP_BOUNTY:
			var press := at + Vector2(8, 15)
			var turn := -0.41 + 0.22 * travel
			var span := Vector2.from_angle(turn)
			_cut(canvas, press, turn, Vector2(188, 50), ROSE, travel, flash)
			Pigment.tapered_line(canvas, press - span * 44.0, press + span * (26.0 + travel * 47.0),
				4.6, Color(HONEY, fade))
		Style.DAIDAI_GENOME:
			_cut(canvas, at, -0.65, Vector2(267, 104), Color("#ffa66f"), travel, flash)
			_spray(canvas, at, -0.78, 142.0, t, fade * 0.95, FINISHER, 10)
		Style.STRIKE:
			var ink := Color("#f4bac3")
			_input_ring(canvas, at, 20.0 + 20.0 * travel, fade, ink)
			for i in range(3):
				var direction := Vector2.from_angle(-0.92 + i * 0.80)
				var edge := at + direction * (14.0 + 13.0 * travel)
				Pigment.tapered_line(canvas, edge, edge + direction * (12.0 + 6.0 * travel), 4.4, Color(BONE, flash))
		Style.COMBO:
			var first := from.lerp(at, 0.48)
			var bend := first.lerp(at, 0.50) + Vector2(9, 61)
			Pigment.trail(canvas, first, bend, at, 0.34 + 1.68 * t, 0.56, 12.0, Color(ROSE, fade))
			for i in range(3):
				var offset := float(i) * 0.11
				var peak := smoothstep(offset, offset + 0.12, t) * (1.0 - smoothstep(offset + 0.30, offset + 0.69, t))
				var position := Pigment.curve_point(first, bend, at, 0.20 + i * 0.40)
				_input_ring(canvas, position, lerpf(13.0 + i * 4.0, 29.0 + i * 5.0, travel), peak * 0.82, ROSE.lightened(i * 0.12))
			_spray(canvas, at, -0.52, 91.0, t, flash * 0.84, ROSE, 6)
		Style.OVERAIM_BOUNCE:
			_route(canvas, from, from.lerp(at, 0.42) - Vector2(0, 103), at, 9.0, HONEY, t)
			_crush(canvas, at, floor, 0.59, travel, flash, fade)


static func _high_ar_snap(canvas: Node2D, at: Vector2, high_bpm: bool, travel: float, flash: float, fade: float) -> void:
	var rim := 17.0 + (60.0 if high_bpm else 46.0) * travel
	var count := 16 if high_bpm else 10
	for i in range(count):
		var ray := Vector2.from_angle(TAU * (float(i) + 0.39) / count)
		var start := ray * rim
		var end := ray * (rim + (13.0 + i % 3 * 4.0) * (1.0 - travel))
		Pigment.tapered_line(canvas, at + start, at + end, 2.4, Color(HIGH_AR_MINT, fade * 0.75))
	canvas.draw_circle(at, 22.0, Color(HIGH_AR_MINT, 0.54 * flash), true, -1.0, true)
	canvas.draw_arc(at, rim, 0.0, TAU, 48, Color(HIGH_AR_MINT, fade * 0.82), 2.2, true)
	canvas.draw_circle(at, 6.1 * flash, Color(BONE, flash), true, -1.0, true)


static func _first_tap(canvas: Node2D, at: Vector2, first: bool, travel: float, flash: float, fade: float) -> void:
	var hit := at + Vector2(-3, 14)
	var radius := 16.0 + 10.0 * travel
	var tint := OPENER_ROSE if first else BONE.lerp(OPENER_ROSE, 0.46)
	canvas.draw_circle(hit, radius, Color(tint, flash * 0.64), true, -1.0, true)
	canvas.draw_arc(hit, radius, 0.0, TAU, 42, Color(BONE, fade * 0.88), 2.1, true)
	if first:
		canvas.draw_arc(hit, radius + 9.0 + 12.0 * travel, 0.0, TAU, 46, Color(tint, fade * 0.78), 2.2, true)
		canvas.draw_line(hit + Vector2(-45, 20), hit + Vector2(-27, 13), Color(tint, 0.81 * flash), 2.4, true)


static func _final_phrase(canvas: Node2D, target: Vector2, t: float, fade: float) -> void:
	var points := PackedVector2Array([
		target + Vector2(-124, -67), target + Vector2(-93, -58), target + Vector2(-57, -24), target + Vector2(-13, 4),
	])
	for i in range(3):
		var timing := smoothstep(0.04 + 0.08 * i, 0.19 + 0.094 * i, t)
		canvas.draw_line(points[i], points[i].lerp(points[i + 1], timing), Color(FINISHER, fade * 0.66 * timing), 1.8, true)
		canvas.draw_arc(points[i], 6.0 + 3.0 * float(i), 0.0, TAU, 24, Color(FINISHER, fade * timing * 0.52), 1.6, true)


static func _touch_press(canvas: Node2D, at: Vector2, travel: float, flash: float, fade: float) -> void:
	var spot := at + Vector2(0, 13)
	var rim := 20.0 + 26.0 * travel
	canvas.draw_set_transform(spot, -0.43, Vector2(1.0, 0.79))
	canvas.draw_circle(Vector2.ZERO, rim, Color(TAP_TEAL, 0.26 * flash), true, -1.0, true)
	canvas.draw_arc(Vector2.ZERO, rim, 0.0, TAU, 46, Color(DARK, 0.82 * fade), 4.3, true)
	canvas.draw_arc(Vector2.ZERO, rim, 0.0, TAU, 46, Color(TAP_TEAL, 0.94 * fade), 1.9, true)
	canvas.draw_arc(Vector2.ZERO, rim - 8.0, 0.0, TAU, 40, Color(BONE, 0.83 * flash), 1.35, true)
	canvas.draw_set_transform(Vector2.ZERO)
	canvas.draw_circle(spot, 4.9 * flash, Color(BONE, flash), true, -1.0, true)


static func _approach_snap(canvas: Node2D, at: Vector2, charge: int, travel: float, flash: float) -> void:
	var ink := APPROACH_ROSE.lerp(BONE, float(charge) / 4.0)
	var radius := 20.0 + (43.0 + 13.0 * charge) * travel
	var spot := at + Vector2(7, 6)
	for quadrant in range(4):
		var start := PI * 0.5 * quadrant + 0.16 + 0.25 * travel
		canvas.draw_arc(at, radius, start, start + 1.02, 15, Color(ink, 0.86 * flash), 2.3 + 0.31 * charge, true)
		var ray := Vector2.from_angle(start + 0.54)
		Pigment.tapered_line(canvas, spot + ray * radius * 0.38, at + ray * radius * 0.89, 3.9, Color(BONE, flash))
	canvas.draw_circle(spot, 8.2 * flash, Color(ink, 0.65 * flash), true, -1.0, true)
	canvas.draw_circle(spot, 3.6 * flash, Color(BONE, flash), true, -1.0, true)


static func _pried_shield(canvas: Node2D, at: Vector2, removed: int, travel: float, flash: float, fade: float) -> void:
	var hinge := at + Vector2(-27, 47)
	var lift := travel * (34.0 + minf(float(removed), 40.0) * 0.55)
	var marks := PackedVector2Array([
		Vector2(-4, -21), Vector2(18, -35), Vector2(49, -43), Vector2(64, -50),
		Vector2(65, -33), Vector2(48, -12), Vector2(28, -2), Vector2(-3, 4),
	])
	var outline := PackedVector2Array()
	for corner in marks:
		outline.append(hinge + Vector2(8.0 * travel, -lift) + corner.rotated(-0.52 * travel))
	canvas.draw_colored_polygon(outline, Color(SHIELD_GLASS.darkened(0.25), 0.84 * fade))
	outline.append(outline[0])
	canvas.draw_polyline(outline, Color(SHIELD_GLASS.lightened(0.36), 0.96 * fade), 2.4, true)
	canvas.draw_polyline(PackedVector2Array([outline[0], outline[1], outline[2], outline[3]]),
		Color(BONE, 0.87 * flash), 2.0, true)
	Pigment.tapered_line(canvas, hinge - Vector2(36, -19), hinge, 5.2, Color(BONE, flash))
	Pigment.facets(canvas, hinge, -1.07, 12.0 + 44.0 * travel, fade * 0.78, SHIELD_GLASS, 4)


static func _input_ring(canvas: Node2D, at: Vector2, radius: float, a: float, ink: Color) -> void:
	canvas.draw_arc(at, radius, 0.0, TAU, 32, Color(DARK, a * 0.81), 6.4, true)
	canvas.draw_arc(at, radius, 0.0, TAU, 32, Color(ink, a * 0.98), 3.0, true)
	canvas.draw_arc(at, radius - 4.2, -1.78, -0.42, 14, Color(BONE, a * 0.89), 1.7, true)


static func _cut(canvas: Node2D, at: Vector2, angle: float, size: Vector2,
		tint: Color, travel: float, flash: float) -> void:
	var axis := Vector2.from_angle(angle)
	var cross := axis.orthogonal()
	var from := at - axis * size.x * 0.55 - cross * size.y * 0.19
	var end := at + axis * size.x * 0.45 + cross * size.y * 0.25
	var bend := at - cross * size.y * 0.65
	Pigment.trail(canvas, from, bend, end, 0.37 + 1.67 * travel, 0.61, size.y * 0.12, Color(tint, flash * 0.98))
	Pigment.trail(canvas, from + cross * 14.0, bend - cross * 9.0, end, 1.98 * travel, 0.34,
		size.y * 0.047, Color(BONE, flash * 0.92))


static func _ground(canvas: Node2D, at: Vector2, width: float, tint: Color, travel: float, fade: float) -> void:
	if fade <= 0.003:
		return
	var radius := width * lerpf(0.15, 0.58, 1.0 - exp(-3.3 * travel))
	for i in range(3):
		var path := PackedVector2Array()
		var scale := 1.0 + i * 0.26
		for k in range(25):
			var angle := lerpf(0.12 + 0.09 * i, PI - 0.16, k / 24.0)
			var grain := 1.0 + sin(angle * 9.0 + travel * 3.3 + i) * 0.07
			path.append(at + Vector2(cos(angle), sin(angle) * 0.32) * radius * scale * grain)
		canvas.draw_polyline(path, Color(tint, fade * (0.68 - i * 0.15)), 3.4 - i * 0.65, true)


static func _route(canvas: Node2D, from: Vector2, control: Vector2, at: Vector2,
		width: float, tint: Color, t: float) -> void:
	if from.distance_squared_to(at) < 1200.0:
		return
	Pigment.trail(canvas, from, control, at, 0.45 + t * 1.8, 0.63,
		width, Color(tint, smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.31, 0.72, t))))


static func _crush(canvas: Node2D, at: Vector2, floor: Vector2,
		size: float, travel: float, flash: float, fade: float) -> void:
	var from := at.lerp(floor, 0.27)
	_cut(canvas, from, 1.28, Vector2(205.0, 76.0) * size, HONEY, travel, flash)
	_spray(canvas, from, -0.78, 113.0 * size, travel, fade, HONEY, 8)
	_crack(canvas, at, 1.31, 73.0 * size, travel, fade, BONE)


static func _crack(canvas: Node2D, at: Vector2, angle: float, size: float,
		travel: float, fade: float, tint: Color) -> void:
	if fade <= 0.003:
		return
	var path := PackedVector2Array()
	var length := size * (0.60 + 0.40 * travel)
	for point: Vector2 in [Vector2(-0.64, 0.09), Vector2(-0.27, -0.12),
			Vector2(0.02, 0.10), Vector2(0.3, -0.02), Vector2(0.72, 0.16)]:
		path.append(at + (point * length).rotated(angle))
	canvas.draw_polyline(path, Color(Pigment.INK, fade * 0.84), 8.0, true)
	canvas.draw_polyline(path, Color(tint, fade), 2.4, true)

static func contact_time(kind: int) -> float:
	match kind:
		Signature.STREAM, Style.RAPID, Style.FINGER_SWITCH, Signature.FLASHLIGHT:
			return 0.21
		Style.STRIKE, Style.HIGH_AR, Style.OPENER, Style.TOUCH:
			return 0.29
		Style.HARD_ROCK, Signature.YOMI, Style.PEN_PRY, Style.ENDING_SPIKE, Style.DAIDAI_GENOME:
			return 0.45
		_:
			return 0.37


static func light_beam(canvas: Node2D, source: Vector2, target: Vector2, alpha: float, beat: float) -> void:
	if alpha < 0.009 or source.distance_squared_to(target) < 144.0:
		return
	var axis := source.direction_to(target)
	var cross := axis.orthogonal()
	var end := target + axis * 21.0
	var width := 54.0 + 12.0 * beat
	var hue := Color("#ffdc9d")
	canvas.draw_polygon(
		PackedVector2Array([source - cross * 2.0, source + cross * 2.0, end + cross * width, end - cross * width]),
		PackedColorArray([Color(BONE, alpha * 0.32), Color(BONE, alpha * 0.30), Color(hue, alpha * 0.065), Color(hue, alpha * 0.065)]))
	canvas.draw_polygon(
		PackedVector2Array([source, end + cross * width * 0.38, end - cross * width * 0.38]),
		PackedColorArray([Color(BONE, alpha * 0.16), Color(hue, alpha * (0.05 + beat * 0.04)), Color(hue, alpha * 0.05)]))
	var spot := PackedVector2Array()
	for i in range(24):
		var angle := TAU * i / 23.0
		spot.append(target + axis * 11.0 * cos(angle) + cross * width * 0.80 * sin(angle))
	canvas.draw_polyline(spot, Color(BONE, alpha * (0.42 + 0.25 * beat)), 2.1, true)
	if beat > 0.07:
		Pigment.tapered_line(canvas, source.lerp(target, 0.67), target + axis * 12.0,
			5.0 + 3.0 * beat, Color(BONE, beat * alpha * 0.56))


static func group_path(canvas: Node2D, kind: int, left: Vector2, right: Vector2, beat: int, t: float) -> void:
	if left.distance_squared_to(right) < 96.0 * 96.0:
		return
	var curve := Vector2(0, -116) if kind == Style.FULL_SCREEN_JUMP else Vector2(0, -48)
	var a := smoothstep(0.0, 0.10, t) * (1.0 - smoothstep(0.25, 0.92, t))
	var reverse := kind == Style.FULL_SCREEN_JUMP and beat % 2 != 0
	var start := right if reverse else left
	var finish := left if reverse else right
	Pigment.trail(canvas, start, start.lerp(finish, 0.52) + curve, finish, 0.25 + 1.28 * t, 0.44,
		9.0 if kind == Style.FULL_SCREEN_JUMP else 6.9, Color(ROSE, a * 0.82))


static func aftershock(canvas: Node2D, kind: int, at: Vector2, floor: Vector2, beat: int, phase: int, t: float) -> void:
	if t < 0.0 or t > 1.0:
		return
	var a := smoothstep(0.0, 0.07, t) * (1.0 - smoothstep(0.18, 1.0, t))
	match kind:
		Signature.YOMI:
			_ground(canvas, floor, 235.0, PLUM.lerp(ROSE, 0.42), t, a)
			_spray(canvas, floor - Vector2(0, 12), -1.13, 92.0, t, a * 0.82, PLUM, 11)
		Style.HARD_ROCK, Style.PEN_PRY, Style.ENDING_SPIKE, Style.DAIDAI_GENOME:
			var tint := SHIELD_GLASS if kind == Style.PEN_PRY else HONEY
			_ground(canvas, floor, 208.0, tint, t, a)
			_spray(canvas, floor - Vector2(0, 7), -PI * 0.50, 73.0 + 8.0 * phase, t, a, tint, 9)
		Style.JUMP, Style.FULL_SCREEN_JUMP, Style.SIDE_TO_SIDE:
			_ground(canvas, floor, 163.0 if kind == Style.JUMP else 202.0,
				BLUE.lerp(ROSE, float(beat % 2) * 0.55), t, a * 0.77)
		Signature.APPROACH:
			var radius := lerpf(20.0, 55.0 + 5.0 * phase, t)
			canvas.draw_arc(at, radius, -2.53, 0.44, 32, Color(APPROACH_ROSE, a * 0.86), 4.1, true)


# The order is shared with AttackAccent in PippiAttackAccents.cs.
static func accent(canvas: Node2D, kind: int, at: Vector2, weight: float, t: float) -> void:
	if t < 0.0 or t >= 1.0:
		return
	var a := smoothstep(0.0, 0.08, t) * (1.0 - smoothstep(0.22, 1.0, t))
	match kind:
		1:
			_crack(canvas, at + Vector2(7, 7), 1.49, 82.0 * weight, t, a, ROSE)
			_spray(canvas, at, -0.87, 65.0 * weight, t, a * 0.72, ROSE, 6)
		2, 3:
			_spray(canvas, at + Vector2(26, 9), -0.69, 94.0 * weight, t, a, SHIELD_GLASS, 9)
		4:
			var rise := at + Vector2(49 * t, -79 * t)
			canvas.draw_arc(rise, 18.0 + 7.0 * t, -2.45, 0.47, 26, Color(BONE, a * 0.91), 2.3, true)
			_spray(canvas, rise, -1.4, 41.0, t, a, BONE, 4)
		5, 6:
			var tag := at + Vector2(18 + 28.0 * t, -16 - 65.0 * t)
			var box := Rect2(-20, -10, 40, 20)
			canvas.draw_set_transform(tag, -0.51 + t * 1.38, Vector2(0.52 + 0.48 * absf(cos(t * PI)), 1.0))
			canvas.draw_rect(box, Color(DARK, a * 0.93))
			canvas.draw_rect(box, Color(HONEY, a), false, 2.2)
			canvas.draw_line(Vector2(-11, -2), Vector2(10, -2), Color(BONE, a * 0.94), 2.0, true)
			canvas.draw_line(Vector2(-7, 4), Vector2(7, 4), Color(HONEY, a * 0.72), 1.5, true)
			canvas.draw_set_transform(Vector2.ZERO)
			_spray(canvas, tag, -1.62, 45.0, t, a * 0.79, HONEY, 6)
		7:
			_spray(canvas, at, -PI * 0.50, 93.0, t, a, FINISHER, 12)
			canvas.draw_arc(at - Vector2(0, 12), 17.0 + 51.0 * t, -2.66, 0.11, 38, Color(BONE, a), 3.1, true)
		8:
			var spin := t * TAU * 1.2
			for i in range(3):
				var angle := spin + TAU * i / 3.0
				canvas.draw_arc(at, 14.0 + 5.0 * t, angle, angle + 0.73, 12, Color(ROSE, a), 2.4, true)
		9:
			_spray(canvas, at + Vector2(58, -15), -0.29, 52.0 * weight, t, a, SHIELD_GLASS, 4)
		10:
			_spray(canvas, at - Vector2(0, 42), -PI * 0.50, 59.0, t, a, BONE, 7)
			canvas.draw_arc(at - Vector2(0, 27), 56.0 - 18.0 * t, -2.62, -0.49, 33, Color(HONEY, a), 3.1, true)
		11:
			for side: float in [-1.0, 1.0]:
				var root := at + Vector2(side * lerpf(57.0, 27.0, t), -7)
				var brace := PackedVector2Array([root + Vector2(side * 13, -24), root,
					root + Vector2(0, 16), root + Vector2(side * 13, 27)])
				canvas.draw_polyline(brace, Color(PLUM, a), 7.0, true)
				canvas.draw_polyline(brace, Color(ROSE, a), 2.8, true)


static func _spray(canvas: Node2D, at: Vector2, angle: float, range_px: float, t: float,
		a: float, hue: Color, count: int) -> void:
	if a <= 0.003:
		return
	for i in range(count):
		var heading := angle + (float(i) / maxf(1.0, count - 1.0) - 0.5) * 2.4
		var axis := Vector2.from_angle(heading)
		var speed := range_px * (0.52 + 0.18 * float((i * 7) % 4))
		var head := at + axis * speed * (1.0 - exp(-2.2 * t)) + Vector2(0, 34.0 * t * t)
		var tail_t := maxf(0.0, t - 0.23)
		var tail := at + axis * speed * (1.0 - exp(-2.2 * tail_t)) + Vector2(0, 34.0 * tail_t * tail_t)
		var spark := hue.lerp(BONE, 0.45 if i % 3 == 0 else 0.08)
		canvas.draw_line(tail, head, Color(spark, a * 0.43), 3.7, true)
		Pigment.tapered_line(canvas, tail, head, 1.7, Color(spark, a * 0.95))
