extends RefCounted

const CardMotion := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")

enum Attack { YOMI = 1, BLACK, FLASHLIGHT, STREAM, APPROACH }

const RECOVERY := 0.36
const IMPACT_BLEND := 0.096
const FOLLOW_THROUGH := 0.24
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
var lead := 0.30
var _interval := 0.0
var _planned := 1
var _beat := -1
var _entry := Vector4.ZERO
var _entry_clip: StringName = &"tap"
var _finish_requested := false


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
	lead = 0.30
	_interval = 0.0
	_planned = 1
	_beat = -1
	_entry = Vector4.ZERO
	_entry_clip = clip
	_finish_requested = false
	transition = []


func schedule(windup: float, spacing: float, count: int) -> void:
	lead = maxf(0.06, windup)
	_interval = spacing
	_planned = maxi(count, 1)


func strike(beat: int) -> void:
	if beat >= 0 and beat == _beat:
		return
	_beat = beat
	_entry = Vector4(frame, shift.x, shift.y, lean)
	_entry_clip = clip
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


func key_flash() -> float:
	if kind != CardMotion.Style.FINGER_SWITCH or hits == 0 or released >= 0.0:
		return 0.0
	return 1.0 - smoothstep(0.0, 0.11, _since_hit)


func recovery_blend() -> float:
	return smoothstep(0.0, _recovery_time(), released) if released >= 0.0 else 0.0


func _recovery_time() -> float:
	return 0.46 if kind in [Attack.YOMI, Attack.STREAM, CardMotion.Style.ENDING_SPIKE,
		CardMotion.Style.HARD_ROCK, CardMotion.Style.JUMP, CardMotion.Style.FULL_SCREEN_JUMP] else RECOVERY


func _follow_time() -> float:
	if kind == CardMotion.Style.OVERAIM:
		return 0.50
	if kind == CardMotion.Style.COMBO:
		return 0.34
	if kind in [CardMotion.Style.RAPID, CardMotion.Style.FINGER_SWITCH]:
		return FOLLOW_THROUGH
	return 0.30


func _sample() -> void:
	transition = []
	if kind >= CardMotion.Style.TOUCH:
		_sample_card_attack()
	else:
		_sample_special()
	# A slow status or a choice may extend a hold well past the drawn key.
	var hold := _since_hit - _follow_time() if hits > 0 else age - lead
	if hold > 0.0:
		lean += sin(hold * 5.0) * smoothstep(0.0, 0.18, hold) * 0.85


func _another() -> bool:
	return not _finish_requested and hits < _planned and _interval > 0.16


func _sample_special() -> void:
	var t := clampf(age / lead, 0.0, 1.0)
	var load := smoothstep(0.0, 0.60, t)
	var swing := smoothstep(0.52, 1.0, t)
	var contact := smoothstep(0.0, IMPACT_BLEND, _since_hit)
	var pull := smoothstep(0.035, minf(0.28, _interval * 0.68) if _another() else 0.28, _since_hit)
	var repeat := smoothstep(_interval * 0.58, _interval, _since_hit) if _another() else 0.0
	match kind:
		Attack.YOMI:
			if hits == 0:
				frame = 8.0 * load + 10.0 * swing
				lean = -5.0 * load + 11.0 * swing
			else:
				# The second cut comes back from overhead without resetting the feet.
				var high := hits % 2 == 1
				var cut := 18.0 if high else 28.0
				var end := 23.0 if high and _another() else 34.0
				frame = lerpf(_entry.x, cut, contact) + (end - cut) * pull
				frame = lerpf(frame, 28.0 if high else 18.0, repeat)
				lean = lerpf(_entry.w, -4.0 if _another() else 0.6, pull) + 10.0 * repeat
		Attack.BLACK, Attack.STREAM:
			var black := kind == Attack.BLACK
			var impact := 23.0 if black else 19.0
			if hits == 0:
				frame = 9.0 * load + (impact - 9.0) * swing
				lean = -4.0 * load + 9.0 * swing
			else:
				# After the opening jump, stay on the landing frames for the grounded hits.
				if black and hits > 1:
					impact = 32.0
				var recoil := (42.0 if black else 14.0) if _another() else 35.0
				frame = lerpf(_entry.x, impact, contact)
				frame = lerpf(lerpf(frame, recoil, pull), impact, repeat)
				lean = lerpf(_entry.w, 5.0 + 1.5 * _flick, contact)
				lean = lerpf(lerpf(lean, -2.4 * _flick, pull), 4.0, repeat)
		Attack.FLASHLIGHT, Attack.APPROACH:
			if hits == 0:
				_choose_clip(&"gather", 0.0, &"point", 0.0, smoothstep(0.40, 0.95, t))
				lean = -3.0 * load + 6.5 * swing
			else:
				var next := &"palm_guard" if kind == Attack.FLASHLIGHT and hits % 2 == 1 else &"point"
				_choose_clip(_entry_clip, _entry.x, next, 0.0, contact)
				lean = lerpf(_entry.w, 4.4 * _flick, contact) * (1.0 - 0.84 * pull)


func _sample_card_attack() -> void:
	var beat := variant if hits == 0 or kind == CardMotion.Style.STRIKE else _beat
	var keys := CardMotion.keys_for(kind, beat)
	var contact := CardMotion.pose_for(kind, beat, 1, keys[0])
	if hits == 0:
		var t := clampf(age / lead, 0.0, 1.0)
		var ready := CardMotion.pose_for(kind, beat, 0, keys[0])
		var opening := CardMotion.windup(kind, keys, t)
		shift = Vector2(opening.y, opening.z)
		lean = opening.w
		var reach := smoothstep(0.63, 0.98, t)
		if kind == CardMotion.Style.HARD_ROCK:
			# Cross over while both drawings are crouched.
			_choose_clip(ready, 13.0 * smoothstep(0.0, 0.53, t), contact,
				lerpf(10.0, opening.x, smoothstep(0.58, 1.0, t)), smoothstep(0.36, 0.68, t))
			return
		if kind == CardMotion.Style.OVERAIM:
			reach = smoothstep(0.076, 0.169, age)
		elif kind == CardMotion.Style.TOUCH:
			reach = 0.0
		_choose_clip(ready, opening.x, contact, opening.x, reach)
		return

	var duration := _follow_time()
	if _another():
		duration = minf(duration, _interval * 0.57)
	var entry := _entry
	if contact != _entry_clip:
		entry.x = keys[1].x
	var pose := CardMotion.follow_through(keys, entry, _since_hit, duration)
	var release := CardMotion.pose_for(kind, beat, 2, keys[0])
	shift = Vector2(pose.y, pose.z)
	lean = pose.w
	if _since_hit < IMPACT_BLEND and _entry_clip != contact:
		_choose_clip(_entry_clip, _entry.x, contact, pose.x, smoothstep(0.0, IMPACT_BLEND, _since_hit))
		return

	# Carry the previous stroke into the next one, including its direction.
	# A wave affecting several enemies still moves the body only once.
	if _another() and _since_hit >= duration:
		var next_beat := beat if kind == CardMotion.Style.STRIKE else beat + 1
		var next_keys := CardMotion.keys_for(kind, next_beat)
		var next := CardMotion.pose_for(kind, next_beat, 1, next_keys[0])
		var swing := smoothstep(duration, _interval, _since_hit)
		var target: Vector4 = next_keys[2]
		var move := pose.lerp(target, swing)
		shift = Vector2(move.y, move.z)
		lean = move.w
		_choose_clip(release, pose.x, next, target.x, swing)
		return
	if kind == CardMotion.Style.COMBO:
		if _since_hit < 0.15:
			_choose_clip(contact, pose.x, &"reach", 0.0, smoothstep(0.06, 0.15, _since_hit))
		elif _since_hit < 0.24:
			_choose_clip(&"reach", 0.0, &"brace_open", 0.0, smoothstep(0.15, 0.24, _since_hit))
		else:
			_choose_clip(&"brace_open", 0.0, release, keys[3].x, smoothstep(0.24, 0.34, _since_hit))
		return
	if contact == release:
		clip = contact
		frame = pose.x
	else:
		_choose_clip(contact, pose.x, release, keys[3].x, smoothstep(duration * 0.38, duration, _since_hit))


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
