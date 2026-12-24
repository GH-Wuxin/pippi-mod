extends Node2D

const Painting := preload("res://Pippi/scenes/vfx/pippi_attack_painting.gd")
const BlackWave := preload("res://Pippi/scenes/vfx/pippi_black_wave.gd")
const AimLock := preload("res://Pippi/scenes/vfx/pippi_aim_lock_fx.gd")
const Moves := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")
const Special := Painting.Signature
const Paint := preload("res://Pippi/scenes/vfx/pippi_deck_particles.gd")
const Impacts := preload("res://Pippi/scenes/vfx/pippi_attack_impacts.gd")

class Hit:
	var center: Vector2
	var floor: Vector2
	var source: Vector2
	var time: float
	var beat: int
	var layer: Node2D
	var opens_wave: bool

	func _init(at: Vector2, feet: Vector2, start: Vector2, age: float, index: int,
			rear: Node2D, starts_wave: bool) -> void:
		center = at
		floor = feet
		source = start
		time = age
		beat = index
		layer = rear
		opens_wave = starts_wave


var strike_count := 0
var style := 0
var phase := 0
var accent_kind := 0
var _age := 0.0
var _finished := -1.0
var _caster_floor := Vector2.ZERO
var _figure: Node2D
var _centers: Array[Vector2] = []
var _feet: Array[Vector2] = []
var _strike_marks: Array[Hit] = []
var _back_points: Array[Vector2] = []
var _back_emitters: Array[Node2D] = []
var _black_wave: BlackWave
var _focus := Vector2.INF
var _accent_point := Vector2.ZERO
var _accent_size := 1.0
var _last_wave := -1
var _target_hits: Dictionary[int, int] = {}
var _lead := 0.36
var _spacing := 0.22
var _slider_start := 0.0
var _slider_from := 0.0
var _slider_distance := 0.0
var _slider_arrival := -1.0
var _paint := Paint.new()


func _ready() -> void:
	add_child(_paint)


func begin(kind: int, actor_floor: Vector2, centers: Array[Vector2], feet: Array[Vector2], beat: int,
		figure: Node2D = null, focus := Vector2.ZERO, focused := false) -> void:
	style = kind
	phase = beat
	_caster_floor = actor_floor
	_figure = figure
	_centers = centers
	_feet = feet
	_focus = focus if focused else Vector2.INF
	if kind == Special.BLACK:
		_black_wave = BlackWave.new()
		for at in centers:
			_black_wave.add_target(at, _rear_for(at))


func time_attack(lead: float, spacing: float) -> void:
	_lead = maxf(0.06, lead)
	_spacing = maxf(0.10, spacing)


func attach_targets(positions: Array[Vector2], layers: Array) -> void:
	for i in range(positions.size()):
		var layer := layers[i] as CanvasItem
		if not is_instance_valid(layer):
			continue
		var emitter := Paint.new()
		emitter.name = &"PippiAttackAftershock"
		layer.add_child(emitter)
		emitter.draw.connect(_draw_rear.bind(emitter))
		_back_points.append(positions[i])
		_back_emitters.append(emitter)


func strike(point: Vector2, beat := -1) -> void:
	if beat < 0:
		beat = strike_count
	strike_count += 1
	var rear := _rear_for(point)
	# Each wave contacts every target. Count visits to that target so the
	# return direction stays correct with an even number of enemies.
	if style in [Moves.Style.REPEAT_SLIDER, Moves.Style.FULL_SCREEN_JUMP]:
		var target_id := rear.get_instance_id() if is_instance_valid(rear) else hash(point.round())
		beat = _target_hits.get(target_id, 0)
		_target_hits[target_id] = beat + 1
	_strike_marks.append(Hit.new(point, _floor_for(point), _source_point(), _age, beat, rear, beat != _last_wave))
	if style == Moves.Style.REPEAT_SLIDER and beat != _last_wave:
		_slider_start = _age
		_slider_from = _slider_distance
		_slider_arrival = -1.0
	_last_wave = beat
	if _black_wave != null:
		_black_wave.hit(point, _age)
	elif style != Moves.Style.AIM_LOCK and style != Moves.Style.OOPARTS:
		var back := rear as Paint if is_instance_valid(rear) else _paint
		Impacts.land(_paint, back, style, point, _floor_for(point), beat, phase, strike_count - 1)


func finish() -> void:
	if _finished < 0.0:
		_finished = _age


func accent(kind: int, point: Vector2, size: float) -> void:
	accent_kind = kind
	_accent_point = to_local(point)
	_accent_size = clampf(size, 0.55, 1.52)
	finish()


func _rear_for(point: Vector2) -> Node2D:
	var closest: Node2D = null
	var distance := 132.0 * 132.0
	for i in range(_back_points.size()):
		var delta := _back_points[i].distance_squared_to(point)
		if delta < distance and is_instance_valid(_back_emitters[i]):
			distance = delta
			closest = _back_emitters[i]
	return closest


func _source_point() -> Vector2:
	if is_instance_valid(_figure):
		if style == Moves.Style.TOUCH and _figure.has_method("tablet_pad"):
			var pad: Vector2 = _figure.call("tablet_pad", phase)
			if pad.is_finite():
				return _figure.to_global(pad)
		if _figure.has_method("signature_source_point"):
			var tip: Vector2 = _figure.call("signature_source_point", style)
			if tip.is_finite():
				return tip
		if _figure.has_method("action_hand_position"):
			return _figure.call("action_hand_position")
	return _caster_floor + Vector2(36, -128)


func _floor_for(point: Vector2) -> Vector2:
	var distance := 132.0 * 132.0
	var floor := point + Vector2(0, 62)
	for i in range(_centers.size()):
		var delta := _centers[i].distance_squared_to(point)
		if delta < distance and i < _feet.size():
			distance = delta
			floor = _feet[i]
	return floor


func _process(delta: float) -> void:
	if _finished < 0.0:
		delta *= float(get_meta("pippi_motion_rate", 1.0))
	_age += delta
	if style == Moves.Style.REPEAT_SLIDER and _last_wave >= 0:
		var goal := float(_last_wave + 1)
		if _slider_distance < goal:
			var t := clampf((_age - _slider_start) / (_spacing * 0.89), 0.0, 1.0)
			_slider_distance = lerpf(_slider_from, goal, lerpf(t, smoothstep(0.0, 1.0, t), 0.52))
			if t == 1.0:
				_slider_arrival = _age
	var recovery := 0.78 if _black_wave != null else 0.66
	if _finished >= 0.0 and _age - _finished >= recovery:
		queue_free()
		return
	while not _strike_marks.is_empty() and _age - _strike_marks[0].time > 0.48:
		_strike_marks.pop_front()
	if _black_wave != null:
		_black_wave.update(_age, _finished)
	elif style != Moves.Style.AIM_LOCK and style != Moves.Style.OOPARTS:
		for layer in _back_emitters:
			if is_instance_valid(layer):
				layer.queue_redraw()
	queue_redraw()


func _draw() -> void:
	if accent_kind != 0:
		Painting.accent(self, accent_kind, _accent_point, _accent_size, _age / 0.48)
		return
	if _black_wave != null:
		for hit in _strike_marks:
			BlackWave.contact(self, to_local(hit.center), to_local(hit.source), _age - hit.time, hit.beat)
		if _finished >= 0.0:
			_black_wave.draw_release(self, _age - _finished)
		return
	if style == Moves.Style.AIM_LOCK:
		if strike_count == 0 and _finished < 0.0 and not _centers.is_empty():
			AimLock.acquire(self, to_local(_source_point()), to_local(_centers[0]), _age)
		for hit in _strike_marks:
			AimLock.impact(self, to_local(hit.source), to_local(hit.center), _age - hit.time)
		return
	if style == 0 or style == Moves.Style.OOPARTS:
		return
	if style == Special.FLASHLIGHT:
		_flashlight()
	elif strike_count == 0 and _finished < 0.0 and not _centers.is_empty():
		Painting.windup(self, style, to_local(_source_point()), to_local(_centers[0]), _age / _lead)
	if style == Moves.Style.REPEAT_SLIDER and _last_wave >= 0 and not _centers.is_empty():
		var left := _centers[0]
		var right := left
		for point in _centers:
			if point.x < left.x:
				left = point
			if point.x > right.x:
				right = point
		var fade := 1.0 if _slider_arrival < 0.0 else 1.0 - smoothstep(0.055, 0.22, _age - _slider_arrival)
		Painting.Chart.slider_beat(self, to_local(left), to_local(right), _slider_distance, fade)
	var life := Painting.contact_time(style)
	for hit in _strike_marks:
		var t := (_age - hit.time) / life
		if t >= 1.0:
			continue
		if hit.opens_wave and _centers.size() > 1 and (style == Moves.Style.FULL_SCREEN_JUMP or
				(style == Moves.Style.COMBO_X2 and phase == 1)):
			_group_path(hit, t)
		Painting.contact(self, style, to_local(hit.center), to_local(hit.floor),
			to_local(hit.source), hit.beat, phase, t)


func _draw_rear(layer: Node2D) -> void:
	if _black_wave != null or style in [0, Moves.Style.AIM_LOCK, Moves.Style.OOPARTS]:
		return
	for hit in _strike_marks:
		if hit.layer == layer:
			Painting.aftershock(layer, style, layer.to_local(hit.center), layer.to_local(hit.floor),
				hit.beat, phase, (_age - hit.time) / 0.45)


func _group_path(hit: Hit, t: float) -> void:
	var left := hit.center
	var right := hit.center
	for at in _centers:
		if at.x < left.x:
			left = at
		if at.x > right.x:
			right = at
	Painting.group_path(self, style, to_local(left), to_local(right), hit.beat, t)


func _flashlight() -> void:
	if _centers.is_empty():
		return
	var alpha := smoothstep(0.03, 0.17, _age)
	if _finished >= 0.0:
		alpha *= 1.0 - smoothstep(0.04, 0.4, _age - _finished)
	var destination := _focus
	if not destination.is_finite():
		var left := _centers[0]
		var right := _centers[0]
		for at in _centers:
			if at.x < left.x:
				left = at
			if at.x > right.x:
				right = at
		destination = left.lerp(right, 0.5 - cos(_age * 4.8) * 0.5)
	var flare := 0.0
	if not _strike_marks.is_empty():
		flare = 1.0 - smoothstep(0.0, 0.13, _age - _strike_marks[-1].time)
	Painting.light_beam(self, to_local(_source_point()), to_local(destination), alpha, flare)


func _exit_tree() -> void:
	for layer in _back_emitters:
		if is_instance_valid(layer) and not layer.is_queued_for_deletion():
			layer.queue_free()
