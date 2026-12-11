extends Node2D
## Live playback of the original 17/31-bone, separately skinned r2 actors.
## The native combat bridge supplies phase (0..1 windup, 1 impact, 1..2 recovery).
## No damage triggers, audio, target selection, second action clocks, or HUD here.

const SHORT_RIG: PackedScene = preload("res://Pippi/scenes/monsters/finale/live_rebuild/notes/ShortNoteRig.tscn")
const LONG_RIG: PackedScene = preload("res://Pippi/scenes/monsters/finale/live_rebuild/notes/LongNoteRig.tscn")
const STEP := 4.0 / 60.0
var _kind := ""
var _body: Node2D
var _player: AnimationPlayer
var _factor := 1.0
var _anchor := Vector2.ZERO
var _beat := 1
var _count := 1
var _holding := false
var _broken := false
var _break_clock := -1000.0
var _prev_broken := false
var _has_context := false

func setup(species: String) -> void:
	if _body != null or species not in ["short", "long"]:
		return
	_kind = species
	_body = (SHORT_RIG if _kind == "short" else LONG_RIG).instantiate() as Node2D
	# These anchors match the existing runtime defeat transition exactly.
	_factor = 0.394 if _kind == "short" else 0.310
	_anchor = Vector2(216, 316) if _kind == "short" else Vector2(328, 900)
	_body.scale = Vector2.ONE * _factor
	_body.position = -_anchor * _factor
	add_child(_body)
	_player = _body.get_node("AnimationPlayer") as AnimationPlayer
	_player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	_player.play(&"review")
	if is_inside_tree():
		sample(0.0, "idle", 0.0, 9.0, false)

func set_battle_context(beat_no: int, beat_count: int, _intent: String, values: PackedInt32Array, _masked: bool) -> void:
	_has_context = true
	_beat = maxi(beat_no, 1)
	_count = maxi(beat_count, 1)
	_holding = values.size() > 0 and values[0] > 0
	_broken = _holding and values.size() > 1 and values[1] > 0

func _idle_span(t: float, start: float, finish: float) -> float:
	# A continuously differentiable breathing loop inside the neutral/held passage.
	return lerpf(start, finish, 0.5 - 0.5 * cos(t * 2.6))

func _at(p: float, start: float, contact: float, end: float) -> float:
	return lerpf(start, contact, clampf(p, 0.0, 1.0)) if p <= 1.0 else lerpf(contact, end, clampf(p - 1.0, 0.0, 1.0))

func _short_time(t: float, motion: String, p: float) -> float:
	match motion:
		"drop":
			return _at(p, 0.57, 0.95, 1.37)
		"jack":
			var bank := clampi(_count, 2, 4)
			var first: float = [2.13, 3.25, 4.43][bank - 2]
			# Whitecar may exceed the authored four contacts. Reuse an interior
			# rebound for extra contacts, never restart the long jump or settle early.
			var pos := clampi(_beat - 1, 0, bank - 1)
			if _beat < _count and pos >= bank - 1:
				pos = maxi(0, bank - 2)
			var impact := first + pos * STEP
			var start := first - 0.43 if _beat == 1 else impact - STEP
			if _beat < _count:
				return lerpf(start, impact, clampf(p, 0.0, 1.0))
			return _at(p, start, impact, impact + 0.43)
		_:
			return _idle_span(t, 0.0, 0.49)

func _long_time(t: float, motion: String, p: float) -> float:
	match motion:
		"hold":
			return _at(p, 7.71, 8.18, 8.56)
		"lift":
			return _at(p, 9.13, 9.69, 10.10)
		"loose":
			return _at(p, 13.29, 13.55, 13.85)
		"tail":
			return _at(p, 10.12, 10.48, 10.87)
		_:
			if _broken:
				var elapsed := maxf(0.0, t - _break_clock)
				if elapsed < 0.45:
					return 12.84 + elapsed
				return _idle_span(elapsed - 0.45, 13.29, 13.34)
			if _holding:
				return _idle_span(t, 8.56, 9.09)
			return _idle_span(t, 7.0, 7.66)

func sample(clock: float, motion: String, progress: float, hurt_age: float, _hard: bool) -> void:
	if _player == null or not is_inside_tree():
		return
	# Direct attachment to the stock actor is supported even if the shared bridge
	# does not forward optional status data. Standalone inspection defaults to rest.
	if not _has_context:
		var host := get_parent()
		if host and host.has_method("val"):
			_beat = maxi(1, int(host.get("beat_no")))
			_count = maxi(1, int(host.get("beat_count")))
			_holding = int(host.call("val", 0)) > 0
			_broken = _holding and int(host.call("val", 1)) > 0
	if _broken and not _prev_broken:
		_break_clock = clock
	_prev_broken = _broken
	var seconds := _short_time(clock, motion, progress) if _kind == "short" else _long_time(clock, motion, progress) - 7.0
	_player.seek(seconds, true)
	# Brief body recoil is visual only; jaw pegs, mesh topology and hit time survive.
	var hit := (1.0 - smoothstep(0.025, 0.21, maxf(0.0, hurt_age)))
	var pivot := _anchor if _kind == "short" else Vector2(305, 105)
	var contact_point := (pivot - _anchor) * _factor
	_body.rotation = deg_to_rad((3.2 if _kind == "short" else -2.1) * hit)
	_body.position = contact_point - (pivot * _factor).rotated(_body.rotation) + Vector2(6.0, -2.0) * hit
	_body.modulate = Color(1.0, 1.0 - 0.12 * hit, 1.0 - 0.16 * hit, 1.0)
