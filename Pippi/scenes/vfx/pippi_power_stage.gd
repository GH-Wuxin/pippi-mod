extends "res://Pippi/scenes/vfx/pippi_power_ink.gd"

const Ambience = preload("res://Pippi/scenes/vfx/pippi_power_ambience.gd")
const WALLET := [P.BP_FIFTY, P.SUPPORTER, P.COMPOSURE, P.PERFECT]
const HEALTH := [P.EASY, P.SEE_YOU_NEXT_TIME, P.HARUMACHI]
const HAND := [P.PP_REWORK, P.MOD_FORM, P.GALAXY_COLLAPSE]

enum Beat { TRIGGER = 1, SPENT, DRAW, ENERGY, REWARD, RESCUE, SELECT }

var _actor: Node2D
var _ambience: Ambience
var _target: Node2D
var _aim_pos := Vector2.ZERO
var _last_cast := 0
var _casts: Dictionary[int, Array] = {}
var _marks: Dictionary[int, Array] = {}
var _pulses: Array[Array] = []
var _badge := 0
var _single := false
var _size := 1.0


func setup(body: Node2D) -> void:
	_actor = body
	_ambience = Ambience.new()
	_ambience.name = &"PowerAmbience"
	_ambience.bind(_marks)
	_actor.add_child(_ambience)
	_actor.move_child(_ambience, 0)


func _exit_tree() -> void:
	if is_instance_valid(_ambience):
		_ambience.queue_free()


func badge(kind: int) -> void:
	_badge = kind
	queue_redraw()


func single_pulse(kind: int, cue: int, at: Vector2, scale_factor: float) -> void:
	_single = true
	_size = scale_factor
	pulse(kind, cue, at, 1)


func acquire(kind: int) -> void:
	if not is_instance_valid(_actor):
		return
	_last_cast = kind
	_casts[kind] = [_clock, _actor.call("power_prop_point", kind)]
	queue_redraw()


func pulse(kind: int, cue: int, at: Vector2, value: int) -> void:
	var spacing := 0.038 if kind in [P.BURST, P.SPUN_OUT] else 0.075
	var time := _clock
	for i in range(_pulses.size() - 1, -1, -1):
		if int(_pulses[i][0]) == kind and int(_pulses[i][1]) == cue:
			time = minf(_clock + 0.30, maxf(time, float(_pulses[i][2]) + spacing))
			break
	_pulses.append([kind, cue, time, at, value])
	if is_instance_valid(_ambience):
		_ambience.accent(kind)
	queue_redraw()


func mark(kind: int, count: int, anchor: CanvasItem, state: int) -> void:
	if count < 0:
		_marks.erase(kind)
	else:
		var existing: Array = _marks.get(kind, [])
		var start := _clock if existing.is_empty() else float(existing[3])
		_marks[kind] = [count, anchor, state, start]
	if kind == P.HIDDEN and is_instance_valid(_actor):
		_actor.call("set_hidden_trace", count > 0)


func aim(body: Node2D) -> void:
	_target = body
	if not is_instance_valid(_target):
		_aim_pos = Vector2.ZERO


func _process(delta: float) -> void:
	if _badge != 0:
		return
	if not _single and not is_instance_valid(_actor):
		queue_free()
		return
	_clock += delta
	if is_instance_valid(_ambience):
		_ambience.update_frame(_clock)
	for id: int in _casts.keys():
		if _clock - float(_casts[id][0]) > 0.82:
			_casts.erase(id)
	if _casts.has(_last_cast) and is_instance_valid(_actor) and _actor.call("is_power_card_active"):
		_casts[_last_cast][1] = _actor.call("power_prop_point", _last_cast)
	for i in range(_pulses.size() - 1, -1, -1):
		if _clock - float(_pulses[i][2]) > _beat_duration(_pulses[i][0], _pulses[i][1]):
			_pulses.remove_at(i)
	if _single and _pulses.is_empty():
		queue_free()
		return
	if is_instance_valid(_target):
		var at := _target.get_global_transform_with_canvas() * Vector2(0, -65)
		_aim_pos = at if _aim_pos == Vector2.ZERO else _aim_pos.lerp(at, 1.0 - exp(-22.0 * delta))
	queue_redraw()


func _draw() -> void:
	if _badge == P.PP_REWORK:
		_cost_clip(Vector2.ZERO, 0.42, 0.88)
		return
	var floor := Vector2.ZERO
	if is_instance_valid(_actor):
		floor = _local(_actor.get_global_transform_with_canvas().origin)
	for kind: int in _marks:
		var data: Array = _marks[kind]
		var a := smoothstep(0.02, 0.22, _clock - float(data[3]))
		_draw_mark(kind, _mark_position(kind, data[1], floor), int(data[0]), int(data[2]), a)
	if is_instance_valid(_target) and _aim_pos != Vector2.ZERO:
		var at := _local(_aim_pos)
		_reticle(at, 34, Color(SHADOW, 0.92), false)
		_reticle(at, 31, Color("#92e7dc", 0.97), true)
		_arc(at, 38, _clock * 2.2, _clock * 2.2 + 1.11, Color("#caffed", 0.89), 2.6)
	for kind: int in _casts:
		var entry: Array = _casts[kind]
		var t := clampf((_clock - float(entry[0])) / 0.72, 0.0, 1.0)
		var a := smoothstep(0.0, 0.115, t) * (1.0 - smoothstep(0.63, 1.0, t))
		if a > 0.001:
			_opening(kind, _local(entry[1]), floor, t, a)
	for beat in _pulses:
		var t := (_clock - float(beat[2])) / _beat_duration(beat[0], beat[1])
		if t >= 0.0 and t < 1.0:
			var at: Vector2 = beat[3]
			var kind: int = beat[0]
			var p := _local(at) if at != Vector2.ZERO else _mark_position(kind, null, floor)
			_draw_pulse(kind, int(beat[1]), p, floor, t, int(beat[4]))


func _local(point: Vector2) -> Vector2:
	return get_global_transform_with_canvas().affine_inverse() * point


func _mark_position(kind: int, anchor: CanvasItem, floor: Vector2) -> Vector2:
	if is_instance_valid(anchor) and anchor is Control:
		var dim: Vector2 = anchor.size
		var center := _local(anchor.get_global_transform_with_canvas() * (dim * 0.5))
		var scale_factor: float = (get_global_transform_with_canvas().affine_inverse() *
			anchor.get_global_transform_with_canvas()).x.length()
		if kind in WALLET:
			return center + Vector2(-28.0 + WALLET.find(kind) * 23.0, maxf(17, dim.y * scale_factor * 0.57) + 5)
		if kind in HAND:
			var bottom := _local(anchor.get_global_transform_with_canvas() * Vector2(dim.x * 0.5, dim.y))
			return Vector2(bottom.x + (HAND.find(kind) - 1) * 38, bottom.y - 174)
		match kind:
			P.BURST: return center + Vector2(0, -22)
			P.NUMBER_ONE: return center + Vector2(22, -9)
			P.COMBO_BREAK: return center + Vector2(24, -26)
			P.AI_NO_SUKIMA: return center + Vector2(-7, -24)
			P.SLASH_ALT: return center + Vector2(20, -16)
			P.FREEDOM_DIVE: return center + Vector2(-22, -7)
			P.REST_SLIDER: return center + Vector2(0, -21)
			P.BACKHAND_FLICK: return center + Vector2(-14, -34)
	if kind in HEALTH:
		return floor + Vector2(-54, -50 - HEALTH.find(kind) * 33)
	if kind in WALLET:
		return floor + Vector2(62 + WALLET.find(kind) * 18, -25)
	if kind in HAND:
		return floor + Vector2(115 + HAND.find(kind) * 27, -13)
	match kind:
		P.NIGHTCORE: return floor + Vector2(-42, -201)
		P.HALF_TIME: return floor + Vector2(-49, -149)
		P.KEY_SEQUENCE: return floor + Vector2(39, -95)
		P.HIDDEN: return floor + Vector2(0, -62)
		P.BURNING_HEART: return floor + Vector2(57, -44)
		P.SPUN_OUT: return floor + Vector2(0, -7)
		P.SUDDEN_DEATH: return floor + Vector2(52, -121)
		P.BURST: return floor + Vector2(23, -35)
		P.NUMBER_ONE: return floor + Vector2(-29, -29)
		P.FREEDOM_DIVE: return floor + Vector2(29, -57)
		P.COMBO_BREAK: return floor + Vector2(-47, -37)
		P.BACKHAND_FLICK: return floor + Vector2(58, -79)
		P.REST_SLIDER: return floor + Vector2(-21, -43)
	return floor + Vector2(93, -36)


func _beat_duration(kind: int, cue: int) -> float:
	if cue == Beat.RESCUE or cue == Beat.REWARD or kind == P.COMBO_BREAK:
		return 0.78
	if kind == P.SPUN_OUT or kind == P.NIGHTCORE or cue == Beat.SPENT:
		return 0.56
	return 0.44


func _opening(kind: int, p: Vector2, floor: Vector2, t: float, a: float) -> void:
	var ink: Color = Color(INK[kind], a)
	var snap := smoothstep(0.08, 0.33, t)
	var rise := 1.0 - pow(1.0 - snap, 2)
	var tip := p + Vector2(21, 5)
	match kind:
		P.BURNING_HEART:
			_prop(0, tip + Vector2(8, 18 - 19 * rise), 89, a, -0.11)
			_embers(tip + Vector2(13, -9), t, a)
		P.BURST:
			for i in range(4):
				var ph := clampf(t * 5.0 - i * 0.69, 0, 1)
				var c := tip + Vector2(18 + 24 * i, 15 - 7 * i - sin(i * 0.9) * 11)
				_bead(c, lerpf(14, 8, ph), Color(ink, a * (0.25 + 0.75 * ph)))
				if ph > 0.2:
					_arc(c, 9 + 14 * (1.0 - ph), 0.4, TAU - 0.25, Color(ink, a * (1.0 - ph)), 2.0)
		P.BP_FIFTY:
			_ticket(tip + Vector2(7, 25 - 48 * rise), -0.31 + t * 0.18, a, CREAM)
			_tickmarks(tip + Vector2(12, 10 - 48 * rise), 3, a, EMBER, 6.0)
		P.SLASH_ALT, P.KEY_SEQUENCE, P.VIBRO:
			var n := 3.0 if kind == P.KEY_SEQUENCE else 2.0
			if kind == P.VIBRO:
				n = 13.0
			var press := int(floor(t * n))
			_prop(5, tip + Vector2(13, 11), 95, a, -0.07)
			var locus := tip + Vector2(-7 if press % 2 == 0 else 34, 5)
			_line(locus + Vector2(0, -15), locus + Vector2(0, 5), Color(IVORY, a * 0.7), 2.1)
			_arc(locus, 10 + fposmod(t * n, 1) * 7, -PI * 0.12, PI * 1.05, ink, 2)
			if kind == P.VIBRO:
				for i in range(4):
					var d := Vector2(19 + 8 * i, -19 - 5 * i)
					_line(locus - d, locus - d + Vector2(8, 2), Color(IVORY, a * 0.52), 1.5)
		P.REST_SLIDER:
			_slider(tip + Vector2(14, 13), rise, a)
		P.BACKHAND_FLICK:
			_return_hook(tip + Vector2(27 - 38 * rise, 3), 27, ink)
		P.SUPPORTER:
			_prop(1, tip + Vector2(21, 18 - 29 * rise), 80, a, 0.24 - t * 0.42)
			_star(tip + Vector2(57, -21), 8, Color(IVORY, a * rise), 0.15)
		P.COMBO_BREAK:
			_return_spring(tip + Vector2(16, 9), 38, ink, t)
		P.AI_NO_SUKIMA:
			for i in range(3):
				var q := tip + Vector2(-13 + i * 27, 20 - sin(t * 2.6) * (30 + i * 12))
				_bead(q, 7 + i, Color(ASH_PINK.lerp(IVORY, i * 0.25), a))
		P.AUTOPILOT:
			_reticle(tip + Vector2(11 + 84 * rise, -19 * rise), lerpf(26, 15, snap), ink, false)
		P.COMPOSURE:
			_ticket(tip + Vector2(-6, 19), -0.22, a * 0.89, Color("#c8ad94"))
			_arc(tip + Vector2(1, 13), 14 + 12 * t, PI + 0.2, TAU - 0.12, Color(CREAM, a * 0.58), 2)
		P.EASY:
			_prop(4, tip + Vector2(12, 13 - 35 * rise), 66, a, -0.12 + t * 0.2)
			_star(tip + Vector2(34, -30), 8, Color(IVORY, a * snap))
		P.HALF_TIME:
			_half_clock(tip + Vector2(17, 5), 30, a, 1.5 - t)
		P.HIDDEN:
			_paint(Art.PAGE, tip + Vector2(-38 + 108 * rise, -16), Vector2(64, 84), Color(VIOLET, a * 0.54), t * 0.45)
			_veil(floor + Vector2(0, -61), a * 0.76)
		P.MOD_FORM:
			_mod_tray(tip + Vector2(15, 4), 1.0, a, rise, int(_marks.get(kind, [0, null, 3])[2]))
		P.NIGHTCORE:
			var cup := p + Vector2(8, -5)
			_arc(cup + Vector2(8, -15), 19, -PI, -0.10, ink, 4)
			_plate(cup, Vector2(18, 29), Color(PLUM, a), ink, -0.10)
			_plate(cup + Vector2(4, 2), Vector2(8, 23), Color(ink, a * 0.78), Color(IVORY, a * 0.7))
			_arc(cup + Vector2(26, -4), 11 + 10 * t, -1.0, 0.88, Color(PINK, a * snap), 2)
		P.NUMBER_ONE:
			_flag(tip + Vector2(0, 19 - 26 * rise), 1.15, a, t)
		P.PERFECT:
			_seal(tip + Vector2(8, -3 + 20 * snap), 23, a, false)
			_star(tip + Vector2(27, 4), 8, Color(IVORY, a))
		P.PP_REWORK:
			_dial(tip + Vector2(7, 5), 26, a, t * 7.5)
		P.SEE_YOU_NEXT_TIME:
			_arc(tip, lerpf(33, 8, smoothstep(0.13, 0.88, t)), -1.28, TAU - 1.5, ink, 3.8)
			_bead(tip, 5, Color(CREAM, a * snap))
		P.SPUN_OUT:
			_spinner(floor + Vector2(41, -5), 0.85, a, t * TAU * 1.17)
		P.SUDDEN_DEATH:
			_strips(tip + Vector2(5, 15), rise, a, false)
		P.FREEDOM_DIVE:
			var from := tip + Vector2(-44, -91)
			var to := tip + Vector2(28, 26)
			var q := from.lerp(to, snap) + Vector2(22 * sin(PI * snap), 0)
			_line(from.lerp(q, 0.68), q, Color(SKY, a * 0.62), 6)
			_bead(q, 12 + sin(t * PI) * 6, ink)
			_line(to + Vector2(-28, 11), to + Vector2(28, 11), Color(BLOOD, a * snap), 3.2)
		P.BLUE_ZENITH:
			_prop(2, tip + Vector2(12, 20 - 27 * sin(t * PI)), 74, a, 0.09)
			_star(tip + Vector2(36, -32), 10, Color(SKY, a * snap), -0.2)
		P.GALAXY_COLLAPSE:
			_galaxy(tip + Vector2(16, 4), 0.51 + 0.64 * smoothstep(0.35, 0.86, t), a, t * 2.7)
		P.HARUMACHI:
			_prop(3, tip + Vector2(10, 15 - 25 * rise), 32 + 38 * rise, a, -0.22 + 0.27 * rise)
			_star(tip + Vector2(34, -17), 9, Color(IVORY, a * snap))
			_chips(tip, t, ink, 51, 5)


func _draw_mark(kind: int, p: Vector2, n: int, state: int, shown: float) -> void:
	var a := shown * (0.65 + 0.08 * sin(_clock * 2.1 + kind))
	var ink: Color = Color(INK[kind], a)
	match kind:
		P.BURNING_HEART:
			_prop(0, p, 31, a * (0.86 if n > 0 else 0.49))
			if n > 0:
				_embers(p + Vector2(0, -6), fposmod(_clock * 0.65, 1), a)
		P.BURST, P.AI_NO_SUKIMA:
			_tickmarks(p, clampi(n, 1, 10), a if n > 0 else a * 0.24, INK[kind], 3.8)
		P.BP_FIFTY:
			_small_receipt(p, a, n > 0)
		P.SLASH_ALT:
			_arc(p, 8, -2.65, 0.89, Color(ink, a if n else a * 0.38), 2.0)
			_arc(p + Vector2(4, 4), 5, -2.65, 0.97, Color(ink, a if n else a * 0.24), 1.5)
		P.REST_SLIDER:
			for i in range(mini(n, 6)):
				_bead(p + Vector2(i * 6 - mini(n, 6) * 3, 0), 3.6, ink)
		P.KEY_SEQUENCE, P.NIGHTCORE:
			var count := 3 if kind == P.KEY_SEQUENCE else 4
			for i in range(count):
				var q := p + Vector2((i - (count - 1) * 0.5) * 9, 0)
				_plate(q, Vector2(6, 8), Color(PLUM, a), Color(ink, a * 0.52))
				if i < n:
					_rect(q - Vector2(2, 3), Vector2(4, 6), Color(INK[kind], 0.92))
		P.BACKHAND_FLICK:
			_return_hook(p, 9, Color(ink, a if n else a * 0.31))
		P.SUPPORTER:
			_prop(1, p, 23, a, -0.12)
		P.COMBO_BREAK:
			_return_spring(p, 13, ink, _clock * 0.3)
		P.COMPOSURE:
			_small_receipt(p, a, true, Color("#b49a86"))
		P.EASY:
			for i in range(mini(n, 5)):
				_prop(4, p + Vector2(-i * 13, 0), 18, a + 0.13)
			if n > 5:
				draw_string(ThemeDB.fallback_font, p + Vector2(9, 4), str(n), HORIZONTAL_ALIGNMENT_LEFT, -1, 13, ink)
		P.HALF_TIME:
			_half_clock(p, 13, a, _clock * 0.93)
		P.HIDDEN:
			if n > 0:
				_veil(p, a * 0.72)
			if state > 0:
				_diamond(p + Vector2(-48, -141), Vector2(9, 16), Color(EMBER, a), 0.12)
		P.MOD_FORM:
			_mod_tray(p, 0.34, a * 0.71, 0.0, state)
		P.NUMBER_ONE:
			_flag(p, 0.43, a, _clock * 0.16)
		P.PERFECT:
			_seal(p, 9, a, false)
		P.PP_REWORK:
			_cost_clip(p, 0.52, a)
		P.SEE_YOU_NEXT_TIME:
			var radius := 7.0 + minf(n, 6) * 0.52
			_arc(p, radius, -1.50, -1.50 + TAU * (0.38 + n * 0.09), ink, 2.8)
			_bead(p, 2.8, Color(CREAM, a))
		P.SPUN_OUT:
			_spinner(p, 0.57, a * 0.79, _clock * 0.72)
		P.SUDDEN_DEATH:
			_strips(p, 0.52, a if state > 0 else a * 0.48, false)
		P.FREEDOM_DIVE:
			_line(p + Vector2(-10, 9), p + Vector2(10, 9), Color(BLOOD, a + 0.07), 2.8)
			draw_string(ThemeDB.fallback_font, p + Vector2(-10, 6), str(n), HORIZONTAL_ALIGNMENT_LEFT, -1, 11, Color(IVORY, a + 0.15))
		P.GALAXY_COLLAPSE:
			_galaxy(p, 0.32 + minf(0.18, 0.04 * (n - 1)), a, _clock * 0.28)
		P.HARUMACHI:
			_clover(p, clampi(n, 1, 4), a + 0.15)


func _draw_pulse(kind: int, cue: int, p: Vector2, floor: Vector2, t: float, value: int) -> void:
	var a := smoothstep(0.0, 0.11, t) * (1.0 - smoothstep(0.32, 1.0, t))
	var ink: Color = Color(INK[kind], a)
	var move := smoothstep(0.02, 0.88, t)
	if cue == Beat.REWARD:
		var seal_at := p + Vector2(0, -19 + 17 * smoothstep(0.05, 0.45, t))
		match kind:
			P.BLUE_ZENITH: _prop(2, seal_at, 56 * _size, a, 0.12)
			P.SUPPORTER: _prop(1, seal_at, 59 * _size, a, -0.15)
			P.PERFECT: _seal(seal_at, 27 * _size, a, t > 0.38)
			_: _small_receipt(seal_at, a, true, INK[kind], 1.45)
		_arc(p, 8 + 26 * t * _size, 0.2, TAU - 0.11, Color(IVORY, a * 0.62), 1.8)
		return
	if cue == Beat.DRAW or cue == Beat.ENERGY:
		for i in range(2 if cue == Beat.DRAW else 1):
			var center := p + Vector2(28 * i - 14, -18 - 27 * t)
			_star(center, (15 + 4 * sin(PI * t)) * _size, ink, t * 0.58)
		return
	if cue == Beat.RESCUE and kind == P.EASY:
		_prop(4, floor + Vector2(-55 + 56 * move, -68 - 69 * sin(move * PI / 2)), 51, a, -t * 0.42)
		_arc(floor + Vector2(0, -137), 18 + 67 * t, -2.83, 0.08, Color(GREEN, a * 0.72), 3)
		return
	match kind:
		P.BURNING_HEART:
			var start := floor + Vector2(61, -54)
			if value > 1:
				_bead(start.lerp(p, move) + Vector2(0, -29 * sin(move * PI)), 5.7, Color(EMBER, a))
			_bead(start.lerp(p + Vector2(33, 2), move) + Vector2(0, -45 * sin(move * PI)), 5.5, Color(PINK, a))
		P.BURST:
			_bead(p + Vector2(10, -14 - t * 35), 7.2 * (1.0 - 0.35 * t), ink)
			_chips(p, t, ink, 23, 3)
		P.BP_FIFTY, P.COMPOSURE:
			_small_receipt(p + Vector2(12, 16 - 30 * move), a, true, INK[kind])
		P.SLASH_ALT, P.FREEDOM_DIVE:
			_arc(p, 11 + 17 * t, -2.85, 0.68 + t * 2.0, ink, 2.5)
			_arc(p + Vector2(5, -2), 5 + 10 * t, -2.86, 0.69, Color(IVORY, a * 0.75), 2)
		P.REST_SLIDER:
			_chips(p, t, Color(IVORY, a), 21, 4)
		P.KEY_SEQUENCE:
			_tickmarks(p, 3, a, VIOLET, 10.0)
		P.BACKHAND_FLICK:
			_return_hook(p + Vector2(-41 * move, -6 - 36 * t), 16, ink)
		P.COMBO_BREAK:
			_return_spring(p + Vector2(28 * move, -8 - t * 22), 15 + 21 * move, ink, t)
		P.AI_NO_SUKIMA:
			_bead(p + Vector2(38 * (1.0 - move), -15 - sin(move * PI) * 30), 7.1, ink)
		P.HALF_TIME:
			_half_clock(p, 19 + t * 8, a, _clock)
			_chips(p + Vector2(18, -2), t, ink, 33, 5)
		P.MOD_FORM:
			if cue == Beat.SELECT:
				_page(p + Vector2(62 * (1.0 - move), -62 * (1.0 - move)), 0.16 * (1.0 - move), ink, 23, 30)
			else:
				_mod_tray(floor + Vector2(99, -58), 0.69, a, move, value)
		P.NIGHTCORE:
			if p.distance_to(floor) > 225:
				_arc(p, 18 + 43 * t, -1.82, 1.8, ink, 4.0)
			else:
				_tickmarks(p + Vector2(0, -8), 4, a, PINK, 9.0)
				_arc(floor + Vector2(126, -92), 35 + t * 103, -0.73, 0.38, ink, 4.0)
		P.NUMBER_ONE:
			_flag(p + Vector2(0, -13 * move), 0.48, a, t * 2.5)
		P.PP_REWORK:
			_dial(p, 19 * _size, a, t * 10.0)
		P.SEE_YOU_NEXT_TIME:
			var heal := floor + Vector2(-24 + 48 * move, 0)
			_star(heal, 8, Color(IVORY, a), 0.15)
			_line(heal - Vector2(23, 0), heal, Color(PINK, a * 0.77), 2.8)
		P.SPUN_OUT:
			_spinner(floor + Vector2(23 + t * 28, -5), 0.65 + t * 1.35, a, t * TAU + value * 0.89)
			_arc(floor + Vector2(163, -48), 52 + t * 132, -0.45, 0.3, Color(VIOLET, a * 0.84), 3.0)
		P.SUDDEN_DEATH:
			var at := floor + Vector2(62 + t * 32, -115)
			var toward := p - at
			if toward.length() > 115:
				at += toward.limit_length(180) * move
			_strips(at, move, a, cue == Beat.SPENT)
		P.HARUMACHI:
			_leaf(p + Vector2(-4 + t * 20, -11 + t * t * 53), 11.0, t * 3.6, Color(GREEN, a))
