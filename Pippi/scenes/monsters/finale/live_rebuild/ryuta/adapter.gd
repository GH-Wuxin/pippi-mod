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
var _joint := {}
var _rest: Array[Transform2D] = []
var _contact: Array[Transform2D] = []
var _contact_frame := -1.0
var _contact_gloves := Vector3.ZERO
var strike_origin := Vector2.ZERO
var head_center := Vector2.ZERO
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
		var bone := sk.get_bone(i)
		_bones.append(bone)
		_joint[bone.name] = bone
	_seek(0.)
	for b in _bones:
		_rest.append(b.transform)
	# The original half-health flinch supplies a small, directional upper-body
	# displacement. Apply as an additive animation, never replace a contact pose.
	_seek(60.)
	for i in _bones.size():
		_hurt_pos.append(_bones[i].position - _rest[i].origin)
		_hurt_rot.append(angle_difference(_rest[i].get_rotation(), _bones[i].rotation))
	_seek(0.)

func set_battle_context(beat_no: int, beat_count: int, intent: String, values: PackedInt32Array, _masked: bool) -> void:
	_beat = maxi(1, beat_no)
	_total = maxi(1, beat_count)
	_intent = intent
	_chart = values[2] if values.size() > 2 else 0

func _seek(frame: float) -> void:
	sampled_frame = clampf(frame, 0., 468.)
	_ap.seek(sampled_frame / FPS, true)

func _blend_from(pose: Array[Transform2D], gloves: Vector3, amount: float) -> void:
	for i in _bones.size():
		var b := _bones[i]
		b.transform = pose[i].interpolate_with(b.transform,amount)
	_near_open.modulate.a = lerpf(gloves.x,_near_open.modulate.a,amount)
	_near_fist.modulate.a = lerpf(gloves.y,_near_fist.modulate.a,amount)
	_far_open.modulate.a = lerpf(gloves.z,_far_open.modulate.a,amount)

# Use the take's actual withdrawal, removing intervening blows. Match its
# entry to the glove silhouettes and the exact pose of the last real hit.
func _recover(contact: float, start: float, finish: float, t: float) -> void:
	if _contact_frame != contact:
		_seek(contact)
		_contact_frame = contact
		_contact.clear()
		for bone in _bones:
			_contact.append(bone.transform)
		_contact_gloves = Vector3(_near_open.modulate.a,_near_fist.modulate.a,_far_open.modulate.a)
	_seek(lerpf(start,finish,t))
	_blend_from(_contact,_contact_gloves,smoothstep(.015,.53,t))
	var bounce := sin(PI * minf(t/.42,1.0))
	_joint.Spine.rotation -= .046 * bounce
	_joint.Chest.rotation += .039 * sin(PI * smoothstep(.09,.57,t))
	_joint.CoatNearA.rotation -= .11 * sin(TAU * t) * (1.0-t)

func _plant(side: String, target: Transform2D, bend: float) -> void:
	var thigh: Bone2D = _joint["Thigh" + side]
	var shin: Bone2D = _joint["Shin" + side]
	var ankle: Bone2D = _joint["Ankle" + side]
	var chord: Vector2 = _joint.Hips.to_local(target.origin) - thigh.position
	var a := shin.position.length()
	var b := ankle.position.length()
	var distance := clampf(chord.length(),absf(a-b)+.001,a+b-.001)
	var inner := acos(clampf((a*a+distance*distance-b*b)/(2*a*distance),-1.0,1.0))
	var direction := chord.angle() + bend * inner
	thigh.rotation = direction - shin.position.angle()
	shin.rotation = (chord - Vector2.from_angle(direction)*a).angle() - direction - ankle.position.angle() + shin.position.angle()
	ankle.global_transform = target

func _weight(clock: float, motion: String, p: float) -> void:
	var idle := 1.0 if motion == "idle" else smoothstep(1.46,2.0,p)
	if motion != "idle" and _beat == 1:
		idle += 1.0-smoothstep(0.0,.38,p)
	var breathe := sin(clock*3.22)
	var sway := sin(clock*1.61-.31)
	var count := sin(clock*6.44-.92)
	var near: Transform2D = _joint.AnkleN.global_transform
	var far: Transform2D = _joint.AnkleF.global_transform
	var offset := Vector2(7.0*sway, 4.2*breathe + 1.7*count) * idle
	var load_up := 0.0
	if motion == "stomp":
		load_up = smoothstep(.08,.60,p) * (1 - pow(clampf((p-.64)/.36,0,1),2))
		near.origin += global_transform.basis_xform(Vector2(-8,-24) * load_up)
		offset += Vector2(13,-6)*load_up
	var effort := 0.0
	if motion == "cheer" and _total > 1:
		var note := _beat - 1.0 + minf(p - 1.0,0.0)
		var strength := smoothstep(-1.0,_total-1.0,note) * (1.0-smoothstep(1.0,1.73,p))
		effort = strength * cos(PI * note)
		offset += Vector2(-5.0*effort,6.0*strength)
	_joint.Hips.position += offset
	_plant("N", near, 1.0)
	_plant("F", far, -1.0)
	_joint.Spine.rotation += (.034*sway - .022*breathe)*idle + .07*load_up - .046*effort
	_joint.Chest.rotation += .028*sin(clock*3.22-.38)*idle - .038*effort
	_joint.Head.rotation += (.042*sin(clock*3.22-.94) + .022*count)*idle + .04*effort
	_joint.ClavicleFar.rotation -= .057*breathe*idle
	_joint.UpperArmF.rotation += .093*sin(clock*3.22-.4)*idle
	_joint.ForearmF.rotation -= .132*sin(clock*3.22-.73)*idle
	_joint.UpperArmN.rotation -= .052*sway*idle
	_joint.ForearmN.rotation += .095*sin(clock*3.22-1.17)*idle - .12*effort
	_joint.CoatNearB.rotation += .073*sin(clock*3.22-1.29)*idle
	_joint.CoatFarB.rotation -= .061*sin(clock*3.22-1.48)*idle

func sample(clock: float, motion: String, progress: float, hurt_age: float, _hard: bool) -> void:
	if _view == null:
		setup("ryuta")
	var f := 27. - 26. * cos(clock * TAU / 2.9)
	var blend_in := 1.0
	var contact_to_join := -1.0
	var tail := 0.0
	var end := 0.0
	var p := clampf(progress, 0., 2.)
	if motion == "bow":
		f = lerpf(74., 105., p) if p <= 1. else lerpf(105., 167., p-1.)
		blend_in = smoothstep(0,.29,p)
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
			contact_to_join = contact
			tail = 423.0 if hits == FINAL else hits.back()
			end = release
	if contact_to_join >= 0.0:
		_recover(contact_to_join,tail,end,p-1.0)
	else:
		_seek(f)
	if blend_in < 1.0:
		_blend_from(_rest,Vector3(0,1,0),blend_in)
	# The two drawings share a wrist. Switch silhouettes at the turning point
	# of the gesture so there is never a second, half-transparent hand.
	var show_palm := _near_open.modulate.a >= _near_fist.modulate.a
	_near_open.modulate.a = 1.0 if show_palm else 0.0
	_near_fist.modulate.a = 0.0 if show_palm else 1.0
	_weight(clock,motion,p)
	if hurt_age >= 0. and hurt_age < .28:
		var recoil := smoothstep(0.0,.028,hurt_age) * (1. - smoothstep(.038, .28, hurt_age)) * .8
		for i in _bones.size():
			var b := _bones[i]
			if b.name in [&"Spine",&"Chest",&"Neck",&"Head",&"ClavicleNear",&"ClavicleFar"]:
				b.position += _hurt_pos[i] * recoil
				b.rotation += _hurt_rot[i] * recoil
	head_center = to_local(_joint.Head.global_position)
	var hand: Bone2D = _joint.WristN if _beat % 2 else _joint.WristF
	strike_origin = to_local(_joint.ToeN.global_position if motion == "stomp" else hand.global_position)
