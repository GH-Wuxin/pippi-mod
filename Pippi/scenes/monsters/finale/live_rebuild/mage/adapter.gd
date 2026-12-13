extends Node2D

# Authored Offset Mage in battle. The game owns every wind-up, impact and recovery;
# all clips are sampled from its phase; the preview reel is never played.
const BODY = preload("res://Pippi/scenes/monsters/finale/live_rebuild/mage/OffsetMage.tscn")
const MOTION = preload("res://Pippi/scenes/monsters/finale/live_rebuild/mage/motion.tres")
const SIZE := 0.724
const GROUND := Vector2(202, 413)
var _rig: Node2D
var _idle: Animation
var _bones: Array[Bone2D] = []
var _turns: Array[Bone2D] = []
var _watch_minute: Bone2D
var _watch_hour: Bone2D
var watch_center := Vector2.ZERO
var crown_pivot := Vector2.ZERO
var _ink: Node2D
var _layers: Array = []
var _intent := ""
var _previous: StringName = &"idle"
var _last_phase := 0.0
var _hand_bias := Vector2.ZERO

func setup(_species: String) -> void:
	if _rig != null:
		return
	_rig = BODY.instantiate() as Node2D
	_rig.name = "OffsetMageRig"
	add_child(_rig)
	_rig.scale = Vector2.ONE * SIZE
	_rig.position = -GROUND * SIZE
	_idle = MOTION.get_animation(&"idle")
	for i in _idle.get_track_count():
		var p := String(_idle.track_get_path(i)).get_slice(":", 0)
		_bones.append(_rig.get_node(p) as Bone2D)
	for b in ["Spine", "Head", "ShoulderLead", "ElbowLead", "Pendulum", "TrainMid"]:
		_turns.append(_rig.find_child(b, true, false) as Bone2D)
	_watch_minute = _rig.find_child("WatchMinute", true, false) as Bone2D
	_watch_hour = _rig.find_child("WatchHour", true, false) as Bone2D
	# Keep all art in this monster's one battle Z plane, not scattered among
	# other monsters / intent and effect layers. Bone-local mounts still drive
	# each original plate. Equal Z retains the preview's original tree order.
	_ink = Node2D.new()
	_ink.name = "Ink"
	_rig.add_child(_ink)
	for child in _rig.find_children("*", "Sprite2D", true, false):
		var s := child as Sprite2D
		_layers.append([s.z_index, _layers.size(), s, s.get_parent(), s.transform])
	_layers.sort_custom(func(a, b): return a[0] < b[0] or (a[0] == b[0] and a[1] < b[1]))
	for x in _layers:
		var plate: Sprite2D = x[2]
		plate.reparent(_ink, false)
		plate.z_index = 0
		plate.z_as_relative = true
	sample(0.0, "idle", 0.0, 9.0, false)

# The shared renderer keeps the three forecast dots and FL masking. Direction is
# used only when the move actually starts, never displayed while still forecast.
func set_battle_context(_beat_no: int, _beat_count: int, intent: String, _values, _masked: bool) -> void:
	_intent = intent

func _hand_step(key: StringName, phase: float) -> Vector2:
	if key == &"tune_up" or key == &"tune_down":
		var t := (phase - 1.0) * (0.57 if phase <= 1.0 else 0.38)
		var fraction := smoothstep(-0.11, 0.28, t) * (-1.0 if key == &"tune_down" else 1.0)
		return Vector2(TAU, 1.09) * fraction
	if key == &"late":
		var t := (phase - 1.0) * (0.69 if phase <= 1.0 else 0.48)
		return Vector2(1.06 * smoothstep(-0.04, 0.25, t), 0)
	return Vector2.ZERO

func sample(clock: float, motion: String, progress: float, hurt_age: float, _hard: bool) -> void:
	if _rig == null:
		return
	var key: StringName = &"idle"
	match motion:
		"early": key = &"early"
		"late": key = &"late"
		"tune":
			# A held contact must not change direction if UI preview advances
			# its forecast before the recovery finishes.
			if _previous in [&"tune_down", &"tune_up"] and progress >= _last_phase:
				key = _previous
			else:
				key = &"tune_down" if _intent.begins_with("EARLIER") else &"tune_up"
	var phase := clampf(progress, 0.0, 2.0)
	if key != _previous or (key != &"idle" and phase < _last_phase - 0.001):
		# Keep clock hands continuous from action to action even if an impact
		# was interrupted. A normal completed move uses its exact end angle.
		var carry := _hand_step(_previous, 2.0 if _last_phase >= 1.0 else _last_phase)
		_hand_bias = Vector2(fposmod(_hand_bias.x + carry.x, TAU), fposmod(_hand_bias.y + carry.y, TAU))
	_previous = key
	_last_phase = phase
	var t := fposmod(clock, _idle.length)
	var act: Animation = null if key == &"idle" else MOTION.get_animation(key)
	var hip: Vector2 = _idle.value_track_interpolate(0, t)
	if act != null:
		hip += Vector2(act.value_track_interpolate(0, phase))
	_bones[0].position = hip
	for i in range(1, _bones.size()):
		var r := float(_idle.value_track_interpolate(i, t))
		if act != null:
			r += float(act.value_track_interpolate(i, phase))
		_bones[i].rotation = r
	# The watch and forearms share the shoulders' slow sway. Keep the boot
	# tracks planted and let the metronome run a little behind the head.
	var rest := 1.0 - smoothstep(0.0, .57, phase) + smoothstep(1.44, 2.0, phase)
	var lean := sin(clock * 2.15) * rest
	_turns[0].rotation += .034 * lean
	_turns[1].rotation += .039 * sin(clock * 2.15 - .74) * rest
	_turns[5].rotation -= .047 * sin(clock * 2.15 - .96) * rest
	var hands := _hand_bias + _hand_step(key, phase)
	_watch_minute.rotation = clock * 0.65 + hands.x
	_watch_hour.rotation = clock * 0.20 + hands.y
	if hurt_age >= 0 and hurt_age < 0.28:
		var k := sin(PI * clampf(hurt_age / 0.28, 0.0, 1.0)) * exp(-hurt_age * 10.0)
		_turns[0].rotation += 0.16 * k
		_turns[1].rotation -= 0.20 * k
		_turns[2].rotation += 0.15 * k
		_turns[3].rotation -= 0.29 * k
		_turns[4].rotation += 0.36 * k
		_turns[5].rotation -= 0.18 * k
	# Stop the brass weight inside the wooden frame at the extreme of "late".
	var bob := _turns[4]
	bob.rotation += .061 * sin(clock * 3.4 - .63) * rest
	var limit := .43 if bob.rotation > 0.0 else .27
	bob.rotation = limit * tanh(bob.rotation / limit)
	watch_center = to_local(_watch_minute.global_position)
	crown_pivot = to_local(bob.global_position)
	var inv := _ink.global_transform.affine_inverse()
	for x in _layers:
		var plate: Sprite2D = x[2]
		var joint: Bone2D = x[3]
		var mount: Transform2D = x[4]
		plate.transform = inv * joint.global_transform * mount
