extends Node2D
## 35-bone battle puppet from the accepted skeletal review. Combat owns the clock
## and the contacts; this adapter only positions the performer.
const Actor := preload("res://Pippi/scenes/monsters/finale/live_rebuild/ryuta/performer.tscn")
const FPS := 60.0
# Authored with .371 art-to-review scale; the original actor is .334.
const ART_SCALE := .334 / .371
const STOMP := [196., 204., 212.]
const PALM := [280., 288., 296.]
const FINAL := [371., 375., 379., 383., 387., 391., 395.]
var _view: Node2D
var _ap: AnimationPlayer
var _bones: Array[Bone2D] = []
var _neutral_pos := PackedVector2Array()
var _neutral_rot := PackedFloat32Array()
var _hurt_pos := PackedVector2Array()
var _hurt_rot := PackedFloat32Array()
var _near_open: Polygon2D
var _far_open: Polygon2D
var _near_fist: Polygon2D
var _beat := 1
var _total := 1
var _intent := ""
var _chart := 0
var sampled_frame := 0.0

func setup(_species: String) -> void:
	if _view != null:
		return
	_view = Actor.instantiate() as Node2D
	add_child(_view)
	_view.scale = Vector2.ONE * ART_SCALE
	_ap = _view.get_node("AnimationPlayer")
	_ap.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	_ap.play(&"Review")
	var sk: Skeleton2D = _view.get_node("Performer/Skeleton")
	_near_open = _view.get_node("Performer/GlovePalmN")
	_near_fist = _view.get_node("Performer/GloveFistN")
	_far_open = _view.get_node("Performer/GlovePalmF")
	for i in sk.get_bone_count():
		_bones.append(sk.get_bone(i))
	_seek(0.)
	for b in _bones:
		_neutral_pos.append(b.position)
		_neutral_rot.append(b.rotation)
	# The original half-health flinch supplies a small, directional upper-body
	# displacement. Apply as an additive animation, never replace a contact pose.
	_seek(60.)
	for i in _bones.size():
		_hurt_pos.append(_bones[i].position - _neutral_pos[i])
		_hurt_rot.append(angle_difference(_neutral_rot[i], _bones[i].rotation))
	_seek(0.)

func set_battle_context(beat_no: int, beat_count: int, intent: String, values: PackedInt32Array, _masked: bool) -> void:
	_beat = maxi(1, beat_no)
	_total = maxi(1, beat_count)
	_intent = intent
	_chart = values[2] if values.size() > 2 else 0

func _seek(frame: float) -> void:
	sampled_frame = clampf(frame, 0., 468.)
	_ap.seek(sampled_frame / FPS, true)

func _blend_home(amount: float) -> void:
	if amount <= 0.:
		return
	for i in _bones.size():
		var b := _bones[i]
		b.position = b.position.lerp(_neutral_pos[i], amount)
		b.rotation = lerp_angle(b.rotation, _neutral_rot[i], amount)
	_near_open.modulate.a *= 1. - amount
	_near_fist.modulate.a = lerpf(_near_fist.modulate.a, 1., amount)
	_far_open.modulate.a *= 1. - amount

func sample(clock: float, motion: String, progress: float, hurt_age: float, _hard: bool) -> void:
	if _view == null:
		setup("ryuta")
	var f := 27. - 26. * cos(clock * TAU / 2.9)
	var home := 0.
	var p := clampf(progress, 0., 2.)
	if motion == "bow":
		f = lerpf(74., 105., p) if p <= 1. else lerpf(105., 167., p-1.)
	elif motion in ["cheer","stomp","shout","rally"]:
		var hits: Array = STOMP
		var prep := 167.
		var release := 248.
		var single := motion != "cheer" or _total == 1
		var index := clampi(_beat - 1, 0, 6)
		if motion == "shout" or motion == "rally":
			hits = PALM
			prep = 248.
			release = 339.
			# Airborne palm, not rapid simulated extra attacks.
			index = 0
		elif _intent == "SEVEN_MOVE" or _total >= 7 or _chart == 3:
			hits = FINAL
			prep = 339.
			release = 452.
		elif _intent == "THREE_MORE_MOVE" or _chart == 2:
			hits = PALM
			prep = 248.
			release = 339.
		elif _total == 4:
			# Whitecar's pre-bow CLAP has four native contacts. Use consecutive
			# alternating footfalls from the seven-hit source, never invent a hit.
			hits = FINAL
			prep = 339.
			release = 452.
		index = mini(index, hits.size()-1)
		var contact: float = hits[index]
		var before: float = hits[index-1] if index > 0 else prep
		if p <= 1.:
			f = lerpf(before, contact, p)
		elif _beat < _total and not single:
			f = contact
		elif index == hits.size()-1:
			f = lerpf(contact, release, p-1.)
		else:
			# Single, interrupted or off-length phrase: do not play through
			# subsequent review beats during the game's recovery.
			f = lerpf(contact, contact+2., clampf((p-1.)*4.,0.,1.))
			home = smoothstep(1.14,2.,p)
	_seek(f)
	_blend_home(home)
	if hurt_age >= 0. and hurt_age < .28:
		var recoil := (1. - smoothstep(.025, .28, hurt_age)) * .8
		for i in _bones.size():
			var b := _bones[i]
			if b.name in [&"Spine",&"Chest",&"Neck",&"Head",&"ClavicleNear",&"ClavicleFar"]:
				b.position += _hurt_pos[i] * recoil
				b.rotation += _hurt_rot[i] * recoil
