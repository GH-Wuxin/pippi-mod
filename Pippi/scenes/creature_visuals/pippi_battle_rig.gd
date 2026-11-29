extends Node2D

const Motions = preload("res://Pippi/scenes/creature_visuals/pippi_battle_motions.gd")
const Stylus = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_motions.gd")
const Signature = preload("res://Pippi/scenes/creature_visuals/pippi_signature_poses.gd")
const SkillPoses = preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const PowerPoses = preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd")
const Wounded = preload("res://Pippi/scenes/creature_visuals/pippi_wounded_motions.gd")
const PoseMesh = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")
const SEATED := preload("res://Pippi/images/creature_visuals/pippi/pippi_rest_site.png")
const WOUNDED_SEATED := preload("res://Pippi/images/creature_visuals/pippi/wounded/seat.png")
const SEATED_FACE := Rect2(340, 141, 483, 457)
const SEATED_FLOOR := Vector2(654, 1458)
const SEATED_SCALE := 0.180
const DEFEAT_FLOOR := Vector2(575, 1244)
const ART_SCALE := 0.178
const DEFAULT_PORTRAIT := Rect2(291, 12, 423, 388)
const ROSE := Color("#f99fc3")
const LILAC := Color("#d8c6ff")
const GOLD := Color("#ffdbac")
const TEAR := Color("#a9dff8")

# Every drawing is registered to its shoe baseline and the same apparent head width.
const DRAWINGS := {
	&"ready": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/ready.png"), Vector2(497, 1521), ART_SCALE, DEFAULT_PORTRAIT],
	&"hit": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/hit.png"), Vector2(495.5, 1521), ART_SCALE, Rect2(292, 12, 411, 392)],
	&"head_contact": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/head_contact.png"), Vector2(489, 1500), 0.180, Rect2(266, 10, 532, 478)],
	&"crouch": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch.png"), Vector2(488, 1483), 0.194, Rect2(303, 177, 487, 448)],
	&"crouch_low": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch_low.png"), Vector2(438, 1461), 0.161, Rect2(253, 219, 598, 544)],
	&"defeat": [preload("res://Pippi/images/creature_visuals/pippi/pippi_defeat.png"), DEFEAT_FLOOR, 0.155, Rect2(348, 34, 638, 569)],
}
var drawn_pose: StringName = &"ready"
var motion_time := 0.0
var drawing_offset := Vector2.ZERO
var drawing_tilt := 0.0
var active_motion: StringName = &"idle"

static var _defeat_meshes: Dictionary[StringName, PoseMesh] = {}
var _painted_pose := Node2D.new()
var _defeat_mesh: PoseMesh
var _defeat_targets := PackedVector2Array()
var _sob_shift := Vector2.ZERO
var _stylus := Stylus.new()
var _cosmetic_rng := RandomNumberGenerator.new()
var _attack_variant := -1
var _summit_landed := false
var _effects := Node2D.new()
var _animator := AnimationPlayer.new()
var _displayed_pose: StringName = &""
var _drawing_origin := Vector2.ZERO
var _drawing_scale := 1.0
var _sob_time := 0.0
var _low_health := false
var _note_released := false
var _note_origin := Vector2.ZERO
var _signature := Signature.new()
var _signature_id := 0
var _heavy_recoil := false
var _skill := SkillPoses.new()
var _power_card := PowerPoses.new()
var _has_hidden := false
var _hidden_phase := 0.0
var _skill_id := 0
var _skill_seat := Sprite2D.new()
var _auto_return := 0.0


func _ready() -> void:
	_cosmetic_rng.randomize()
	_painted_pose.name = "PaintedPose"
	_painted_pose.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_painted_pose.draw.connect(_draw_defeat_pose)
	add_child(_painted_pose)
	_stylus.name = "Stylus"
	add_child(_stylus)
	_skill_seat.name = "SkillSeat"
	_skill_seat.texture = SEATED
	_skill_seat.centered = false
	_skill_seat.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_skill_seat.offset = -SEATED_FLOOR
	_skill_seat.scale = Vector2.ONE * SEATED_SCALE
	_skill_seat.hide()
	add_child(_skill_seat)
	_effects.name = "Effects"
	_effects.z_index = 8
	_effects.draw.connect(_draw_effects)
	add_child(_effects)

	_animator.name = "AnimationPlayer"
	add_child(_animator)
	_build_animations()
	_animator.mixer_applied.connect(_apply_drawing)
	_animator.animation_started.connect(_on_animation_started)
	_animator.animation_finished.connect(_on_animation_finished)
	play_motion(&"idle")


func play_motion(motion: StringName) -> void:
	if not _animator.has_animation(motion):
		return
	_animator.stop()
	_animator.play(motion)
	_animator.advance(0.0)


# The Architect supplies the time between winding up and landing each hit.
func wind_up_summit_attack() -> void:
	if _summit_landed and _animator.current_animation == &"attack":
		_animator.stop()
	_animator.play(&"attack", -1.0, 0.5)
	_animator.seek(6.0 / Motions.FPS, true)


func land_summit_attack() -> void:
	_animator.play(&"attack", -1.0, 4.5)
	_animator.seek(float(Stylus.CONTACT_FRAME) / Motions.FPS, true)
	_summit_landed = true


func _on_animation_started(motion: StringName) -> void:
	_signature.kind = 0
	_skill.kind = 0
	_power_card.kind = 0
	_skill_seat.hide()
	if motion in [&"hurt", &"die"]:
		_auto_return = 0.0
	if motion != &"hurt":
		_heavy_recoil = false
	if motion == &"attack":
		_pick_attack_variant()
		_note_released = false
		_summit_landed = false


func _pick_attack_variant() -> int:
	var count := Stylus.VARIANTS.size()
	if _attack_variant < 0:
		_attack_variant = _cosmetic_rng.randi_range(0, count - 1)
	else:
		_attack_variant = (_attack_variant + _cosmetic_rng.randi_range(1, count - 1)) % count
	return _attack_variant


func _on_animation_finished(motion: StringName) -> void:
	if motion != &"die":
		play_motion(&"idle")


func set_low_health(enabled: bool) -> void:
	if _low_health == enabled:
		return
	_low_health = enabled
	if is_node_ready():
		_apply_drawing()


func begin_signature(kind: int, phase: int) -> int:
	_animator.stop(true)
	_skill.kind = 0
	_power_card.kind = 0
	_skill_seat.hide()
	_auto_return = 0.0
	_signature_id += 1
	_signature.start(kind, _pick_attack_variant() if kind == Signature.CardMotion.Style.STRIKE else phase)
	_apply_signature()
	return _signature_id


func signature_variant() -> int:
	return _signature.variant


func strike_signature(id: int, _world_point: Vector2, beat: int) -> void:
	if _signature.kind == 0 or id != _signature_id:
		return
	_signature.strike(beat)
	_signature.advance(0.0)
	_apply_signature()


func finish_signature(id: int) -> void:
	if _signature.kind != 0 and id == _signature_id:
		_signature.finish()


func is_signature_casting() -> bool:
	return _signature.kind != 0 and _signature.released < 0.0


func begin_skill(kind: int) -> int:
	_animator.stop(true)
	_signature.kind = 0
	_power_card.kind = 0
	_auto_return = 0.0
	_skill_id += 1
	_skill.start(kind)
	_apply_skill()
	return _skill_id


func beat_skill(id: int, cue: int) -> void:
	if _skill.kind != 0 and id == _skill_id:
		_skill.beat(cue)


func finish_skill(id: int) -> void:
	if _skill.kind != 0 and id == _skill_id:
		_skill.finish()


func finish_auto() -> void:
	_auto_return = 0.94


func is_skill_active() -> bool:
	return _skill.kind != 0


func recover_skill() -> void:
	finish_skill(begin_skill(SkillPoses.Style.NO_FAIL))
	_skill.beat(SkillPoses.Cue.RESCUE)


func begin_power_card(kind: int) -> void:
	_play_power(kind, false)


func recover_power_card(kind: int) -> void:
	_play_power(kind, true)


func is_power_card_active() -> bool:
	return _power_card.kind != 0


func set_hidden_trace(enabled: bool) -> void:
	_has_hidden = enabled


func power_prop_point(kind: int) -> Vector2:
	var p: Vector2 = _stylus.head_center + Vector2(51, 77)
	match kind:
		PowerPoses.Power.NIGHTCORE:
			p = _stylus.head_center + Vector2(20, -9)
		PowerPoses.Power.SEE_YOU_NEXT_TIME:
			p = _stylus.head_center + Vector2(73, -13)
		PowerPoses.Power.SUDDEN_DEATH, PowerPoses.Power.FREEDOM_DIVE, PowerPoses.Power.NUMBER_ONE:
			p = _stylus.nib
	return _stylus.get_global_transform_with_canvas() * p


func _play_power(kind: int, rescue: bool) -> void:
	_animator.stop(true)
	_skill.kind = 0
	_signature.kind = 0
	_auto_return = 0.0
	_power_card.acquire(kind, rescue)
	_apply_pose(_power_card)


func _apply_skill() -> void:
	_apply_pose(_skill)


func _apply_pose(motion: SkillPoses) -> void:
	_painted_pose.hide()
	var seated: bool = motion.clip == &"seat"
	_skill_seat.visible = seated
	_stylus.visible = not seated
	if seated:
		_skill_seat.position = motion.shift
		_skill_seat.rotation_degrees = motion.lean
		_skill_seat.texture = WOUNDED_SEATED if _low_health else SEATED
		if _low_health:
			_skill_seat.position.x += sin(TAU * motion._time * 8.2) * 0.64
	else:
		_stylus.position = motion.shift
		_stylus.rotation_degrees = motion.lean
		if _low_health and motion == _power_card:
			_stylus.position.x += sin(TAU * motion._time * 8.2) * 0.78
		_stylus.display(motion.frame, motion.clip, _low_health, motion.carry_pen, motion.transition)

func accent_recoil() -> void:
	_heavy_recoil = true
	if _animator.current_animation != &"hurt":
		play_motion(&"hurt")
	else:
		_apply_drawing()


func _apply_signature() -> void:
	var recover: float = _signature.recovery_blend()
	var clip: StringName = _signature.clip
	var end := Stylus.ATTACK_FRAMES
	match clip:
		&"power":
			end = Stylus.POWER_FRAMES
		&"cast":
			end = Stylus.CAST_FRAMES
	_stylus.show()
	_painted_pose.hide()
	_stylus.rotation_degrees = _signature.lean * (1.0 - recover)
	_stylus.position = _signature.shift * (1.0 - recover)
	var frame := lerpf(_signature.frame, float(end), recover)
	var transition: Array = _signature.transition
	if recover > 0.64 and clip != &"idle":
		var rest := smoothstep(0.64, 1.0, recover)
		if rest < 0.5:
			transition = [&"idle", 0.0, rest]
		else:
			transition = [clip, frame, 1.0 - rest]
			clip = &"idle"
			frame = 0.0
	_stylus.display(frame, clip, _low_health, true, transition)


func _apply_drawing() -> void:
	if _power_card.kind != 0:
		_apply_pose(_power_card)
		return
	if _skill.kind != 0:
		_apply_skill()
		return
	if _signature.kind != 0:
		_apply_signature()
		return
	_stylus.rotation = 0.0
	_stylus.position = Vector2.ZERO
	var frame := motion_time * Motions.FPS
	var pose := Wounded.pose_for(active_motion, floori(frame + 0.001)) if _low_health and active_motion == &"die" else drawn_pose
	var attacking := active_motion == &"attack"
	var holding_pen := active_motion != &"die" or pose in [&"ready", &"hit", &"low_health"]
	_stylus.visible = holding_pen
	_painted_pose.visible = not holding_pen
	if holding_pen:
		var variant := maxi(0, _attack_variant)
		var clip: StringName = Stylus.VARIANTS[variant] if attacking else active_motion
		if active_motion == &"die":
			clip = &"hurt" if pose == &"hit" else &"idle"
		var recoil := _heavy_recoil and clip == &"hurt"
		if recoil:
			var slip := smoothstep(0.0, 12.0, frame) * (1.0 - smoothstep(20.0, 49.0, frame))
			_stylus.rotation_degrees = -11.0 * slip
			_stylus.position.x = -79.0 * slip
		_stylus.display(frame, clip, _low_health)
		if attacking and frame + 0.001 >= Stylus.CONTACT_FRAME:
			if not _note_released:
				_note_origin = Stylus.contact_point(variant, _low_health)
				_note_released = true
		else:
			_note_released = false
		_effects.queue_redraw()
		return
	_note_released = false
	_apply_defeat_pose(pose, frame)


func _process(delta: float) -> void:
	if _power_card.kind != 0:
		if _power_card.advance(delta):
			_apply_pose(_power_card)
		else:
			_power_card.kind = 0
			play_motion(&"idle")
	_hidden_phase += delta
	_stylus.self_modulate.a = 0.81 + 0.095 * sin(_hidden_phase * 5.4) if _has_hidden else 1.0
	if _skill.kind != 0:
		if _skill.advance(delta):
			_apply_skill()
		else:
			_skill.kind = 0
			_skill_seat.hide()
			play_motion(&"idle")
	if _auto_return > 0.0:
		_auto_return -= delta
		if _skill.kind == 0 and _power_card.kind == 0 and _signature.kind == 0 and _animator.current_animation == &"idle":
			_animator.stop(true)
			_auto_return = 0.0
			_skill_id += 1
			_skill.start(SkillPoses.Style.AUTO, true)
			_apply_skill()
	if _signature.kind != 0:
		if _signature.advance(delta):
			_apply_signature()
		else:
			_signature.kind = 0
			play_motion(&"idle")
	if drawn_pose == &"defeat" and _painted_pose.visible:
		_sob_time += delta
		var beat := fmod(_sob_time, 1.16)
		var sob := exp(-pow((beat - 0.28) / 0.13, 2.0))
		sob += 0.60 * exp(-pow((beat - 0.51) / 0.105, 2.0))
		_sob_shift = Vector2(sin(_sob_time * 19.0) * sob * 0.8, -sob * 1.8)
		_painted_pose.rotation_degrees = drawing_tilt + sin(_sob_time * 18.0) * sob * 0.75
		_painted_pose.position.x = drawing_offset.x + sin(_sob_time * 19.0) * sob * 1.4
		_painted_pose.queue_redraw()
	_effects.queue_redraw()


func _apply_defeat_pose(pose: StringName, frame: float) -> void:
	var keys: Array = Wounded.KEYS[&"die"] if _low_health else Motions.CLIPS[&"die"]["cels"]
	var next: Array = []
	var start := 0.0
	for key in keys:
		if frame < float(key[0]):
			next = key
			break
		start = float(key[0])
	var first := _defeat_surface(pose)
	var last := first if next.is_empty() else _defeat_surface(next[1])
	var blend := 0.0 if next.is_empty() else smoothstep(start, float(next[0]), frame)
	var displayed: StringName = pose if blend < 0.5 else next[1]
	if displayed != _displayed_pose:
		_displayed_pose = displayed
		_sob_time = 0.0
		_sob_shift = Vector2.ZERO
		var drawing := _drawing_for(displayed)
		_drawing_origin = drawing[1]
		_drawing_scale = drawing[2]
	_defeat_mesh = first if blend < 0.5 else last
	_defeat_targets = PoseMesh.blend_landmarks(first.marks, last.marks, blend)
	_painted_pose.position = drawing_offset
	_painted_pose.rotation_degrees = drawing_tilt
	_painted_pose.queue_redraw()


func _defeat_surface(pose: StringName) -> PoseMesh:
	if not _defeat_meshes.has(pose):
		var drawing := _drawing_for(pose)
		var art: Texture2D = drawing[0]
		var at: Vector2 = drawing[1]
		var factor: float = drawing[2]
		var portrait: Rect2 = drawing[3]
		var head := (portrait.get_center() - at) * factor
		var waist := Vector2(head.x * 0.6, head.y * 0.47)
		var points := PackedVector2Array([head, waist, Vector2(-21, 0), Vector2(21, 0)])
		var size := art.get_size()
		_defeat_meshes[pose] = PoseMesh.new(art, Rect2(Vector2.ZERO, size),
			Rect2(-at * factor, size * factor), points, Vector2.ZERO, Vector2.ZERO, 0.0)
	return _defeat_meshes[pose]


func _draw_defeat_pose() -> void:
	if _defeat_mesh == null:
		return
	var targets := PackedVector2Array(_defeat_targets)
	targets[PoseMesh.HEAD] += _sob_shift
	targets[PoseMesh.WAIST] += _sob_shift * 0.38
	_defeat_mesh.draw_on(_painted_pose, targets, Transform2D.IDENTITY)


func portrait_frame() -> Array:
	if _skill_seat.visible:
		return [_skill_seat.texture, SEATED_FACE]
	if _stylus.visible:
		return _stylus.portrait_frame()
	var drawing: Array = _drawing_for(_displayed_pose if _displayed_pose != &"" else drawn_pose)
	return [drawing[0], drawing[3]]


func _drawing_for(pose: StringName) -> Array:
	return Wounded.DRAWINGS[pose] if Wounded.DRAWINGS.has(pose) else DRAWINGS[pose]


func portrait_material() -> Material:
	return null if _stylus.visible or _skill_seat.visible else _painted_pose.material


func _build_animations() -> void:
	var library := AnimationLibrary.new()
	for motion in Motions.CLIPS:
		var clip: Dictionary = Motions.CLIPS[motion]
		var frame_rate := Motions.FPS * float(clip.get("speed", 1.0))
		var animation := Animation.new()
		animation.length = float(clip["end"]) / frame_rate
		animation.loop_mode = Animation.LOOP_LINEAR if motion == &"idle" else Animation.LOOP_NONE
		_add_keys(animation, &"active_motion", [[0, motion]], frame_rate, Animation.UPDATE_DISCRETE)
		# Drawings and effects read motion_time in seconds on the authored 60 Hz timeline.
		var authored_duration := float(clip["end"]) / Motions.FPS
		_add_keys(animation, &"motion_time", [[0, 0.0], [clip["end"], authored_duration]], frame_rate)
		_add_keys(animation, &"drawn_pose", clip["cels"], frame_rate, Animation.UPDATE_DISCRETE)
		_add_keys(animation, &"drawing_offset", clip.get("shift", [[0, Vector2.ZERO]]), frame_rate)
		_add_keys(animation, &"drawing_tilt", clip.get("tilt", [[0, 0.0]]), frame_rate)
		library.add_animation(motion, animation)
	library.add_animation(&"powerup", library.get_animation(&"power"))
	library.add_animation(&"revive", library.get_animation(&"idle"))
	_animator.add_animation_library(&"", library)


func _add_keys(animation: Animation, property: StringName, keys: Array, frame_rate: float, mode := Animation.UPDATE_CONTINUOUS) -> void:
	var track := animation.add_track(Animation.TYPE_VALUE)
	animation.track_set_path(track, NodePath(".:%s" % property))
	animation.value_track_set_update_mode(track, mode)
	for key in keys:
		animation.track_insert_key(track, float(key[0]) / frame_rate, key[1])


func _draw_effects() -> void:
	if _signature.kind != 0 or _skill.kind != 0:
		return
	match active_motion:
		&"hurt":
			_draw_recoil()
		&"block":
			_draw_pen_guard()
		&"attack":
			_draw_stylus_impact()
		&"cast":
			_draw_slider()
		&"power":
			_draw_power_burst()
		&"die":
			_draw_defeat()


func _draw_recoil() -> void:
	var age := (motion_time * Motions.FPS - 3.0) / 24.0
	if age < 0.0 or age >= 1.0:
		return
	var origin: Vector2 = _stylus.head_center + Vector2(25, -5)
	for i in range(3):
		var ray := Vector2.from_angle(-1.16 + 0.63 * i)
		var at := origin + ray * (7.0 + 21.0 * age)
		_draw_star(at, (5.0 - i * 0.7) * (1.0 - age), Color(GOLD, 1.0 - age), 0.2 + i)


func _draw_pen_guard() -> void:
	var frame := motion_time * Motions.FPS
	if frame < 10.0 or frame >= 53.0:
		return
	var opacity := smoothstep(10.0, 17.0, frame) * (1.0 - smoothstep(35.0, 53.0, frame))
	var center: Vector2 = _stylus.barrel_cap.lerp(_stylus.nib, 0.81)
	var pulse := 1.0 - smoothstep(23.0, 34.0, frame) if frame >= 23.0 else 0.0
	var edge := PackedVector2Array()
	for i in range(35):
		var angle := lerpf(-1.58, 1.58, i / 34.0)
		edge.append(center + Vector2(cos(angle) * (18.0 + 4.0 * pulse), sin(angle) * 39.0))
	var surface := edge.duplicate()
	surface.append(center - Vector2(4, 0))
	_effects.draw_colored_polygon(surface, Color(LILAC, 0.13 * opacity))
	_effects.draw_polyline(edge, Color(LILAC, 0.90 * opacity), 2.6, true)
	_draw_star(center + Vector2(21,-3), 8.0 * pulse, Color(GOLD, opacity * pulse), 0.12)


func _draw_slider() -> void:
	var frame := motion_time * Motions.FPS
	if frame < Stylus.SLIDER_START or frame >= 67.0:
		return
	var last := minf(frame, float(Stylus.SLIDER_END))
	var opacity := 1.0 - smoothstep(50.0, 67.0, frame)
	var path := PackedVector2Array()
	for f in range(Stylus.SLIDER_START, ceili(last), 2):
		path.append(Stylus.nib_at(&"cast", f, _low_health))
	var point := Stylus.nib_at(&"cast", last, _low_health)
	path.append(point)
	if path.size() > 1:
		_draw_round_stroke(path, Color(LILAC, 0.85 * opacity), 7.0)
		_draw_round_stroke(path, Color(ROSE.darkened(0.30), opacity), 4.0)
	_effects.draw_arc(path[0], 7.5, 0, TAU, 28, Color(LILAC, opacity), 1.7, true)
	_effects.draw_circle(point, 4.0, Color(GOLD, opacity), true, -1.0, true)


func _draw_round_stroke(path: PackedVector2Array, tint: Color, width: float) -> void:
	# A slider can reverse direction at its tip. Round joins keep that corner inside the stroke.
	for i in range(path.size() - 1):
		if not path[i].is_equal_approx(path[i + 1]):
			_effects.draw_line(path[i], path[i + 1], tint, width, true)
		_effects.draw_circle(path[i], width * 0.5, tint, true, -1.0, true)
	_effects.draw_circle(path[-1], width * 0.5, tint, true, -1.0, true)


func _draw_power_burst() -> void:
	var age := (motion_time * Motions.FPS - Stylus.POWER_PEAK) / 42.0
	if age < -0.0001 or age >= 1.0:
		return
	age = maxf(age, 0.0)
	var from := Stylus.nib_at(&"power", Stylus.POWER_PEAK, _low_health)
	var alpha := 1.0 - smoothstep(0.17, 1.0, age)
	var spread := ease(age, 0.52)
	_effects.draw_arc(from, 6.0 + 23.0 * spread, 0, TAU, 42, Color(ROSE, alpha * (1.0 - age)), 2.2, true)
	for i in range(6):
		var ray := Vector2.from_angle(-PI * 0.94 + i * PI * 0.22)
		var star := from + ray * (6.0 + (31.0 + (i % 3) * 6.0) * spread)
		star.y += 17.0 * age * age
		_draw_star(star, (5.5 + (i % 2) * 1.5) * (1.0 - age), Color(GOLD.lerp(ROSE, i % 2 * 0.46), alpha), i * 0.4 + age)


func _draw_stylus_impact() -> void:
	var age := (motion_time - float(Stylus.CONTACT_FRAME) / Motions.FPS) / 0.44
	if not _note_released or age < -0.0001 or age >= 1.0:
		return
	age = maxf(age, 0.0)
	var opacity := 1.0 - smoothstep(0.02, 1.0, age)
	var radius := 6.0 + 20.0 * ease(age, 0.55)
	var center := _note_origin
	match _attack_variant:
		0:
			center += Vector2(78, 1) * age
			_effects.draw_line(center - Vector2(27 * age, 0), center, Color(ROSE, opacity * 0.7), 2.0, true)
		1:
			var trail := PackedVector2Array()
			for i in range(12):
				var t := age * float(i) / 11.0
				trail.append(center + Vector2(43 * t, -38 * t + 13 * t * t))
			if age > 0.001:
				_effects.draw_polyline(trail, Color(LILAC, opacity * 0.78), 2.5, true)
			center = trail[-1]
		2:
			center += Vector2(15, 12) * age
			for side in [-1, 1]:
				var ray := Vector2(0.86 * side, -0.5)
				_effects.draw_line(center + ray * (radius + 2), center + ray * (radius + 9), Color(GOLD, opacity), 1.7, true)
	_effects.draw_arc(center, radius, 0, TAU, 38, Color(LILAC if _attack_variant == 1 else ROSE, opacity * 0.92), 2.4, true)
	_draw_star(center, 8.0 * (1.0 - age), Color(GOLD, opacity), 0.15 + age)


func _draw_defeat() -> void:
	var puff := (motion_time - 0.88) / 0.54
	if puff > 0.0 and puff < 1.0:
		for i in range(6):
			var direction := Vector2.from_angle(-PI + PI * float(i) / 5.0)
			var at := Vector2(3, -15) + direction * (13.0 + 42.0 * puff)
			_effects.draw_circle(at, 11.0 * (1.0 - puff) + 1.2, Color(LILAC, (1.0 - puff) * 0.58), true, -1.0, true)
	if drawn_pose != &"defeat":
		return
	var eye_points := [Vector2(653, 502), Vector2(865, 481)]
	if _displayed_pose == &"wounded_die_3":
		eye_points = [Vector2(196, 214), Vector2(269, 210)]
	var head_shift := _defeat_targets[PoseMesh.HEAD] - _defeat_mesh.marks[PoseMesh.HEAD] + _sob_shift
	for eye in range(eye_points.size()):
		var at_eye: Vector2 = (eye_points[eye] - _drawing_origin) * _drawing_scale + head_shift
		var origin := to_local(_painted_pose.to_global(at_eye))
		var age := fmod(_sob_time * 0.98 + eye * 0.28, 1.0)
		var outward := -1.0 if eye == 0 else 1.0
		var at := origin + Vector2(outward * (3.0 + age * 24.0), -12.0 * age + age * age * 32.0)
		var radius := 4.0 - 1.1 * age
		var alpha := smoothstep(0.0, 0.16, age) * (1.0 - smoothstep(0.62, 1.0, age))
		_effects.draw_colored_polygon(PackedVector2Array([
			at + Vector2(0, -radius * 1.65), at + Vector2(radius, 0.0), at + Vector2(radius * 0.64, radius * 0.86),
			at + Vector2(0, radius), at + Vector2(-radius * 0.64, radius * 0.86), at + Vector2(-radius, 0.0),
		]), Color(TEAR, alpha))


func _draw_star(at: Vector2, size: float, tint: Color, angle: float) -> void:
	if size < 0.25 or tint.a <= 0.0:
		return
	var points := PackedVector2Array()
	for i in range(8):
		var radius := size if i % 2 == 0 else size * 0.28
		points.append(at + Vector2.from_angle(angle + PI * i / 4.0) * radius)
	_effects.draw_colored_polygon(points, tint)
