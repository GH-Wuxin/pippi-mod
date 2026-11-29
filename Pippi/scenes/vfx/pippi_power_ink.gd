extends "res://Pippi/scenes/vfx/pippi_skill_ink.gd"

const P = preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const PROPS := preload("res://Pippi/images/vfx/power/props.png")
const CELLS := [
	Rect2(49, 117, 436, 309), Rect2(565, 92, 422, 338), Rect2(1088, 86, 362, 347),
	Rect2(121, 567, 311, 392), Rect2(571, 592, 385, 351), Rect2(1032, 596, 472, 340),
]
const EMBER := Color("#e4a36f")
const GREEN := Color("#bbd79b")
const BLOOD := Color("#bd566d")
const SKY := Color("#79a8ea")
const PLUM := Color("#43405c")
const ASH_PINK := Color("#d3aca8")
const IVORY := Color("#fff4de")
const STELLAR := Color("#9897be")
const INK := {
	P.BURNING_HEART: EMBER, P.BURST: Color("#dc91af"), P.BP_FIFTY: CREAM, P.SLASH_ALT: PINK,
	P.REST_SLIDER: Color("#eeb5c3"), P.KEY_SEQUENCE: VIOLET, P.BACKHAND_FLICK: TEAL,
	P.SUPPORTER: PINK, P.COMBO_BREAK: PINK, P.AI_NO_SUKIMA: ASH_PINK, P.AUTOPILOT: Color("#a9cbca"),
	P.COMPOSURE: Color("#c8ad94"), P.EASY: GREEN, P.HALF_TIME: Color("#99aecb"), P.HIDDEN: VIOLET,
	P.MOD_FORM: Color("#ceb6d7"), P.NIGHTCORE: Color("#d6a5df"), P.NUMBER_ONE: PINK, P.PERFECT: IVORY,
	P.PP_REWORK: Color("#a59ac5"), P.SEE_YOU_NEXT_TIME: Color("#edb9ba"), P.SPUN_OUT: Color("#bdaacc"),
	P.SUDDEN_DEATH: BLOOD, P.FREEDOM_DIVE: SKY, P.BLUE_ZENITH: Color("#80a8ff"), P.GALAXY_COLLAPSE: STELLAR,
	P.HARUMACHI: GREEN, P.VIBRO: Color("#eab1ce"),
}

var _clock := 0.0


func _prop(id: int, p: Vector2, width: float, a: float, angle := 0.0) -> void:
	var source: Rect2 = CELLS[id]
	var dims := Vector2(width, width * source.size.y / source.size.x)
	draw_set_transform(p, angle)
	draw_texture_rect_region(PROPS, Rect2(-dims * 0.5, dims), source, Color(1, 1, 1, a), false, true)
	draw_set_transform(Vector2.ZERO)


func _bead(p: Vector2, r: float, ink: Color) -> void:
	_disc(p + Vector2(0, 0.9), r + 1.4, Color(SHADOW, ink.a * 0.92))
	_disc(p, r, Color(ink.darkened(0.26), ink.a))
	_arc(p, r * 0.88, -2.87, 0.08, Color(IVORY.lerp(ink, 0.36), ink.a * 0.9), maxf(1, r * 0.15))
	_disc(p + Vector2(-r * 0.25, -r * 0.26), r * 0.18, Color(IVORY, ink.a * 0.91))


func _small_receipt(p: Vector2, a: float, full: bool, ink := CREAM, factor := 1.0) -> void:
	_plate(p, Vector2(16, 21) * factor, Color(ink.darkened(0.27), a * 0.72), Color(ink, a), -0.08)
	for i in range(3 if full else 1):
		_line(p + Vector2(-4, -5 + i * 4) * factor, p + Vector2(4, -5 + i * 4) * factor, Color(SHADOW, a), 1.3)


func _ticket(p: Vector2, angle: float, a: float, ink: Color) -> void:
	_paint(Art.TICKET, p, Vector2(76, 55), Color(ink.lightened(0.24), a), angle)


func _embers(p: Vector2, t: float, a: float) -> void:
	for i in range(3):
		var u := fposmod(t * 1.2 + i * 0.29, 1)
		var q := p + Vector2((i - 1) * 12 + sin(u * 4.0) * 6, -u * 37)
		_diamond(q, Vector2(3.5, 7.0) * (1.0 - 0.52 * u), Color(EMBER.lerp(IVORY, (1.0 - u) * 0.68), a * (1.0 - u)))


func _tickmarks(p: Vector2, count: int, a: float, ink: Color, step: float) -> void:
	for i in range(count):
		_disc(p + Vector2((i - (count - 1) * 0.5) * step, 0), maxf(1.3, step * 0.22), Color(ink, a))


func _slider(p: Vector2, progress: float, a: float) -> void:
	var points := PackedVector2Array()
	for i in range(19):
		var u := i / 18.0
		points.append(p + Vector2(94 * u - 42, 13 * sin(u * PI) - 24 * u))
	_ribbon(points, 15, Color(PINK.darkened(0.32), a * 0.84), Color(CREAM, a * 0.92))
	_bead(points[roundi(progress * 18)], 9.5, Color(PINK, a))


func _return_hook(p: Vector2, r: float, ink: Color) -> void:
	_arc(p, r, -1.16, 2.17, ink, maxf(1.6, r * 0.12))
	var end := p + Vector2.from_angle(2.17) * r
	_poly(PackedVector2Array([end + Vector2(-1, -7), end + Vector2(-8, 3), end + Vector2(7, 4)]), ink)


func _return_spring(p: Vector2, r: float, ink: Color, phase: float) -> void:
	var points := PackedVector2Array()
	for i in range(12):
		var u := i / 11.0
		points.append(p + Vector2((u - 0.5) * r * 2, sin(u * TAU * 1.75 + phase * 5) * r * 0.24))
	_stroke(points, ink, maxf(1.5, r * 0.08))
	_bead(points[0], r * 0.13, ink)
	_bead(points[-1], r * 0.13, ink)


func _reticle(p: Vector2, r: float, ink: Color, solid: bool) -> void:
	for i in range(4):
		var angle := (i + 0.5) * PI / 2.0
		_arc(p, r, angle - 0.27, angle + 0.27, ink, 2.4)
		_line(p + Vector2.from_angle(angle) * (r + 2), p + Vector2.from_angle(angle) * (r + 5), ink, 1.5)
	if solid:
		_diamond(p, Vector2(6, 9), ink)


func _half_clock(p: Vector2, r: float, a: float, t: float) -> void:
	_arc(p, r, PI, TAU, Color(INK[P.HALF_TIME], a), maxf(2.0, r * 0.12))
	_line(p - Vector2(r, 0), p + Vector2(r, 0), Color(PLUM.lightened(0.29), a), 2.0)
	var tilt := sin(t) * 0.58 - PI / 2
	_line(p, p + Vector2.from_angle(tilt) * r * 0.81, Color(IVORY, a * 0.87), 1.8)
	_disc(p, 2.5, Color(IVORY, a))


func _veil(p: Vector2, a: float) -> void:
	var i := smoothstep(-1.0, 1.0, sin(_clock * 5.3))
	_arc(p + Vector2(-24, -60), 29 + i * 9, 1.89, 3.02, Color(VIOLET, a * 0.70), 3.2)
	_arc(p + Vector2(26, -84), 24 + i * 12, -0.43, 0.73, Color(VIOLET, a * 0.47), 2.9)
	_arc(p + Vector2(6, -7), 22, 0.64, 1.98, Color(SILVER, a * 0.51), 1.7)


func _mod_tray(p: Vector2, f: float, a: float, open: float, choices: int) -> void:
	var count := clampi(choices, 1, 3)
	_plate(p, Vector2(8 + 27 * count, 15) * f, Color(PLUM, a), Color(VIOLET, a), -0.04)
	for i in range(count):
		var tint: Color = [CREAM, PINK, VIOLET][i]
		var seat := (i - (count - 1) * 0.5) * 27.0
		_plate(p + Vector2(seat, -7 - open * (11 + 3 * i)) * f, Vector2(22, 19) * f,
			Color(tint.darkened(0.54), a), Color(tint, a), (i - 1) * 0.10)
		_diamond(p + Vector2(seat, -8 - open * (11 + 3 * i)) * f, Vector2(6, 8) * f, Color(tint, a))


func _flag(p: Vector2, f: float, a: float, wave: float) -> void:
	_line(p, p + Vector2(0, -33) * f, Color(CREAM, a), 2.3 * f)
	var q := p + Vector2(1, -32) * f
	_poly(PackedVector2Array([q, q + Vector2(23, -1 + sin(wave * TAU) * 3) * f,
		q + Vector2(17, 6) * f, q + Vector2(22, 13) * f, q + Vector2(0, 15) * f]), Color(PINK, a))
	_line(q + Vector2(8, 10) * f, q + Vector2(8, 4) * f, Color(IVORY, a), 2.2 * f)
	_line(q + Vector2(6, 5) * f, q + Vector2(8, 4) * f, Color(IVORY, a), 1.6 * f)


func _seal(p: Vector2, r: float, a: float, open: bool) -> void:
	_disc(p, r, Color(PLUM.lightened(0.37), a))
	_arc(p, r * 0.86, -2.9, 3.10 if not open else 1.5, Color(IVORY, a), maxf(1.5, r * 0.12))
	if not open:
		_diamond(p, Vector2(r * 0.65, r * 0.9), Color(IVORY, a), 0.11)
	else:
		_star(p + Vector2(r, -r), r * 0.52, Color(IVORY, a))


func _dial(p: Vector2, r: float, a: float, spin: float) -> void:
	_disc(p, r, Color(PLUM, a * 0.88))
	_arc(p, r, -2.67, 2.71, Color(VIOLET, a), maxf(1.6, r * 0.11))
	for i in range(3):
		var q := p + Vector2.from_angle(spin + i * TAU / 3) * r * 0.67
		_bead(q, maxf(2.4, r * 0.14), Color(IVORY if i == 0 else PINK, a))


func _cost_clip(p: Vector2, f: float, a: float) -> void:
	_plate(p, Vector2(27, 9) * f, Color(PLUM, a), Color(VIOLET, a))
	_line(p + Vector2(-5, 0) * f, p + Vector2(5, 0) * f, Color(IVORY, a), 2.2 * f)


func _spinner(p: Vector2, f: float, a: float, phase: float) -> void:
	var points := _circle_path(p, Vector2(84, 17) * f, phase)
	_stroke(points, Color(PLUM.lightened(0.37), a * 0.93), 2.1 * f)
	var gleam := p + Vector2(cos(phase) * 42, sin(phase) * 8.5) * f
	_bead(gleam, maxf(2.5, 4.5 * f), Color(VIOLET, a))


func _strips(p: Vector2, t: float, a: float, broken: bool) -> void:
	for i in range(2):
		var q := p + Vector2(i * 5 + 21 * t, -i * 9)
		var points := PackedVector2Array([q + Vector2(-25, 0), q + Vector2(-6, -7), q + Vector2(22, 0)])
		if broken:
			points = PackedVector2Array([q + Vector2(-16 + i * 34 * t, i * t * 12),
				q + Vector2(-3 + i * 38 * t, -5 + i * t * 16)])
		_ribbon(points, 3.0 if t < 0.6 else 4.0, Color(BLOOD, a * (1.0 - 0.25 * i)), Color(IVORY, a * 0.58))


func _galaxy(p: Vector2, f: float, a: float, phase: float) -> void:
	var points := _circle_path(p, Vector2(110, 41) * f, phase)
	_stroke(points, Color(PLUM, a), 5.0 * f)
	_stroke(points, Color(STELLAR, a * 0.72), 2.0 * f)
	for i in range(5):
		var angle := phase + i * 1.32
		var q := p + Vector2(cos(angle) * 54, sin(angle) * 25) * f
		_star(q, (3.4 + i * 0.7) * f, Color(IVORY if i % 2 == 0 else Color("#bc808b"), a), angle)


func _leaf(p: Vector2, size: float, spin: float, ink: Color) -> void:
	var outline := PackedVector2Array([Vector2(0, 0), Vector2(-4, -3), Vector2(-7, -6), Vector2(-7, -10),
		Vector2(-4, -13), Vector2(0, -11), Vector2(4, -13), Vector2(7, -10), Vector2(7, -6), Vector2(4, -3)])
	for i in range(outline.size()):
		outline[i] = p + outline[i].rotated(spin) * size / 13.0
	_poly(outline, ink)
	var edge := outline.duplicate()
	edge.append(outline[0])
	_stroke(edge, Color(ink.darkened(0.38), ink.a), 1.1)
	_line(p, p + Vector2(0, -0.73 * size).rotated(spin), Color(IVORY, ink.a * 0.54), 1.0)


func _clover(p: Vector2, remaining: int, a: float) -> void:
	_line(p, p + Vector2(-6, 12), Color(GREEN.darkened(0.14), a), 1.2)
	for i in range(remaining):
		_leaf(p, 11.0, i * TAU / 4 + 0.77, Color(EMBER if remaining == 1 else GREEN, a))
