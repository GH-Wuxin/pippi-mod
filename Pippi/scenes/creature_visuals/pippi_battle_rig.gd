extends Node2D

const Motions = preload("res://Pippi/scenes/creature_visuals/pippi_battle_motions.gd")
const Stylus = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_motions.gd")
const Wounded = preload("res://Pippi/scenes/creature_visuals/pippi_wounded_motions.gd")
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
	&"head_contact": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/head_contact.png"), Vector2(489, 1500), 0.169, Rect2(266, 10, 532, 478)],
	&"crouch": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch.png"), Vector2(488, 1483), 0.154, Rect2(303, 177, 487, 448)],
	&"crouch_low": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch_low.png"), Vector2(438, 1461), 0.124, Rect2(253, 219, 598, 544)],
	&"defeat": [preload("res://Pippi/images/creature_visuals/pippi/pippi_defeat.png"), DEFEAT_FLOOR, 0.12, Rect2(348, 34, 638, 569)],
}
var drawn_pose: StringName = &"ready"
var motion_time := 0.0
var drawing_offset := Vector2.ZERO
var upper_body_offset := Vector2.ZERO
var drawing_tilt := 0.0
var active_motion: StringName = &"idle"

var _painted_pose := Polygon2D.new()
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


func _ready() -> void:
	_cosmetic_rng.randomize()
	_painted_pose.name = "PaintedPose"
	add_child(_painted_pose)
	_stylus.name = "Stylus"
	add_child(_stylus)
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
	if motion == &"attack":
		var count := Stylus.VARIANTS.size()
		if _attack_variant < 0:
			_attack_variant = _cosmetic_rng.randi_range(0, count - 1)
		else:
			_attack_variant = (_attack_variant + _cosmetic_rng.randi_range(1, count - 1)) % count
		_note_released = false
		_summit_landed = false


func _on_animation_finished(motion: StringName) -> void:
	if motion != &"die":
		play_motion(&"idle")


func set_low_health(enabled: bool) -> void:
	if _low_health == enabled:
		return
	_low_health = enabled
	if is_node_ready():
		_apply_drawing()


func _apply_drawing() -> void:
	var frame := motion_time * Motions.FPS
	var pose := Wounded.pose_for(active_motion, floori(frame + 0.001)) if _low_health and active_motion == &"die" else drawn_pose
	var attacking := active_motion == &"attack"
	var holding_pen := active_motion != &"die" or pose in [&"ready", &"low_health"]
	_stylus.visible = holding_pen
	_painted_pose.visible = not holding_pen
	if holding_pen:
		var variant := maxi(0, _attack_variant)
		var clip: StringName = Stylus.VARIANTS[variant] if attacking else active_motion
		if active_motion == &"die":
			clip = &"idle"
			frame = 0.0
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
	if pose != _displayed_pose:
		_displayed_pose = pose
		_sob_time = 0.0
		_load_pose_drawing(_drawing_for(pose))
		_painted_pose.scale = Vector2.ONE

	_painted_pose.position = drawing_offset
	_painted_pose.rotation_degrees = drawing_tilt
	var drop := 0.0
	var sway := 0.0
	var upper_body_bottom := 0.0
	match pose:
		&"head_contact":
			drop = 22.0 * smoothstep(0.25, 0.56, motion_time)
			upper_body_bottom = 856.0
		&"crouch":
			drop = 18.0 * smoothstep(0.56, 0.80, motion_time)
			upper_body_bottom = 820.0
		&"crouch_low":
			drop = -27.0 * (1.0 - smoothstep(0.80, 1.05, motion_time))
			upper_body_bottom = 970.0
	_shape_pose_drawing(drop, upper_body_bottom, sway)


func _process(delta: float) -> void:
	if drawn_pose == &"defeat":
		_sob_time += delta
		var beat := fmod(_sob_time, 1.16)
		var sob := exp(-pow((beat - 0.28) / 0.13, 2.0))
		sob += 0.60 * exp(-pow((beat - 0.51) / 0.105, 2.0))
		_painted_pose.scale = Vector2(1.0, 1.0 - 0.032 * sob)
		_painted_pose.position.x = sin(_sob_time * 19.0) * sob * 1.4
	_effects.queue_redraw()


func _load_pose_drawing(drawing: Array) -> void:
	var art: Texture2D = drawing[0]
	_drawing_origin = drawing[1]
	_drawing_scale = drawing[2]
	var size := art.get_size()
	var points := PackedVector2Array([Vector2.ZERO, Vector2(size.x, 0), size, Vector2(0, size.y)])
	var rows: Array[Vector2i] = [Vector2i(0, 1)]
	for row in range(1, 12):
		var y := size.y * float(row) / 12.0
		rows.append(Vector2i(points.size(), points.size() + 1))
		points.append(Vector2(0, y))
		points.append(Vector2(size.x, y))
	rows.append(Vector2i(3, 2))
	var strips: Array[PackedInt32Array] = []
	for index in range(rows.size() - 1):
		strips.append(PackedInt32Array([rows[index].x, rows[index].y, rows[index + 1].y, rows[index + 1].x]))
	_painted_pose.texture = art
	_painted_pose.uv = points
	_painted_pose.polygon = points
	_painted_pose.internal_vertex_count = points.size() - 4
	_painted_pose.polygons = strips

func _pose_point(uv: Vector2, origin: Vector2, art_scale: float) -> Vector2:
	var weight := 1.0 - smoothstep(0.48, 0.92, uv.y / origin.y)
	return (uv - origin) * art_scale + upper_body_offset * weight

func _shape_pose_drawing(drop: float, upper_body_bottom := 0.0, sway := 0.0) -> void:
	var points := PackedVector2Array()
	for uv in _painted_pose.uv:
		var point := _pose_point(uv, _drawing_origin, _drawing_scale)
		# The entire upper body, including both arms, translates as one drawing.
		point += Vector2(sway, drop) * (1.0 - smoothstep(upper_body_bottom, _drawing_origin.y - 130.0, uv.y))
		points.append(point)
	_painted_pose.polygon = points


func portrait_frame() -> Array:
	if _stylus.visible:
		return _stylus.portrait_frame()
	var drawing: Array = _drawing_for(_displayed_pose if _displayed_pose != &"" else drawn_pose)
	return [drawing[0], drawing[3]]


func _drawing_for(pose: StringName) -> Array:
	return Wounded.DRAWINGS[pose] if Wounded.DRAWINGS.has(pose) else DRAWINGS[pose]


func portrait_material() -> Material:
	return null if _stylus.visible else _painted_pose.material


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
		_add_keys(animation, &"upper_body_offset", clip.get("upper", [[0, Vector2.ZERO]]), frame_rate)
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
	for eye in range(eye_points.size()):
		var origin := to_local(_painted_pose.to_global((eye_points[eye] - _drawing_origin) * _drawing_scale))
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
