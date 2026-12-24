extends Node2D

const Pen := preload("res://Pippi/scenes/creature_visuals/pippi_power_flipbook.gd")
const StylusArt := preload("res://Pippi/images/creature_visuals/pippi/stylus/power_stylus.png")
const RigGeometry := preload("res://Pippi/scenes/creature_visuals/performer/bones.gd")
const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Ballistic := preload("res://Pippi/scenes/creature_visuals/pippi_ballistic.gd")
const MIN_WINDUP := 0.16
const LATE_RESOLUTION := 0.70
const THROW_SWING := 0.075
const CATCH_HOLD := 0.09
const HAND_ANGLE := -0.50
const CATCH_ANGLE := -0.96
const INK := Color("#fad3aa")

class Contact:
	var point: Vector2
	var beat: int
	var stage: Node2D

	func _init(at: Vector2, index: int, painting: Node2D) -> void:
		point = at
		beat = index
		stage = painting

	func paint() -> void:
		if is_instance_valid(stage) and not stage.is_queued_for_deletion():
			stage.call("strike", point, beat)
			stage.call("finish")

var _body: Node2D
var _contacts: Array[Contact] = []
var _age := 0.0
var _release_at := -1.0
var _recoil := false
var _launched := false
var _launched_at := 0.0
var _returning := false
var _caught_at := -1.0
var _settled := false
var _duration := 0.0
var _elapsed := 0.0
var _start := Vector2.ZERO
var _velocity := Vector2.ZERO
var _angular_velocity := 0.0
var _initial_angle := 0.0
var _point := Vector2.ZERO
var _angle := 0.0
var _world_scale := 1.0
var scripted := false


func begin(body: Node2D, articulated := false) -> void:
	_body = body
	scripted = articulated
	_age = 0.0
	_release_at = -1.0
	_recoil = false
	_launched = false
	_returning = false
	_caught_at = -1.0
	_settled = false
	_world_scale = global_transform.x.length()
	_angle = _hand_angle(HAND_ANGLE)
	_point = _center_at_grip(_body.action_hand_position(), _angle)
	show()
	queue_redraw()


func queue_hit(at: Vector2, beat: int, stage: Node2D = null) -> bool:
	if not visible or _launched or not at.is_finite():
		return false
	_contacts.append(Contact.new(at, beat, stage))
	return true


func resolve(recoil: bool = false) -> bool:
	if not visible or _launched or _contacts.is_empty():
		return false
	_release_at = maxf(MIN_WINDUP, _age + THROW_SWING)
	_recoil = recoil
	return true


func in_flight() -> bool:
	return visible and not _settled


func posture() -> Array:
	if not visible:
		return [&"fist", []]
	if _launched:
		if _returning:
			var reach := smoothstep(0.0, 0.72, _elapsed / _duration)
			return _bridge(&"release", &"catch", reach)
		return _bridge(&"reach", &"release", smoothstep(0.0, 0.072, _age - _launched_at))
	if _release_at >= 0.0:
		var wind := smoothstep(_release_at - THROW_SWING, _release_at, _age)
		return _bridge(&"fist", &"reach", wind)
	return [&"fist", []]


func _bridge(first: StringName, last: StringName, blend: float) -> Array:
	if blend <= 0.001:
		return [first, []]
	if blend >= 0.999:
		return [last, []]
	if blend < 0.5:
		return [first, [last, 0.0, blend]]
	return [last, [first, 0.0, 1.0 - blend]]


func cancel() -> void:
	for contact in _contacts:
		contact.paint()
	_contacts.clear()
	hide()


func _process(delta: float) -> void:
	if not visible:
		return
	if not is_instance_valid(_body):
		cancel()
		return
	_age += delta
	if not _launched:
		_point = _center_at_grip(_body.action_hand_position(), _angle)
		if _release_at < 0.0 and _age >= LATE_RESOLUTION:
			if _contacts.is_empty():
				cancel()
				return
			resolve()
		if _release_at >= 0.0 and _age >= _release_at and _body.toss_has_stable_footing():
			_launched = true
			_launched_at = _age
			_point = _center_at_grip(_body.toss_released(), _angle)
			_fly_to_contact(false)
	elif _caught_at >= 0.0:
		_point = _center_at_grip(_body.toss_catch_position(), _angle)
		if not _settled and _age - _caught_at >= CATCH_HOLD:
			_settled = true
			if _recoil:
				_body.toss_recoil()
	else:
		_advance_flight(delta)
	queue_redraw()


func _advance_flight(delta: float) -> void:
	# Carry overshoot into the next leg so a frame never inserts a pause at collision.
	while delta > 0.00001 and _caught_at < 0.0:
		var step := minf(delta, _duration - _elapsed)
		_elapsed += step
		delta -= step
		_point = _at(_elapsed)
		_angle = _initial_angle + _angular_velocity * _elapsed
		if _elapsed < _duration - 0.00001:
			return
		if _returning:
			_caught_at = _age - delta
			return
		var contact := _contacts.pop_front() as Contact
		contact.paint()
		if _contacts.is_empty():
			_returning = true
			var grip: Vector2 = _body.toss_catch_position()
			var ending := _angle + angle_difference(_angle, _hand_angle(CATCH_ANGLE)) + TAU
			var center := _center_at_grip(grip, ending)
			var seconds := clampf(_point.distance_to(center) / (1550.0 * _world_scale), 0.16, 0.32)
			_fly_to(center, ending, seconds)
		else:
			_fly_to_contact(true)


func _fly_to_contact(bouncing: bool) -> void:
	var hit := _contacts[0].point
	var direction := (hit - _point).angle()
	var ending := _angle + angle_difference(_angle, direction) - TAU
	if bouncing:
		# The leading tip remains visible during the short deflection.
		ending += TAU
	var center := hit - Vector2.from_angle(ending) * Pen.PEN_LENGTH * 0.5 * _world_scale
	var pace := (1900.0 if bouncing else 1630.0) * _world_scale
	var seconds := clampf(_point.distance_to(center) / pace, 0.085 if bouncing else 0.105, 0.16 if bouncing else 0.24)
	_fly_to(center, ending, seconds)


func _fly_to(target: Vector2, angle: float, seconds: float) -> void:
	_start = _point
	_velocity = Ballistic.launch_velocity(_start, target, seconds, Ballistic.GRAVITY * _world_scale)
	_initial_angle = _angle
	_angular_velocity = (angle - _angle) / seconds
	_duration = seconds
	_elapsed = 0.0


func _at(seconds: float) -> Vector2:
	return Ballistic.point(_start, _velocity, Ballistic.GRAVITY * _world_scale, seconds)


func _hand_angle(angle: float) -> float:
	return global_transform.basis_xform(Vector2.from_angle(angle)).angle() if scripted else angle


func _center_at_grip(grip: Vector2, angle: float) -> Vector2:
	var offset := Pen.PEN_LENGTH * 0.5 - (52.0 if scripted else Pen.PEN_LENGTH * Pen.GRIP_FRACTION)
	return grip + Vector2.from_angle(angle) * offset * _world_scale


func _draw() -> void:
	if scripted and (not _launched or _caught_at >= 0.0):
		return
	var axis := Vector2.from_angle(_angle)
	var grip := _point + axis * Pen.PEN_LENGTH * (Pen.GRIP_FRACTION - 0.5) * _world_scale
	var local_angle := (to_local(_point + axis) - to_local(_point)).angle()
	if _launched and _caught_at < 0.0:
		for i in range(3):
			var end := maxf(0.0, _elapsed - i * 0.012)
			var start := maxf(0.0, end - 0.012)
			Pigment.tapered_line(self, to_local(_at(start)), to_local(_at(end)), 3.7 - i, Color(INK, 0.56 - i * 0.15))
	if scripted:
		draw_set_transform(to_local(_point), local_angle)
		draw_texture_rect(StylusArt, Rect2(-RigGeometry.LENGTH * .5, -RigGeometry.RADIUS,
			RigGeometry.LENGTH, RigGeometry.RADIUS * 2), false)
		draw_set_transform(Vector2.ZERO)
	else:
		Pen.draw_pen(self, to_local(grip), local_angle, Color.WHITE)
