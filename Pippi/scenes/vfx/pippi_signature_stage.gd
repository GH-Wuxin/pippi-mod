extends Node2D

signal painted_contact(point: Vector2)

const Brush := preload("res://Pippi/scenes/vfx/pippi_combat_fx_brush.gd")
const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Painting := preload("res://Pippi/scenes/vfx/pippi_attack_painting.gd")

const Attack := Painting.Signature

const RELEASE := 0.58
const SOOT := Color("#2d272a")
const SAND := Color("#b4a38b")
const OLD_GOLD := Color("#e4c395")
const PARCHMENT := Color("#f2dec1")
const INK_ROSE := Color("#a77578")

class GroundPulse:
	var floor: Vector2
	var at: float

	func _init(place: Vector2, time: float) -> void:
		floor = place
		at = time

var strike_count := 0
var _kind := 0
var _age := 0.0
var _first_hit := -1.0
var _last_strike := -4.0
var _finish_time := -1.0
var _caster_floor := Vector2.ZERO
var _last_target := Vector2.ZERO
var _figure: Node2D
var _focus := Vector2.ZERO
var _has_focus := false
var _sweep := false
var _centers: Array[Vector2] = []
var _feet: Array[Vector2] = []
var _pulses: Array[GroundPulse] = []
var _last_wave: PackedVector2Array = []
var _dust: Texture2D
var _ground_dust: Texture2D
var _pigment: Node2D
var _contacts: Array[Array] = []


func _ready() -> void:
	Brush.prepare(self)
	_dust = Brush.texture(Brush.DUST)
	_ground_dust = Brush.texture(Brush.GROUND_DUST)
	_pigment = Pigment.layer(self, _draw_pigment)


func begin(kind: int, floor: Vector2, centers: Array[Vector2], feet: Array[Vector2], phase := 0,
		figure: Node2D = null, focus := Vector2.ZERO, has_focus := false) -> void:
	_kind = kind
	_caster_floor = floor
	_centers = centers
	_feet = feet
	_figure = figure
	_focus = focus
	_sweep = phase > 0
	_has_focus = has_focus


func strike(target: Vector2) -> void:
	if strike_count == 0:
		_first_hit = _age
	if _kind == Attack.BLACK:
		if _age - _last_strike > 0.055:
			_last_wave.clear()
		var floor := _floor_for(target)
		for i in range(_pulses.size() - 1, -1, -1):
			if _pulses[i].floor.is_equal_approx(floor):
				_pulses.remove_at(i)
		_pulses.append(GroundPulse.new(floor, _age))
		if not _last_wave.has(floor):
			_last_wave.append(floor)
	_last_strike = _age
	var origin := _last_target if strike_count > 0 and _kind == Attack.STREAM else _hand_origin()
	_last_target = target
	_contacts.append([target, _age, strike_count, origin])
	strike_count += 1
	painted_contact.emit(target)


func finish() -> void:
	_finish_time = _age


func _process(delta: float) -> void:
	_age += delta
	if _finish_time >= 0.0 and _age >= _finish_time + RELEASE:
		queue_free()
		return
	while not _pulses.is_empty() and _age - _pulses[0].at >= 0.31:
		_pulses.pop_front()
	while not _contacts.is_empty() and _age - float(_contacts[0][1]) >= 0.43:
		_contacts.pop_front()
	queue_redraw()
	_pigment.queue_redraw()


func _draw_pigment(canvas: Node2D) -> void:
	var newest := {}
	for i in range(_contacts.size() - 1, -1, -1):
		var contact: Array = _contacts[i]
		var point: Vector2 = contact[0]
		if _kind in [Attack.BLACK, Attack.FLASHLIGHT] and newest.has(point):
			continue
		newest[point] = true
		Painting.contact(canvas, _kind, to_local(point), to_local(_floor_for(point)) - Vector2(0, 15),
			to_local(contact[3]), int(contact[2]), 0, (_age - float(contact[1])) / 0.43)


func _hand_origin() -> Vector2:
	if is_instance_valid(_figure):
		var hand: Vector2 = _figure.signature_source_point(_kind)
		if hand.is_finite():
			return hand
	return _caster_floor + Vector2(60, -112)


func _floor_for(target: Vector2) -> Vector2:
	var closest := -1
	var distance := INF
	for i in range(_centers.size()):
		var to_target := _centers[i].distance_squared_to(target)
		if to_target < distance:
			distance = to_target
			closest = i
	return _feet[closest] if closest >= 0 and distance < 64.0 * 64.0 else target + Vector2(0, 70)


func _draw() -> void:
	match _kind:
		Attack.BLACK:
			_draw_black()
		Attack.FLASHLIGHT:
			_draw_flashlight()
		Attack.STREAM:
			if strike_count > 1 and _finish_time >= 0.0:
				_draw_stream_finish()


func _draw_step(at: Vector2, time: float, heavy: bool) -> void:
	var t := time / (0.46 if heavy else 0.25)
	if t < 0.0 or t >= 1.0:
		return
	var fade := 1.0 - smoothstep(0.1, 1.0, t)
	var width := (104.0 if heavy else 66.0) + 82.0 * ease(t, 0.48)
	Brush.stamp(self, _ground_dust, at - Vector2(0.0, 8.0 * t), Vector2(width, width * 0.35),
		Color(SAND, fade * (0.72 if heavy else 0.51)), 0.03)
	for i in range(5 if heavy else 3):
		var direction := -1.0 if i % 2 == 0 else 1.0
		var offset := Vector2(direction * (15.0 + float(i) * 7.0) * ease(t, 0.55), -t * (14.0 + 5.0 * i))
		var size := lerpf(11.0, 23.0, t)
		Brush.stamp(self, _dust, at + offset, Vector2(size, size * 0.63),
			Color(SAND, fade * 0.47), 0.5 * i)


func _draw_black() -> void:
	for pulse in _pulses:
		var t := clampf((_age - pulse.at) / 0.31, 0.0, 1.0)
		var at := to_local(pulse.floor) - Vector2(0, 16)
		var spread := ease(t, 0.50)
		var radius := 28.0 + 91.0 * spread
		var alpha := (1.0 - t) * 0.91
		Brush.stamp(self, _ground_dust, at, Vector2(radius * 2.45, 39.0 + 16.0 * t),
			Color(SOOT, alpha * 0.95), -0.06)
		_low_wave(at, radius, t, Color(SAND, alpha * 0.73))
		_shake_dust(at, spread, alpha, false)
	if _finish_time >= 0.0 and strike_count > 0:
		var end := clampf((_age - _finish_time) / 0.52, 0.0, 1.0)
		var fade := 1.0 - smoothstep(0.10, 1.0, end)
		for foot in _last_wave:
			var at := to_local(foot) - Vector2(0.0, 17.0)
			_low_wave(at, 56.0 + 112.0 * ease(end, 0.46), end, Color(SAND, fade * 0.71))
			_draw_step(at, _age - _finish_time, true)
			_shake_dust(at, end, fade, true)


func _shake_dust(at: Vector2, spread: float, alpha: float, ending: bool) -> void:
	for side: float in [-1.0, 1.0]:
		var rise := (26.0 if ending else 14.0) + spread * (48.0 if ending else 27.0)
		var offset := Vector2(side * (36.0 + (64.0 if ending else 29.0) * spread), -rise)
		var size := Vector2(57, 76) if ending else Vector2(47, 48)
		Brush.stamp(self, _dust, at + offset * 0.87, size * (0.84 + spread),
			Color(SOOT, alpha * 0.50), side * 0.24)
		Brush.stamp(self, _dust, at + offset, size * (0.72 + spread),
			Color(SAND, alpha * 0.76), side * 0.47)


func _low_wave(at: Vector2, radius: float, time: float, tint: Color) -> void:
	var orbit := Vector2(radius, radius * 0.24)
	for i in range(3):
		var start := -0.33 + TAU * float(i) / 3.0 + time * 0.22
		var outer := PackedVector2Array()
		var inner := PackedVector2Array()
		for j in range(13):
			var t := float(j) / 12.0
			var ray := Vector2.from_angle(start + t * 1.72)
			var edge := 1.0 + 0.045 * sin(24.0 * t + i * 4.0)
			var thickness := (1.0 + 18.0 * sin(t * PI)) / radius
			outer.append(at + ray * orbit * edge)
			inner.append(at + ray * orbit * (edge - thickness))
		inner.reverse()
		outer.append_array(inner)
		draw_colored_polygon(outer, tint)


func _draw_flashlight() -> void:
	if _centers.is_empty():
		return
	var left := _centers[0]
	var right := left
	for point in _centers:
		if point.x < left.x:
			left = point
		if point.x > right.x:
			right = point
	var phase := 0.5 - 0.5 * cos(minf(_age / 0.56, 3.0) * PI)
	var position := _focus if _has_focus and not _sweep else left.lerp(right, phase)
	var floor := to_local(position) + Vector2(0, 17)
	var lamp := to_local(_hand_origin())
	var across := (floor - lamp).normalized().orthogonal()
	var beam_width := 78.0 if _sweep else 49.0
	var fade := smoothstep(0.05, 0.29, _age)
	if _finish_time >= 0.0:
		fade *= 1.0 - smoothstep(0.0, 0.35, _age - _finish_time)
	for strip in range(10):
		var a := float(strip) / 5.0 - 1.0
		var b := float(strip + 1) / 5.0 - 1.0
		var color_a := Color(OLD_GOLD, fade * 0.29 * cos(a * PI * 0.5))
		var color_b := Color(OLD_GOLD, fade * 0.29 * cos(b * PI * 0.5))
		draw_polygon(PackedVector2Array([
			lamp + across * (6.0 * a), lamp + across * (6.0 * b),
			floor + across * (beam_width * b), floor + across * (beam_width * a),
		]), PackedColorArray([Color(color_a, color_a.a * 0.15), Color(color_b, color_b.a * 0.15), color_b, color_a]))
	Brush.stamp(self, _ground_dust, floor - Vector2(0, 5), Vector2(beam_width * 1.9, 42),
		Color(OLD_GOLD, 0.35 * fade), 0.12)
	draw_circle(lamp, 5.2, Color(PARCHMENT, 0.84 * fade), true, -1.0, true)
	for i in range(3):
		var t := fposmod(_age * (0.24 + float(i % 3) * 0.07) + float(i) * 0.21, 1.0)
		var motes := lamp.lerp(floor, t) + across * (sin(i * 23.0 + _age) * 27.0 * t)
		var alpha := smoothstep(0.08, 0.32, t) * (1.0 - smoothstep(0.78, 1.0, t))
		draw_circle(motes, 1.4 + float(i % 3) * 0.48, Color(PARCHMENT, fade * alpha * 0.60), true, -1.0, true)


func _draw_stream_finish() -> void:
	var t := clampf((_age - _finish_time) / 0.5, 0.0, 1.0)
	var alpha := 1.0 - smoothstep(0.14, 1.0, t)
	var at := to_local(_last_target)
	var radius := 38.0 + 68.0 * ease(t, 0.45)
	Brush.stamp(self, _dust, at - Vector2(0.0, 13.0 * t), Vector2(radius * 2.0, radius * 1.6),
		Color(INK_ROSE, alpha * 0.52), -0.42 - t)
	_low_wave(at + Vector2(0, 18), radius * 1.19, t, Color(INK_ROSE, alpha * 0.67))
	for i in range(11):
		var angle := -PI * (float(i) + 0.7) / 11.0
		var ray := Vector2.from_angle(angle)
		var grain := at + ray * (17.0 + radius * (0.64 + float(i % 3) * 0.24))
		_draw_ink_chip(grain, ray, 3.0 + float(i % 3) * 2.7, Color(PARCHMENT, alpha * 0.79))


func _draw_ink_chip(at: Vector2, axis: Vector2, size: float, tint: Color) -> void:
	var edge := axis.orthogonal() * size * 0.35
	draw_colored_polygon(PackedVector2Array([
		at + axis * size, at + edge, at - axis * size * 0.44, at - edge * 0.64,
	]), tint)
