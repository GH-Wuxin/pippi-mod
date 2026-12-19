extends RefCounted

const Profiles = preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const MotionEntry = preload("res://Pippi/scenes/creature_visuals/pippi_motion_entry.gd")
const Style = Profiles.Style
const Cue = Profiles.Cue
const STAND := [&"bend_knees", 0.0, -4.0, 5.0, -1.0]
const RISE := [&"lower_hands", 0.0, -2.0, 2.0, 0.0]
const AUTO_EXIT := [[&"offer", 0, -48, 2, -6], [&"gather", 0, -29, 2, -4], [&"brace_open", 0, -11, 1, -1]]
const REST_FRAMES := {&"cast": 78.0, &"block": 66.0, &"guard": 66.0, &"tap": 58.0, &"arc": 58.0,
	&"hop": 58.0, &"hurt": 52.0, &"power": 94.0}

var kind := 0
# Each sample has a clip, frame, weight, pen visibility, and a flag for a captured legacy cel.
var samples: Array[Array] = []
var shift := Vector2.ZERO
var lean := 0.0

var _keys: Array = []
var _incoming: Array[Array] = []
var _keep_pen := true
var _holding := false
var _duration := 0.0
var _time := 0.0
var _finish_at := -1.0
var _auto_exit := false
var _pulses: Array[float] = []

func start(style: int, incoming: Array[Array], position: Vector2, angle: float, auto_return := false) -> void:
	kind = style
	var profile: Array = Profiles.PROFILES[style]
	_keys = [[&"idle", 0.0, position.x, position.y, angle]]
	_keys.append_array(Profiles.AUTO_RETURN if auto_return else profile[3])
	_incoming = incoming.duplicate(true)
	_keep_pen = not bool(profile[1])
	_holding = bool(profile[2]) and not auto_return
	_duration = 0.42 if auto_return else Profiles.skill_duration(style)
	_time = 0.0
	_finish_at = _duration if auto_return else -1.0
	_auto_exit = false
	_pulses.clear()
	advance(0.0)

func beat(cue: int) -> void:
	if cue not in [Cue.GUARD, Cue.SELECT, Cue.EXHAUST, Cue.HEAL, Cue.RESCUE]:
		return
	var at := maxf(_time, Profiles.cue_start(kind, cue))
	if _pulses.is_empty() or at - _pulses[-1] >= 0.12:
		_pulses.append(at)

func finish() -> void:
	if _finish_at < 0.0:
		_finish_at = maxf(_time, _duration)

func return_from_auto() -> void:
	_auto_exit = true
	finish()

func advance(delta: float) -> bool:
	_time += delta
	var settle := 0.36
	if _auto_exit or _keys[-1][0] == &"seat":
		settle = 0.47
	elif _keys[-1][0] == &"power" and float(_keys[-1][1]) > 33.0:
		settle = 0.45
	var back := 0.0 if _finish_at < 0.0 else clampf((_time - _finish_at) / settle, 0.0, 1.0)
	if back >= 1.0:
		return false
	if back > 0.0:
		var recovery := [_keys[-1]]
		if _auto_exit:
			recovery.append_array(AUTO_EXIT)
		elif _keys[-1][0] == &"seat":
			recovery.append(STAND)
			recovery.append(RISE)
		else:
			_add_return_frames(recovery, _keys[-1])
		recovery.append(Profiles.NEUTRAL)
		_sample(recovery, back)
	else:
		var progress := pow(clampf(_time / _duration, 0.0, 1.0), 1.23)
		_sample(_keys, progress, true)

	if _holding:
		var hold_time := maxf(0.0, (_time if _finish_at < 0.0 else minf(_time, _finish_at)) - _duration)
		shift.y += sin(hold_time * 4.6) * smoothstep(0.0, 0.26, hold_time) * 1.55 * (1.0 - back)
	var accent := 0.0
	while not _pulses.is_empty() and _time - _pulses[0] >= 0.23:
		_pulses.pop_front()
	for arrival in _pulses:
		var since := _time - arrival
		accent = maxf(accent, smoothstep(0.0, 0.052, since) * (1.0 - smoothstep(0.062, 0.23, since)))
	shift += Vector2(-1.7, -2.8) * accent * (1.0 - back)
	lean -= 1.45 * accent * (1.0 - back)

	return true

func _sample(keys: Array, progress: float, use_incoming := false) -> void:
	var step := progress * (keys.size() - 1)
	var index := mini(floori(step), keys.size() - 2)
	var fraction := clampf(step - index, 0.0, 1.0)
	var previous: Array = keys[maxi(0, index - 1)]
	var start: Array = keys[index]
	var end: Array = keys[index + 1]
	var next: Array = keys[mini(index + 2, keys.size() - 1)]
	shift = Vector2(_curve(previous[2], start[2], end[2], next[2], fraction),
		_curve(previous[3], start[3], end[3], next[3], fraction))
	lean = _curve(previous[4], start[4], end[4], next[4], fraction)
	samples = []
	if use_incoming and index == 0 and not _incoming.is_empty():
		var from_idle: bool = _incoming.size() == 1 and _incoming[0][0] == &"idle" and end[0] != &"seat" and end[0] != &"idle"
		var handoff := smoothstep(0.0, 0.27, fraction) if from_idle else smoothstep(0.0, 1.0, fraction)
		var action_frame := lerpf(0.0, end[1], smoothstep(0.0, 1.0, fraction)) if from_idle else float(end[1])
		MotionEntry.append_outgoing(samples, _incoming, 1.0 - handoff, fraction)
		if handoff > 0.0:
			samples.append([end[0], action_frame, handoff, _keep_pen, false])
		return
	if start[0] == end[0]:
		var before: float = float(previous[1]) if previous[0] == start[0] else float(start[1])
		var after: float = float(next[1]) if next[0] == end[0] else float(end[1])
		var frame := _curve(before, start[1], end[1], after, fraction)
		samples.append([start[0], frame, 1.0, _keep_pen, false])
	else:
		var blend := smoothstep(0.0, 1.0, fraction)
		if blend < 1.0:
			samples.append([start[0], float(start[1]), 1.0 - blend, _keep_pen, false])
		if blend > 0.0:
			samples.append([end[0], float(end[1]), blend, _keep_pen, false])

static func _add_return_frames(recovery: Array, last: Array) -> void:
	var clip: StringName = last[0]
	if not REST_FRAMES.has(clip):
		return
	var frame := float(last[1])
	var rest: float = REST_FRAMES[clip]
	# Short stances can withdraw along their entrance. Once extended, use the authored recovery frames.
	if frame < 20.0:
		rest = 0.0
	recovery.append([clip, lerpf(frame, rest, 0.54), last[2] * 0.58, last[3] * 0.62, last[4] * 0.62])
	recovery.append([clip, rest, last[2] * 0.13, last[3] * 0.13, last[4] * 0.15])

# Monotone Hermite tangents keep neighboring intervals moving through their shared key.
static func _curve(before: float, start: float, end: float, after: float, t: float) -> float:
	var span := end - start
	var in_tangent := _tangent(start - before, span)
	var out_tangent := _tangent(span, after - end)
	var t2 := t * t
	var t3 := t2 * t
	return lerpf(start, end, 3.0 * t2 - 2.0 * t3) + (t3 - 2.0 * t2 + t) * in_tangent + (t3 - t2) * out_tangent

static func _tangent(first: float, second: float) -> float:
	return 2.0 * first * second / (first + second) if first * second > 0.0001 else 0.0
