extends RefCounted

const Ballistic := preload("res://Pippi/scenes/creature_visuals/pippi_ballistic.gd")
const HOME_BREATH := 0.075
const HOME_STEP := 8.0

var grounded := Vector2.ZERO
var offset := Vector2.ZERO
var landed := false
var landing_elapsed := 0.0
var landing_returning := false
var _from := Vector2.ZERO
var _velocity := Vector2.ZERO
var _duration := 0.0
var _time := 0.0
var _queued := Vector3.ZERO
var _home_after := -1.0
var _returning := false


# Schedule the next push-off. An active flight always gets to its landing first.
func schedule(step: Vector3) -> void:
	_queued = step
	_home_after = -1.0


func return_home(keep_queued := false) -> void:
	if not keep_queued:
		_queued = Vector3.ZERO
	if _home_after < 0.0:
		_home_after = HOME_BREATH


func airborne() -> bool:
	return _duration > 0.0


func progress() -> float:
	return _time / _duration if airborne() else 0.0


func returning() -> bool:
	return airborne() and _returning


func advance(delta: float) -> void:
	landed = false
	if airborne():
		delta = _fly_for(delta)
		if airborne():
			return
	if _queued.y > 0.0:
		if delta < _queued.z:
			_queued.z -= delta
			return
		var step := _queued
		_queued = Vector3.ZERO
		_take_off(step.x, step.y, false)
		_fly_for(delta - step.z)
		return
	if _home_after >= 0.0:
		_home_after -= delta
		if _home_after <= 0.0:
			var elapsed := -_home_after
			_home_after = -1.0
			if absf(grounded.x) > 0.01:
				# A long lunge needs more air time on the return than a short shuffle.
				var height := clampf(absf(grounded.x) * 0.26, HOME_STEP, 32.0)
				_take_off(0.0, height, true)
				_fly_for(elapsed)


func _fly_for(delta: float) -> float:
	var elapsed := minf(delta, _duration - _time)
	_time += elapsed
	offset = Ballistic.point(_from, _velocity, Ballistic.GRAVITY, _time)
	if _time >= _duration:
		grounded = Vector2(0.0 if _returning else offset.x, 0.0)
		offset = grounded
		_duration = 0.0
		landed = true
		landing_elapsed = delta - elapsed
		landing_returning = _returning
	return delta - elapsed


func _take_off(to: float, height: float, is_return: bool) -> void:
	_from = grounded
	_time = 0.0
	_duration = Ballistic.air_time(height)
	_velocity = Ballistic.launch_velocity(_from, Vector2(to, 0.0), _duration, Ballistic.GRAVITY)
	_returning = is_return
