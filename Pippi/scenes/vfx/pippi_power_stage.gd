extends "res://Pippi/scenes/vfx/pippi_power_ink.gd"

const Ambience = preload("res://Pippi/scenes/vfx/pippi_power_ambience.gd")
const Pigment = preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Painting = preload("res://Pippi/scenes/vfx/pippi_power_painting.gd")
const Wear = preload("res://Pippi/scenes/creature_visuals/pippi_power_wear.gd")
const WALLET := [P.BP_FIFTY, P.SUPPORTER, P.COMPOSURE, P.PERFECT]
const HEALTH := [P.EASY, P.SEE_YOU_NEXT_TIME, P.HARUMACHI]
const HAND := [P.PP_REWORK, P.MOD_FORM, P.GALAXY_COLLAPSE]

const Beat = Painting.Beat

class Cast:
	var kind: int
	var at: float
	var point: Vector2

	func _init(style: int, time: float, canvas_point: Vector2) -> void:
		kind = style
		at = time
		point = canvas_point

var _actor: Node2D
var _ambience: Ambience
var _target: Node2D
var _aim_pos := Vector2.ZERO
var _casts: Array[Cast] = []
var _marks: Dictionary[int, Array] = {}
var _pulses: Array[Array] = []
var _sudden_contacts: Array[Vector3] = []
var _badge := 0
var _single := false
var _size := 1.0
var _pigment: Node2D


func _ready() -> void:
	super._ready()
	_pigment = Pigment.layer(self, _draw_pigment)
	_pigment.show_behind_parent = true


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
	if not is_instance_valid(_actor) or kind in Wear.STYLES or kind in Ambience.BODY_PAINT:
		return
	_casts.append(Cast.new(kind, _clock, _actor.call("power_prop_point", kind)))
	queue_redraw()


func pulse(kind: int, cue: int, at: Vector2, value: int) -> void:
	if kind == P.SUDDEN_DEATH:
		return
	if kind == P.GALAXY_COLLAPSE and cue in [Beat.ENERGY, Beat.DRAW]:
		if is_instance_valid(_ambience):
			_ambience.accent(kind)
		return
	if kind in Ambience.BODY_PAINT and cue != Beat.REWARD:
		if is_instance_valid(_ambience):
			_ambience.accent(kind)
		return
	if kind in Wear.STYLES and kind != P.BURST and cue != Beat.REWARD and not _single:
		if is_instance_valid(_ambience) and (cue == Beat.TRIGGER or kind == P.MOD_FORM and cue == Beat.SELECT
				or kind == P.HARUMACHI and cue == Beat.SPENT):
			_ambience.accent(kind)
		return
	if kind in [P.HIDDEN, P.HALF_TIME, P.REST_SLIDER, P.BURNING_HEART] or \
		(kind == P.COMBO_BREAK and cue == Beat.RESCUE):
		if is_instance_valid(_ambience):
			_ambience.accent(kind)
		return
	if kind == P.SPUN_OUT and cue == Beat.TRIGGER and is_instance_valid(_actor):
		var origin: Vector2 = _actor.call("spun_out_origin")
		at = _actor.get_canvas_transform() * origin
	var spacing := 0.038 if kind in [P.BURST, P.SPUN_OUT] else 0.075
	var time := _clock
	for i in range(_pulses.size() - 1, -1, -1):
		if int(_pulses[i][0]) == kind and int(_pulses[i][1]) == cue:
			time = minf(_clock + 0.30, maxf(time, float(_pulses[i][2]) + spacing))
			break
	_pulses.append([kind, cue, time, at, value])
	if is_instance_valid(_ambience) and kind != P.COMBO_BREAK and (kind != P.SPUN_OUT or cue == Beat.TRIGGER):
		_ambience.accent(kind)
	queue_redraw()


func sudden_contact(point: Vector2) -> void:
	if is_instance_valid(_ambience):
		_ambience.accent(P.SUDDEN_DEATH)
	_sudden_contacts.append(Vector3(point.x, point.y, _clock))


func mark(kind: int, count: int, anchor: CanvasItem, state: int) -> void:
	if count < 0:
		_marks.erase(kind)
	else:
		var existing: Array = _marks.get(kind, [])
		var start := _clock if existing.is_empty() else float(existing[3])
		_marks[kind] = [count, anchor, state, start]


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
	while not _casts.is_empty() and _clock - _casts[0].at > 0.72:
		_casts.pop_front()
	if not _casts.is_empty() and is_instance_valid(_actor) and _actor.call("is_power_card_active"):
		var latest: Cast = _casts.back()
		latest.point = _actor.call("power_prop_point", latest.kind)
	for i in range(_pulses.size() - 1, -1, -1):
		if _clock - float(_pulses[i][2]) > _beat_duration(_pulses[i][0], _pulses[i][1]):
			_pulses.remove_at(i)
	while not _sudden_contacts.is_empty() and _clock - _sudden_contacts[0].z >= 0.20:
		_sudden_contacts.pop_front()
	if _single and _pulses.is_empty():
		queue_free()
		return
	if is_instance_valid(_target):
		var at := _target.get_global_transform_with_canvas() * Vector2(0, -65)
		_aim_pos = at if _aim_pos == Vector2.ZERO else _aim_pos.lerp(at, 1.0 - exp(-22.0 * delta))
	queue_redraw()
	_pigment.queue_redraw()


func _draw() -> void:
	if _badge == P.PP_REWORK:
		_cost_clip(Vector2.ZERO, 0.42, 0.88)
		return
	var floor := Vector2.ZERO
	if is_instance_valid(_actor):
		floor = _local(_actor.get_global_transform_with_canvas().origin)
	if is_instance_valid(_target) and _aim_pos != Vector2.ZERO:
		var at := _local(_aim_pos)
		_reticle(at, 21, Color(SHADOW, 0.79), false)
		_reticle(at, 20, Color("#92e7dc", 0.68), true)
	for cast in _casts:
		var t := clampf((_clock - cast.at) / 0.72, 0.0, 1.0)
		var a := _cast_opacity(t)
		if a > 0.001:
			_opening(cast.kind, _local(cast.point), floor, t, a)
	for beat in _pulses:
		var t := (_clock - float(beat[2])) / _beat_duration(beat[0], beat[1])
		if t >= 0.0 and t < 1.0:
			var at: Vector2 = beat[3]
			var kind: int = beat[0]
			var p := _local(at) if at != Vector2.ZERO else _mark_position(kind, null, floor)
			_draw_pulse(kind, int(beat[1]), p, floor, t, int(beat[4]))


func _draw_pigment(canvas: Node2D) -> void:
	if _badge != 0:
		return
	var floor := _local(_actor.get_global_transform_with_canvas().origin) if is_instance_valid(_actor) else Vector2.ZERO
	for hit in _sudden_contacts:
		var at := to_local(Vector2(hit.x, hit.y))
		var t := clampf((_clock - hit.z) / 0.20, 0.0, 1.0)
		var axis := (at - floor).angle()
		var fade := 1.0 - smoothstep(0.24, 1.0, t)
		var radius := 26.0 + 13.0 * t
		canvas.draw_arc(at, radius, axis - 0.84, axis + 1.14, 20, Color(BLOOD.darkened(0.33), fade * 0.86), 7.0, true)
		canvas.draw_arc(at, radius + 3.0, axis - 0.71, axis + 0.76, 20, Color(BLOOD.lightened(0.40), fade), 2.2, true)
	for cast in _casts:
		var t := clampf((_clock - cast.at) / 0.72, 0.0, 1.0)
		var a := _cast_opacity(t)
		if a > 0.001:
			Painting.opening(canvas, cast.kind, _local(cast.point), floor, t, a, INK[cast.kind])
	for beat in _pulses:
		var kind: int = beat[0]
		var cue: int = beat[1]
		var t := (_clock - float(beat[2])) / _beat_duration(kind, cue)
		if t >= 0.0 and t < 1.0:
			var at: Vector2 = beat[3]
			var p := _local(at) if at != Vector2.ZERO else _mark_position(kind, null, floor)
			Painting.pulse(canvas, kind, cue, p, floor, t, INK[kind], _size, at != Vector2.ZERO)


func _cast_opacity(t: float) -> float:
	return smoothstep(0.0, 0.115, t) * (1.0 - smoothstep(0.63, 1.0, t))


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
			P.AI_NO_SUKIMA: return center + Vector2(-7, -24)
			P.SLASH_ALT: return center + Vector2(20, -16)
			P.FREEDOM_DIVE: return center + Vector2(-22, -7)
			P.BACKHAND_FLICK: return center + Vector2(-14, -34)
	if kind in HEALTH:
		return floor + Vector2(-54, -50 - HEALTH.find(kind) * 33)
	if kind in WALLET:
		return floor + Vector2(62 + WALLET.find(kind) * 18, -25)
	if kind in HAND:
		return floor + Vector2(115 + HAND.find(kind) * 27, -13)
	match kind:
		P.NIGHTCORE: return floor + Vector2(-42, -201)
		P.KEY_SEQUENCE: return floor + Vector2(39, -95)
		P.SUDDEN_DEATH: return floor + Vector2(52, -121)
		P.BURST: return floor + Vector2(23, -35)
		P.NUMBER_ONE: return floor + Vector2(-29, -29)
		P.FREEDOM_DIVE: return floor + Vector2(29, -57)
		P.BACKHAND_FLICK: return floor + Vector2(58, -79)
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
		P.VIBRO:
			var n := 13.0
			var press := int(floor(t * n))
			var board := tip + Vector2(-17, 8)
			_prop(5, board, 95, a, -0.07)
			var locus := board + Vector2(-20 if press % 2 == 0 else 21, -6)
			_line(locus + Vector2(0, -15), locus + Vector2(0, 5), Color(IVORY, a * 0.7), 2.1)
			_arc(locus, 10 + fposmod(t * n, 1) * 7, -PI * 0.12, PI * 1.05, ink, 2)
			for i in range(4):
				var d := Vector2(19 + 8 * i, -19 - 5 * i)
				_line(locus - d, locus - d + Vector2(8, 2), Color(IVORY, a * 0.52), 1.5)
		P.REST_SLIDER:
			_slider(tip + Vector2(14, 13), rise, a)
		P.AUTOPILOT:
			_reticle(tip + Vector2(11 + 84 * rise, -19 * rise), lerpf(26, 15, snap), ink, false)
		P.COMPOSURE:
			_ticket(tip + Vector2(-6, 19), -0.22, a * 0.89, Color("#c8ad94"))
			_arc(tip + Vector2(1, 13), 14 + 12 * t, PI + 0.2, TAU - 0.12, Color(CREAM, a * 0.58), 2)
		P.EASY:
			_prop(4, tip + Vector2(12, 13 - 35 * rise), 66, a, -0.12 + t * 0.2)
			_star(tip + Vector2(34, -30), 8, Color(IVORY, a * snap))
		P.MOD_FORM:
			_mod_tray(tip + Vector2(15, 4), 1.0, a, rise, int(_marks.get(kind, [0, null, 3])[2]))
		P.NUMBER_ONE:
			_flag(tip + Vector2(0, 19 - 26 * rise), 1.15, a, t)
		P.PERFECT:
			_seal(tip + Vector2(8, -3 + 20 * snap), 23, a, false)
			_star(tip + Vector2(27, 4), 8, Color(IVORY, a))
		P.PP_REWORK:
			_dial(tip + Vector2(7, 5), 26, a, t * 7.5)
		P.SEE_YOU_NEXT_TIME:
			_arc(tip, lerpf(33, 8, smoothstep(0.13, 0.88, t)), -1.28, TAU - 1.5, ink, 3.8)
			_recovery_cross(tip, 12, Color(CREAM, a * snap))
		P.FREEDOM_DIVE:
			var from := tip + Vector2(-44, -91)
			var to := tip + Vector2(28, 26)
			var q := from.lerp(to, snap) + Vector2(22 * sin(PI * snap), 0)
			_ink_tab(q, 17 + sin(t * PI) * 6, ink, 1.03)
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
	if cue == Beat.DRAW:
		for i in range(2):
			var center := p + Vector2(26 * i - 13, -16 - 31 * move)
			_page(center, -0.21 + i * 0.42, ink, 18 * _size, 26 * _size)
		return
	if cue == Beat.ENERGY:
		var center := p + Vector2(0, -17 - 22 * move)
		_poly(PackedVector2Array([center + Vector2(2, -23), center + Vector2(-13, 2),
			center + Vector2(-2, 2), center + Vector2(-7, 19), center + Vector2(15, -6), center + Vector2(4, -6)]),
			Color(IVORY, a * 0.95))
		return
	if cue == Beat.RESCUE and kind == P.EASY:
		_prop(4, floor + Vector2(-55 + 56 * move, -68 - 69 * sin(move * PI / 2)), 51, a, -t * 0.42)
		_arc(floor + Vector2(0, -137), 18 + 67 * t, -2.83, 0.08, Color(GREEN, a * 0.72), 3)
		return
	match kind:
		P.BURST:
			for i in range(3):
				var slot := p + Vector2(-11 + i * 12, 13 - i * 11) + Vector2(18, -16) * move
				var end := slot + Vector2(11, -11) * (1.0 - 0.51 * move)
				_line(slot, end, Color(SHADOW, a * 0.90), 5.1)
				_line(slot, end, Color(IVORY.lerp(INK[kind], i * 0.27), a), 2.2)
		P.COMPOSURE:
			_small_receipt(p + Vector2(12, 16 - 30 * move), a, true, INK[kind])
		P.FREEDOM_DIVE:
			_arc(p, 11 + 17 * t, -2.85, 0.68 + t * 2.0, ink, 2.5)
			_arc(p + Vector2(5, -2), 5 + 10 * t, -2.86, 0.69, Color(IVORY, a * 0.75), 2)
		P.MOD_FORM:
			if cue == Beat.SELECT:
				_page(p + Vector2(62 * (1.0 - move), -62 * (1.0 - move)), 0.16 * (1.0 - move), ink, 23, 30)
			else:
				_mod_tray(floor + Vector2(99, -58), 0.69, a, move, value)
		P.NIGHTCORE:
			if p.distance_to(floor) > 225:
				_arc(p, 18 + 43 * t, -1.82, 1.8, ink, 4.0)
		P.NUMBER_ONE:
			_flag(p + Vector2(0, -13 * move), 0.48, a, t * 2.5)
		P.PP_REWORK:
			_dial(p, 19 * _size, a, t * 10.0)
		P.SEE_YOU_NEXT_TIME:
			var heal := floor + Vector2(-24 + 48 * move, 0)
			_recovery_cross(heal + Vector2(0, -23 - 41 * move), 10, Color(IVORY, a))
			_line(heal - Vector2(31, 1), heal + Vector2(12, -2), Color(PINK, a * 0.77), 2.8)
		P.SPUN_OUT:
			var turquoise := Color("#7fe4eb")
			if cue == Beat.TRIGGER:
				var edge := 25.0 + 49.0 * move
				draw_set_transform(p, -0.08, Vector2(1.0, 0.54))
				draw_arc(Vector2.ZERO, edge, -1.50, 2.08, 43, Color(turquoise, a * 0.95), 2.5, true)
				draw_set_transform(Vector2.ZERO)
			else:
				var hit := p + Vector2(0, 19)
				for i in range(3):
					var angle := i * TAU / 3.0 - t * 0.87 + value * 0.13
					draw_arc(hit, 12.0 + 28.0 * move, angle, angle + 1.10, 19, Color(turquoise, a * 0.88), 2.5, true)
		P.HARUMACHI:
			_leaf(p + Vector2(-4 + t * 20, -11 + t * t * 53), 11.0, t * 3.6, Color(GREEN, a))
