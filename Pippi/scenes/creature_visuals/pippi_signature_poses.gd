extends RefCounted

const CardMotion := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")

enum Attack { YOMI = 1, BLACK, FLASHLIGHT, STREAM, APPROACH }

const RECOVERY := 0.24
const IMPACT_BLEND := 0.068
const FOLLOW_THROUGH := 0.135
const CLIPS := [&"idle", &"arc", &"hop", &"power", &"tap", &"tap"]

var kind := 0
var variant := 0
var age := 0.0
var hits := 0
var released := -1.0
var clip: StringName = &"tap"
var frame := 0.0
var shift := Vector2.ZERO
var lean := 0.0
var transition: Array = []
var _since_hit := 0.0
var _flick := 0.0
var _step_start := 0.0
var _beat := -1
var _entry := Vector4.ZERO
var _entry_clip: StringName = &"tap"
var _finish_requested := false
var _series_start := -1.0


func start(attack: int, phase: int) -> void:
	kind = attack
	variant = phase
	clip = CardMotion.keys_for(attack, phase)[0] if attack >= CardMotion.Style.TOUCH else CLIPS[attack]
	age = 0.0
	hits = 0
	released = -1.0
	frame = 0.0
	shift = Vector2.ZERO
	lean = 0.0
	_since_hit = 0.0
	_flick = 0.0
	_step_start = 0.0
	_beat = -1
	_entry = Vector4.ZERO
	_entry_clip = clip
	_finish_requested = false
	_series_start = -1.0
	transition = []


func strike(beat: int) -> void:
	if beat >= 0 and beat == _beat:
		return
	_beat = beat
	_entry = Vector4(frame, shift.x, shift.y, lean) - _series_motion()
	_entry_clip = clip
	_step_start = shift.x
	if hits == 0 and kind in [Attack.BLACK, Attack.STREAM]:
		_series_start = age
	hits += 1
	_since_hit = 0.0
	_flick = -1.0 if hits % 2 == 0 else 1.0


func finish() -> void:
	_finish_requested = true
	if hits == 0 or _since_hit >= FOLLOW_THROUGH:
		released = 0.0


func advance(delta: float) -> bool:
	if released >= 0.0:
		released += delta
		return released < _recovery_time()
	age += delta
	_since_hit += delta
	_sample()
	if _finish_requested and _since_hit >= FOLLOW_THROUGH:
		released = 0.0
	return true


func recovery_blend() -> float:
	return smoothstep(0.0, _recovery_time(), released) if released >= 0.0 else 0.0


func _recovery_time() -> float:
	return 0.34 if kind in [Attack.STREAM, CardMotion.Style.ENDING_SPIKE, CardMotion.Style.JUMP] else RECOVERY


func _sample() -> void:
	transition = []
	if kind >= CardMotion.Style.TOUCH:
		_sample_card_attack()
		return
	var ready := smoothstep(0.0, 0.22, age)
	var tap := 1.0 - smoothstep(0.052, 0.158, _since_hit) if hits > 0 else 0.0
	match kind:
		Attack.YOMI:
			var cut := smoothstep(0.0, 0.15, _since_hit)
			var travel := smoothstep(0.20, 0.31, age)
			var landing := lerpf(_step_start, 108.0, smoothstep(0.0, 0.052, _since_hit))
			frame = lerpf(0.0, 11.0, ready) if hits == 0 else lerpf(17.0, 29.0, cut)
			shift = Vector2(-22.0 * ready + 121.0 * travel, 0.0) if hits == 0 else Vector2(landing - 16.0 * cut, 0.0)
			lean = lerpf(-4.0, 9.0, travel if hits == 0 else tap) * ready
		Attack.BLACK:
			frame = lerpf(0.0, 13.0, ready) if hits == 0 else lerpf(30.0, 24.0, tap)
			shift = Vector2(13.0 * tap, 3.0 * tap)
			lean = -2.5 * ready + 6.0 * tap
		Attack.FLASHLIGHT:
			var held := smoothstep(0.36, 0.57, age)
			frame = minf(65.0, age * 116.0) + sin(age * 13.0) * 1.7 * held
			shift = Vector2((2.5 * sin(age * 10.2) * held + 5.0 * _flick * tap), -2.0 * tap)
			lean = 2.2 * sin(age * 8.4) * held + 3.0 * _flick * tap
		Attack.STREAM:
			frame = lerpf(0.0, 10.5, ready) if hits == 0 else lerpf(10.5, 22.0, tap)
			shift = Vector2(8.0 * ready + (25.0 + 10.0 * _flick) * tap, 3.0 * tap)
			lean = -3.0 * ready + (7.0 + 2.3 * _flick) * tap
		Attack.APPROACH:
			frame = lerpf(0.0, 11.0, ready) if hits == 0 else lerpf(12.0, 19.0, tap)
			shift = Vector2(-8.0 * ready + 27.0 * tap, 0.0)
	var pose := Vector4(frame, shift.x, shift.y, lean)
	if hits > 0 and _since_hit < IMPACT_BLEND:
		pose = _entry.lerp(pose, smoothstep(0.0, IMPACT_BLEND, _since_hit))
	var ongoing := pose + _series_motion()
	frame = ongoing.x
	shift = Vector2(ongoing.y, ongoing.z)
	lean = ongoing.w


func _series_motion() -> Vector4:
	if _series_start < 0.0:
		return Vector4.ZERO
	var elapsed := age - _series_start
	var black := kind == Attack.BLACK
	var phase := TAU * elapsed * (5.85 if black else 7.4)
	var weight := smoothstep(0.0, 0.082, elapsed)
	var flick := sin(phase)
	var lift := 0.5 - 0.5 * cos(phase)
	return Vector4((1.45 if black else 1.8) * flick, (6.0 if black else 4.8) * flick,
		-(2.3 if black else 1.6) * lift, (3.1 if black else 2.4) * sin(phase - 0.32)) * weight


func _sample_card_attack() -> void:
	var keys := CardMotion.keys_for(kind, variant if hits == 0 else _beat)
	var target_clip: StringName = keys[0]
	var entry := _entry
	if hits > 0 and target_clip != _entry_clip:
		entry.x = keys[1].x
	var pose := CardMotion.windup(kind, keys, age) if hits == 0 else CardMotion.follow_through(kind, keys, entry, _since_hit)
	clip = target_clip
	frame = pose.x
	shift = Vector2(pose.y, pose.z)
	lean = pose.w
	if hits == 0 or target_clip == _entry_clip or _since_hit >= IMPACT_BLEND:
		return
	var amount := smoothstep(0.0, IMPACT_BLEND, _since_hit)
	if amount < 0.5:
		transition = [target_clip, frame, amount]
		clip = _entry_clip
		frame = _entry.x
	else:
		transition = [_entry_clip, _entry.x, 1.0 - amount]
