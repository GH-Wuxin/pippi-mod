extends "res://Pippi/scenes/vfx/pippi_power_ink.gd"

const LIGHT_SHADER := preload("res://Pippi/scenes/vfx/pippi_power_field.gdshader")
const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Wear := preload("res://Pippi/scenes/creature_visuals/pippi_power_wear.gd")
const Beat := preload("res://Pippi/scenes/vfx/pippi_power_painting.gd").Beat
const NIGHT_VIOLET := Color("#a849f9")
const NIGHT_EDGE := Color("#e5acf9")
const BODY_PAINT := [P.BURST, P.KEY_SEQUENCE, P.COMPOSURE, P.EASY, P.PERFECT, P.NUMBER_ONE]
const SUDDEN_DRAIN_TIME := 0.77

var _marks: Dictionary[int, Array]
var _kicks: Dictionary[int, float] = {}
var _field := ColorRect.new()
var _field_material := ShaderMaterial.new()
var _field_strength := 0.0
var _sudden_ready := 0.0
var _sudden_ink := 0.0
var _sudden_draw_at := -99.0
var _sudden_lost_at := -1.0
var _sudden_drain := 0.0
var _hidden_ink := 0.0
var _headphones := 0.0
var _glass_presence := 0.0
var _glass_fill := 0.0
var _disk_presence := 0.0
var _guard_presence := 0.0
var _guard_hit := 0.0
var _heart_presence := 0.0
var _heart_ready := 0.0
var _clasp_presence := 0.0
var _clasp_split := 0.0
var _score := Vector4.ZERO
var _score_reacting := false
var _constellation := 0.0
var _galaxy_energy_at := -99.0
var _galaxy_draw_at := -99.0
var _burst_presence := 0.0
var _burst_count := -1
var _burst_reload_at := -99.0
var _key_presence := 0.0
var _key_press := 0
var _key_pressed_at := -99.0
var _perfect_split_at := -99.0


func bind(marks: Dictionary[int, Array]) -> void:
	_marks = marks


func _ready() -> void:
	super()
	show_behind_parent = true
	_field_material.shader = LIGHT_SHADER
	_field.material = _field_material
	_field.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_field.position = Vector2(-201, -291)
	_field.size = Vector2(402, 333)
	_field.show_behind_parent = true
	_field.hide()
	add_child(_field)


func accent(kind: int, cue: int = Beat.TRIGGER) -> void:
	_kicks[kind] = _clock
	if kind == P.PERFECT and cue == Beat.SPENT:
		_perfect_split_at = _clock
	if kind == P.GALAXY_COLLAPSE:
		match cue:
			Beat.ENERGY: _galaxy_energy_at = _clock
			Beat.DRAW: _galaxy_draw_at = _clock


func draw_sudden_replay() -> void:
	_sudden_draw_at = _clock


func tap_keys(key: int) -> void:
	_key_press = key
	_key_pressed_at = _clock


func _exit_tree() -> void:
	var actor := get_parent()
	if is_instance_valid(actor) and not actor.is_queued_for_deletion():
		actor.set_nightcore_headphones(0.0, 0.0)
		actor.paint_body(Vector4.ZERO, Vector2.ZERO, _clock)
		actor.set_half_time_glass(0.0, 0.0, 0.0, _clock)
		actor.set_spun_out_disk(0.0, 0.0, 0.0)
		actor.set_rest_guard(0.0, 0.0, _clock)
		actor.set_combo_clasp(0.0, 0.0)
		actor.clear_power_wear()


func update_frame(clock: float) -> void:
	var delta := maxf(0.0, clock - _clock)
	var blend := 1.0 - exp(-15.0 * delta)
	_clock = clock
	for kind in Wear.STYLES:
		var worn: Array = _marks.get(kind, [])
		var count := -1 if worn.is_empty() else int(worn[0])
		var state := 0 if worn.is_empty() else int(worn[2])
		get_parent().update_power_wear(kind, count, state, _kick(kind), delta)
	var sudden: Array = _marks.get(P.SUDDEN_DEATH, [])
	var hidden: Array = _marks.get(P.HIDDEN, [])
	var intangible := not hidden.is_empty() and int(hidden[0]) > 0
	var heart: Array = _marks.get(P.BURNING_HEART, [])
	var burning := not heart.is_empty()
	var burst: Array = _marks.get(P.BURST, [])
	var keys: Array = _marks.get(P.KEY_SEQUENCE, [])
	var previous_threads := _burst_presence > 0.0 or _key_presence > 0.0
	var ready_studs := -1 if burst.is_empty() else int(burst[0])
	if ready_studs > _burst_count:
		_burst_reload_at = _clock
	_burst_count = ready_studs
	_burst_presence = move_toward(_burst_presence, float(not burst.is_empty()), delta * 6.2)
	var key_strength := 0.0 if keys.is_empty() else (0.58 if int(keys[2]) == 0 else 1.0)
	_key_presence = move_toward(_key_presence, key_strength, delta * 5.0)
	var previous_score := _score.length_squared() > 0.0 or _score_reacting
	var previous_constellation := _constellation > 0.0
	var score_wanted := Vector4(float(_marks.has(P.COMPOSURE)), float(_marks.has(P.EASY)),
		float(_marks.has(P.PERFECT)), float(_marks.has(P.NUMBER_ONE)))
	_score = _score.lerp(score_wanted, blend * 0.72)
	if _score.length_squared() < 0.00001:
		_score = Vector4.ZERO
	var score_reaction := Vector3(_kick(P.COMPOSURE), _kick(P.EASY), _kick(P.NUMBER_ONE))
	_score_reacting = score_reaction.length_squared() > 0.00001
	_constellation = lerpf(_constellation, 1.0 if _marks.has(P.GALAXY_COLLAPSE) else 0.0, blend)
	if _constellation < 0.003:
		_constellation = 0.0
	if (not sudden.is_empty() or _sudden_ink > 0.0 or intangible or _hidden_ink > 0.0 or burning or _heart_presence > 0.0
			or previous_score or _score.length_squared() > 0.0 or _score_reacting or previous_constellation or _constellation > 0.0
			or previous_threads or _burst_presence > 0.0 or _key_presence > 0.0):
		_update_sudden(sudden, delta, blend)
		_hidden_ink = lerpf(_hidden_ink, 1.0 if intangible else 0.0, blend)
		_heart_presence = lerpf(_heart_presence, 1.0 if burning else 0.0, blend)
		var fuel := burning and int(heart[0]) > 0
		_heart_ready = lerpf(_heart_ready, 1.0 if fuel else 0.0, blend)
		if _hidden_ink <= 0.003:
			_hidden_ink = 0.0
		if _heart_presence <= 0.003:
			_heart_presence = 0.0
		var draw_age := _clock - _sudden_draw_at
		var charge := smoothstep(0.0, 0.065, draw_age) * (1.0 - smoothstep(0.10, 0.34, draw_age))
		var sudden_paint := Vector4(_sudden_ink, _sudden_ready, maxf(charge * 0.73, _kick(P.SUDDEN_DEATH)), _sudden_drain)
		var hidden_paint := Vector2(_hidden_ink, _kick(P.HIDDEN))
		var heart_paint := Vector3(_heart_presence, _heart_ready, _kick(P.BURNING_HEART))
		var easy: Array = _marks.get(P.EASY, [0])
		var orbit_beat := Vector2(1.0 - smoothstep(0.06, 0.52, _clock - _galaxy_energy_at),
			1.0 - smoothstep(0.11, 0.58, _clock - _galaxy_draw_at))
		var burst_stitches := Vector4(_burst_presence, maxi(0, ready_studs), int(burst[2]) if not burst.is_empty() else 0, _kick(P.BURST))
		var key_heat := 1.0 - smoothstep(0.05, 0.68, _clock - _key_pressed_at)
		var key_threads := Vector4(_key_presence, int(keys[0]) if not keys.is_empty() else 0, _key_press, key_heat)
		var refill := clampf((_clock - _burst_reload_at) / 0.46, 0.0, 1.0)
		var split_age := _clock - _perfect_split_at
		var split := clampf(split_age / 0.58, 0.0, 1.0) if split_age < 0.80 and score_wanted.z < 0.5 else 0.0
		get_parent().paint_body(sudden_paint, hidden_paint, _clock, heart_paint, _score, score_reaction,
			Vector2(_constellation, _kick(P.GALAXY_COLLAPSE)), int(easy[0]), orbit_beat,
			burst_stitches, key_threads, Vector2(refill, split))
	var glass: Array = _marks.get(P.HALF_TIME, [])
	if not glass.is_empty() or _glass_presence > 0.0:
		var present := not glass.is_empty()
		var fill := 0.0
		if present:
			fill = clampf(float(glass[0]) / maxf(1.0, float(glass[2])), 0.0, 1.0)
		_glass_presence = lerpf(_glass_presence, 1.0 if present else 0.0, blend)
		_glass_fill = lerpf(_glass_fill, fill, blend * 0.83)
		if _glass_presence <= 0.003:
			_glass_presence = 0.0
		get_parent().set_half_time_glass(_glass_presence, _glass_fill, _kick(P.HALF_TIME), _clock)
	var spinning := _marks.has(P.SPUN_OUT)
	if spinning or _disk_presence > 0.0:
		_disk_presence = lerpf(_disk_presence, 1.0 if spinning else 0.0, blend)
		if _disk_presence <= 0.003:
			_disk_presence = 0.0
		get_parent().set_spun_out_disk(_disk_presence, _kick(P.SPUN_OUT), delta)
	var rail: Array = _marks.get(P.REST_SLIDER, [0])
	var guarding := int(rail[0]) > 0
	var guard_hit := _kick(P.REST_SLIDER)
	if guarding or _guard_presence > 0.0 or _guard_hit > 0.0 or guard_hit > 0.0:
		_guard_presence = lerpf(_guard_presence, 1.0 if guarding else 0.0, blend)
		_guard_hit = guard_hit
		if _guard_presence <= 0.004:
			_guard_presence = 0.0
		get_parent().set_rest_guard(_guard_presence, _guard_hit, _clock, int(rail[0]))
	var clasped := _marks.has(P.COMBO_BREAK)
	var breaking := _kick(P.COMBO_BREAK)
	if clasped or _clasp_presence > 0.0 or _clasp_split > 0.0 or breaking > 0.0:
		_clasp_presence = lerpf(_clasp_presence, 1.0 if clasped else 0.0, blend)
		_clasp_split = breaking
		if _clasp_presence <= 0.004:
			_clasp_presence = 0.0
		get_parent().set_combo_clasp(_clasp_presence, _clasp_split)
	_update_nightcore(blend)


func _update_sudden(mark: Array, delta: float, blend: float) -> void:
	if not mark.is_empty():
		if _sudden_drain > 0.0:
			queue_redraw()
		_sudden_lost_at = -1.0
		_sudden_drain = 0.0
		_sudden_ink = move_toward(_sudden_ink, 1.0, delta * 5.3)
		_sudden_ready = lerpf(_sudden_ready, float(int(mark[2]) > 0), blend)
	elif _sudden_ink > 0.0:
		if _sudden_lost_at < 0.0:
			_sudden_lost_at = _clock
		_sudden_drain = minf(1.0, (_clock - _sudden_lost_at) / SUDDEN_DRAIN_TIME)
		if _sudden_drain >= 1.0:
			_sudden_ink = 0.0
			_sudden_ready = 0.0
		queue_redraw()


func _draw_sudden_drain() -> void:
	var part := _sudden_drain
	var light := smoothstep(0.20, 0.45, part) * (1.0 - smoothstep(0.65, 0.99, part))
	if light <= 0.002:
		return
	var hem := to_local(get_parent().call("sudden_hem_position"))
	for side: float in [-1.0, 1.0]:
		var origin := hem + Vector2(13 * side, -14)
		var pull := hem + Vector2(42 * side, 11)
		var ground := Vector2(37 * side, -5.0)
		var head := (part - 0.22) * 1.76 - (0.095 if side > 0.0 else 0.0)
		Pigment.trail(self, origin, pull, ground, head, 0.38, 6.5, Color("#fc8063", light * 0.82))
		Pigment.trail(self, origin + Vector2(2 * side, 8), pull + Vector2(7 * side, 5), ground,
			head - 0.04, 0.23, 3.0, Color("#ffe1a8", light * 0.87))


func _update_nightcore(blend: float) -> void:
	var listening := _marks.has(P.NIGHTCORE)
	var beat := _kick(P.NIGHTCORE)
	if listening or _headphones > 0.0:
		_headphones = lerpf(_headphones, 1.0 if listening else 0.0, blend)
		if _headphones <= 0.004:
			_headphones = 0.0
		get_parent().set_nightcore_headphones(_headphones, beat)
	var was_glowing := _field_strength > 0.003
	_field_strength = lerpf(_field_strength, 1.0 if listening else 0.0, blend)
	_field.visible = _field_strength > 0.003
	if _field.visible:
		_field_material.set_shader_parameter("nightcore", true)
		_field_material.set_shader_parameter("strength", _field_strength)
		_field_material.set_shader_parameter("tint", NIGHT_VIOLET)
		_field_material.set_shader_parameter("clock", fmod(_clock, 240.0))
		_field_material.set_shader_parameter("rush", beat)
	if was_glowing or _field.visible:
		queue_redraw()


func _kick(kind: int) -> float:
	return 1.0 - smoothstep(0.05, 0.52, _clock - _kicks.get(kind, -99.0))


func _draw() -> void:
	_draw_sudden_drain()
	if _headphones > 0.004:
		_nightcore(_headphones)


func _nightcore(a: float) -> void:
	var surge := _kick(P.NIGHTCORE)
	var floor := Vector2(0, -11)
	var radius := Vector2(114, 23)
	_ellipse_segment(floor, radius, 0.0, TAU, Color(NIGHT_VIOLET, a * (0.22 + 0.39 * surge)), 3.7)
	if surge > 0.025:
		var ring := radius * (1.0 + 0.63 * (1.0 - surge))
		_ellipse_segment(floor, ring, 0.0, TAU, Color(NIGHT_EDGE, a * surge * 0.90), 2.4)


func _ellipse_segment(p: Vector2, radius: Vector2, from: float, to: float, color: Color, thickness: float) -> void:
	var points := PackedVector2Array()
	for i in range(41):
		var angle := lerpf(from, to, i / 40.0)
		points.append(p + Vector2.from_angle(angle) * radius)
	_stroke(points, color, thickness)
