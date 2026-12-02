extends RefCounted

const CardMotion := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")

enum Attack { YOMI = 1, BLACK, FLASHLIGHT, STREAM, APPROACH }

const RECOVERY := 0.24
const IMPACT_BLEND := 0.068
const FOLLOW_THROUGH := 0.135
const CLIPS := [&"idle", &"arc", &"hop", &"reach", &"tap", &"fist"]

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
	if attack >= CardMotion.Style.TOUCH:
		clip = CardMotion.pose_for(attack, phase, 0, CardMotion.keys_for(attack, phase)[0])
	else:
		clip = CLIPS[attack]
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
	if kind == CardMotion.Style.FULL_SCREEN_JUMP and hits > 0:
		return
	_entry = Vector4(frame, shift.x, shift.y, lean) - _series_motion()
	_entry_clip = clip
	_step_start = shift.x
	if hits == 0 and kind in [Attack.BLACK, Attack.STREAM]:
		_series_start = age
	hits += 1
	_since_hit = 0.0
	_flick = -1.0 if hits % 2 == 0 else 1.0


func finish(wait_for_prop := false) -> void:
	_finish_requested = true
	if not wait_for_prop and (hits == 0 or _since_hit >= _follow_time()):
		released = 0.0


func advance(delta: float, wait_for_prop := false) -> bool:
	if released >= 0.0:
		released += delta
		return released < _recovery_time()
	age += delta
	_since_hit += delta
	_sample()
	if _finish_requested and not wait_for_prop and (hits == 0 or _since_hit >= _follow_time()):
		released = 0.0
	return true


func recovery_blend() -> float:
	return smoothstep(0.0, _recovery_time(), released) if released >= 0.0 else 0.0


func _recovery_time() -> float:
	return 0.34 if kind in [Attack.STREAM, CardMotion.Style.ENDING_SPIKE, CardMotion.Style.JUMP] else RECOVERY


func _follow_time() -> float:
	if kind == CardMotion.Style.OVERAIM:
		return 0.50
	if kind == CardMotion.Style.COMBO:
		return 0.28
	if kind in [CardMotion.Style.RAPID, CardMotion.Style.FINGER_SWITCH]:
		return FOLLOW_THROUGH
	return 0.22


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
			if hits == 0:
				_choose_clip(&"reach", 0.0, &"point", 0.0, smoothstep(0.09, 0.29, age))
			else:
				_choose_clip(_entry_clip, _entry.x, &"palm_guard", 0.0, smoothstep(0.0, 0.12, _since_hit))
		Attack.STREAM:
			frame = lerpf(0.0, 10.5, ready) if hits == 0 else lerpf(10.5, 22.0, tap)
			shift = Vector2(8.0 * ready + (25.0 + 10.0 * _flick) * tap, 3.0 * tap)
			lean = -3.0 * ready + (7.0 + 2.3 * _flick) * tap
		Attack.APPROACH:
			if hits == 0:
				_choose_clip(&"gather", 0.0, &"reach", 0.0, smoothstep(0.11, 0.31, age))
				lean = -2.0 * ready
			else:
				_choose_clip(_entry_clip, _entry.x, &"point", 0.0, smoothstep(0.0, 0.066, _since_hit))
				lean = (2.3 + 0.43 * float(variant)) * tap
	var pose := Vector4(frame, shift.x, shift.y, lean)
	if hits > 0 and _since_hit < IMPACT_BLEND:
		pose = _entry.lerp(pose, smoothstep(0.0, IMPACT_BLEND, _since_hit))
	var ongoing := pose + _series_motion()
	if kind not in [Attack.FLASHLIGHT, Attack.APPROACH]:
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
	var beat := variant if hits == 0 else _beat
	var keys := CardMotion.keys_for(kind, beat)
	var windup := CardMotion.pose_for(kind, beat, 0, keys[0])
	var contact := CardMotion.pose_for(kind, beat, 1, keys[0])
	var release := CardMotion.pose_for(kind, beat, 2, keys[0])
	var entry := _entry
	if hits > 0 and contact != _entry_clip:
		entry.x = keys[1].x
	var pose := CardMotion.windup(kind, keys, age) if hits == 0 else CardMotion.follow_through(kind, keys, entry, _since_hit)
	shift = Vector2(pose.y, pose.z)
	lean = pose.w
	if hits == 0:
		if kind == CardMotion.Style.OVERAIM:
			_choose_clip(windup, pose.x, contact, pose.x, smoothstep(0.076, 0.169, age))
		else:
			clip = windup
			frame = pose.x
		return
	var blend_time := 0.036 if kind == CardMotion.Style.COMBO else IMPACT_BLEND
	if _since_hit < blend_time:
		var amount := smoothstep(0.0, blend_time, _since_hit)
		var contact_frame := pose.x
		if contact != _entry_clip and contact in [&"tap", &"arc", &"cast", &"hop", &"block"]:
			contact_frame = lerpf(7.0, pose.x, amount)
		_choose_clip(_entry_clip, _entry.x, contact, contact_frame, amount)
		return
	if kind == CardMotion.Style.COMBO:
		if _since_hit < 0.106:
			_choose_clip(contact, pose.x, &"reach", 0.0, smoothstep(0.060, 0.106, _since_hit))
		elif _since_hit < 0.166:
			_choose_clip(&"reach", 0.0, &"brace_open", 0.0, smoothstep(0.106, 0.166, _since_hit))
		else:
			_choose_clip(&"brace_open", 0.0, release, keys[3].x, smoothstep(0.166, 0.244, _since_hit))
		return
	var handoff := smoothstep(0.08, 0.185, _since_hit)
	if kind == CardMotion.Style.OVERAIM:
		handoff = smoothstep(0.21, 0.38, _since_hit)
	_choose_clip(contact, pose.x, release, keys[3].x, handoff)


func _choose_clip(first: StringName, first_frame: float, last: StringName, last_frame: float, mix: float) -> void:
	if first == last:
		clip = first
		frame = lerpf(first_frame, last_frame, mix)
		return
	if mix < 0.5:
		clip = first
		frame = first_frame
		if mix > 0.0:
			transition = [last, last_frame, mix]
	else:
		clip = last
		frame = last_frame
		if mix < 1.0:
			transition = [first, first_frame, 1.0 - mix]
