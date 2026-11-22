extends Node2D

const Motions = preload("res://Pippi/scenes/creature_visuals/pippi_battle_motions.gd")
const Wounded = preload("res://Pippi/scenes/creature_visuals/pippi_wounded_motions.gd")
const FLOOR_IN_ART := Vector2(497.5, 1522)
const DEFEAT_FLOOR := Vector2(575, 1244)
const ART_SCALE := 0.178
const DEFAULT_PORTRAIT := Rect2(291, 12, 423, 388)
const ROSE := Color("#f99fc3")
const LILAC := Color("#d8c6ff")
const GOLD := Color("#ffdbac")
const TEAR := Color("#a9dff8")

# Every drawing is registered to its shoe baseline and the same apparent head width.
const DRAWINGS := {
	&"low_health": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/low_health.png"), Vector2(488, 1516), 0.174, Rect2(330, 12, 430, 400)],
	&"ready": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/ready.png"), Vector2(497, 1521), ART_SCALE, DEFAULT_PORTRAIT],
	&"ready_blink": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/ready_blink.png"), Vector2(497.5, 1523), ART_SCALE, DEFAULT_PORTRAIT],
	&"hit": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/hit.png"), Vector2(495.5, 1521), ART_SCALE, Rect2(292, 12, 411, 392)],
	&"brace_mid": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/brace_mid.png"), Vector2(502, 1511), 0.172, Rect2(285, 18, 449, 398)],
	&"guard": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/guard.png"), Vector2(502, 1513), 0.172, Rect2(291, 24, 438, 396)],
	&"strike_wind": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/strike_wind.png"), Vector2(494, 1516), ART_SCALE, Rect2(299, 12, 421, 394)],
	&"strike_mid": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/strike_mid.png"), Vector2(520, 1502), ART_SCALE, Rect2(319, 8, 423, 393)],
	&"strike_touch": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/strike_touch.png"), Vector2(522.5, 1502), ART_SCALE, Rect2(310, 8, 434, 393)],
	&"cast_ready": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/cast_ready.png"), Vector2(497, 1523), ART_SCALE, DEFAULT_PORTRAIT],
	&"cast_open": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/cast_open.png"), Vector2(497.5, 1521), ART_SCALE, DEFAULT_PORTRAIT],
	&"power_load": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_load.png"), Vector2(484, 1513), ART_SCALE, DEFAULT_PORTRAIT],
	&"power_mid": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_mid.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"power_high": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_high.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"power_bridge": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_bridge.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"power": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"power_soften": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_soften.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"power_down": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/power_down.png"), FLOOR_IN_ART, ART_SCALE, DEFAULT_PORTRAIT],
	&"head_contact": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/head_contact.png"), Vector2(489, 1500), 0.169, Rect2(266, 10, 532, 478)],
	&"crouch": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch.png"), Vector2(488, 1483), 0.154, Rect2(303, 177, 487, 448)],
	&"crouch_low": [preload("res://Pippi/images/creature_visuals/pippi/key_poses/crouch_low.png"), Vector2(438, 1461), 0.124, Rect2(253, 219, 598, 544)],
	&"defeat": [preload("res://Pippi/images/creature_visuals/pippi/pippi_defeat.png"), DEFEAT_FLOOR, 0.12, Rect2(348, 34, 638, 569)],
}
const HANDS_IN_ART := {
	&"strike_touch": Vector2(899, 471),
	&"cast_ready": Vector2(485, 547),
	&"cast_open": Vector2(264, 410),
}
const FACE_EDITS := {
	&"strike_wind": [preload("res://Pippi/images/creature_visuals/pippi/expressions/strike_wind.png"), Vector4(437, 188, 674, 371)],
	&"strike_mid": [preload("res://Pippi/images/creature_visuals/pippi/expressions/strike_mid.png"), Vector4(461, 184, 704, 377)],
	&"strike_touch": [preload("res://Pippi/images/creature_visuals/pippi/expressions/strike_touch.png"), Vector4(461, 183, 706, 377)],
}

var drawn_pose: StringName = &"ready"
var motion_time := 0.0
var drawing_offset := Vector2.ZERO
var upper_body_offset := Vector2.ZERO
var drawing_tilt := 0.0
var active_motion: StringName = &"idle"

var _painted_pose := Polygon2D.new()
var _effects := Node2D.new()
var _animator := AnimationPlayer.new()
var _face_material := ShaderMaterial.new()
var _displayed_pose: StringName = &""
var _drawing_origin := Vector2.ZERO
var _drawing_scale := 1.0
var _sob_time := 0.0
var _low_health := false
var _note_released := false
var _note_origin := Vector2.ZERO


func _ready() -> void:
	_face_material.shader = preload("res://Pippi/scenes/creature_visuals/pippi_battle_face.gdshader")
	_painted_pose.name = "PaintedPose"
	add_child(_painted_pose)
	_effects.name = "Effects"
	_effects.z_index = 8
	_effects.draw.connect(_draw_effects)
	add_child(_effects)

	_animator.name = "AnimationPlayer"
	add_child(_animator)
	_build_animations()
	_animator.mixer_applied.connect(_apply_drawing)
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
	_animator.play(&"attack", -1.0, 0.5)
	_animator.seek(6.0 / Motions.FPS, true)


func land_summit_attack() -> void:
	_animator.play(&"attack", -1.0, 4.5)
	_animator.seek(18.0 / Motions.FPS, true)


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
	var pose := Wounded.pose_for(active_motion, floori(motion_time * Motions.FPS + 0.001)) if _low_health else drawn_pose
	if pose != _displayed_pose:
		_displayed_pose = pose
		_sob_time = 0.0
		_load_pose_drawing(_drawing_for(pose))
		_painted_pose.scale = Vector2.ONE
		_painted_pose.material = null
		if FACE_EDITS.has(pose):
			var expression: Array = FACE_EDITS[pose]
			_face_material.set_shader_parameter("expression_art", expression[0])
			_face_material.set_shader_parameter("expression_window", expression[1])
			_painted_pose.material = _face_material

	_painted_pose.position = drawing_offset
	_painted_pose.rotation_degrees = drawing_tilt
	var drop := 0.0
	var sway := 0.0
	var upper_body_bottom := 0.0
	match pose:
		&"low_health":
			var breath := TAU * motion_time / 3.0
			var shiver := pow(maxf(0.0, sin(breath * 2.0)), 2.0)
			drop = 1.6 * (1.0 - cos(breath))
			sway = 1.7 * sin(breath * 12.0) * shiver
			upper_body_bottom = 725.0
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
	if active_motion != &"attack" or motion_time < 0.28:
		_note_released = false
	elif not _note_released:
		_note_origin = _hand_point(&"strike_touch")
		_note_released = true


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
	var drawing: Array = _drawing_for(_displayed_pose if _displayed_pose != &"" else drawn_pose)
	return [drawing[0], drawing[3]]


func _drawing_for(pose: StringName) -> Array:
	return Wounded.DRAWINGS[pose] if Wounded.DRAWINGS.has(pose) else DRAWINGS[pose]


func portrait_material() -> Material:
	return _painted_pose.material


func _hand_point(cel: StringName) -> Vector2:
	var drawing: Array
	var tip: Vector2
	if _low_health:
		match cel:
			&"strike_touch":
				drawing = Wounded.DRAWINGS[&"wounded_attack_2"]
				tip = Vector2(421, 219)
			&"cast_ready":
				drawing = Wounded.DRAWINGS[&"wounded_cast_2"]
				tip = Vector2(285, 235)
			_:
				drawing = Wounded.DRAWINGS[&"wounded_cast_3"]
				tip = Vector2(320, 264)
	else:
		drawing = DRAWINGS[cel]
		tip = HANDS_IN_ART[cel]
	return _painted_pose.transform * _pose_point(tip, drawing[1], drawing[2])


func _build_animations() -> void:
	var library := AnimationLibrary.new()
	for motion in Motions.CLIPS:
		var clip: Dictionary = Motions.CLIPS[motion]
		var animation := Animation.new()
		animation.length = float(clip["end"]) / Motions.FPS
		animation.loop_mode = Animation.LOOP_LINEAR if motion == &"idle" else Animation.LOOP_NONE
		_add_keys(animation, &"active_motion", [[0, motion]], Animation.UPDATE_DISCRETE)
		_add_keys(animation, &"motion_time", [[0, 0.0], [clip["end"], animation.length]])
		_add_keys(animation, &"drawn_pose", clip["cels"], Animation.UPDATE_DISCRETE)
		_add_keys(animation, &"drawing_offset", clip.get("shift", [[0, Vector2.ZERO]]))
		_add_keys(animation, &"upper_body_offset", clip.get("upper", [[0, Vector2.ZERO]]))
		_add_keys(animation, &"drawing_tilt", clip.get("tilt", [[0, 0.0]]))
		library.add_animation(motion, animation)
	library.add_animation(&"powerup", library.get_animation(&"power"))
	library.add_animation(&"revive", library.get_animation(&"idle"))
	_animator.add_animation_library(&"", library)


func _add_keys(animation: Animation, property: StringName, keys: Array, mode := Animation.UPDATE_CONTINUOUS) -> void:
	var track := animation.add_track(Animation.TYPE_VALUE)
	animation.track_set_path(track, NodePath(".:%s" % property))
	animation.value_track_set_update_mode(track, mode)
	for key in keys:
		animation.track_insert_key(track, float(key[0]) / Motions.FPS, key[1])


func _draw_effects() -> void:
	match active_motion:
		&"hurt":
			var age := (motion_time - 0.045) / 0.54
			if age > 0.0 and age < 1.0:
				for i in range(3):
					var star := Vector2(34, -195) + Vector2(10.0 + 34.0 * age, -20.0 + 21.0 * i).rotated(i * 0.12)
					_draw_star(star, (9.0 - 1.3 * i) * (1.0 - age * 0.65), GOLD * Color(1, 1, 1, 1.0 - age), age + i * 0.4)
		&"block":
			var age := (motion_time - 0.13) / 0.70
			if age > 0.0 and age < 1.0:
				var shield := _painted_pose.transform * (Vector2(52, -172) + upper_body_offset)
				var opacity := smoothstep(0.0, 0.12, age) * (1.0 - smoothstep(0.63, 1.0, age))
				_effects.draw_circle(shield, 40.0, Color(LILAC, opacity * 0.17), true, -1.0, true)
				_effects.draw_arc(shield, 40.0, -1.99, 1.9, 42, Color(LILAC, opacity * 0.9), 3.0, true)
				_effects.draw_arc(shield, 45.0 + 18.0 * age, -1.1, 1.1, 30, Color(ROSE, opacity * 0.72), 2.5, true)
				_draw_star(shield + Vector2(38, -28), 8.0 * opacity, Color(GOLD, opacity), 0.22)
		&"attack":
			var age := (motion_time - 0.28) / 0.51
			if _note_released and age > 0.0 and age < 1.0:
				var note := _note_origin + Vector2(4.0 + 118.0 * age, 10.0 * age)
				var opacity := (1.0 - age) * smoothstep(0.0, 0.13, age)
				_effects.draw_line(note - Vector2(37, 4), note - Vector2(13, 0), Color(ROSE, opacity * 0.7), 4.0, true)
				_effects.draw_arc(note, 13 + 17 * age, -2.8, 2.8, 35, Color(ROSE, opacity), 3.0, true)
				_draw_star(note, 8.5, Color(GOLD, opacity), age * 2.0)
		&"cast":
			var age := (motion_time - 0.19) / 0.84
			if age > 0.0 and age < 1.0:
				var raise := smoothstep(0.19, 0.35, motion_time) * (1.0 - smoothstep(0.82, 0.98, motion_time))
				var hand := _hand_point(&"cast_ready").lerp(_hand_point(&"cast_open"), raise)
				var arc := hand + Vector2(5, 11)
				var opacity := (1.0 - age) * smoothstep(0.0, 0.17, age)
				_effects.draw_arc(arc, 31.0 + 20.0 * age, -2.1, -2.1 + age * 5.15, 38, Color(LILAC, opacity), 3.0, true)
				for i in range(3):
					var star := arc + Vector2.from_angle(-2.1 + age * 5.15 - 0.34 * i) * (32.0 + 20.0 * age)
					_effects.draw_circle(star, 4.4 - 1.0 * i, Color(ROSE, opacity * (1.0 - 0.19 * i)), true, -1.0, true)
				_draw_star(hand, 5.4, Color(GOLD, opacity), age * 2.7)
		&"power":
			var age := (motion_time - 0.41) / 1.03
			if age > 0.0 and age < 1.0:
				var opacity := (1.0 - age) * smoothstep(0.0, 0.17, age)
				for i in range(7):
					var angle := float(i) / 7.0 * TAU + age * 0.90
					var star := drawing_offset + Vector2(cos(angle) * (48 + age * 88), -191 - 64 * age + 38 * sin(angle))
					_draw_star(star, 8.0 - age * 4.0, Color(GOLD.lerp(ROSE, 0.17 * (i % 4)), opacity), i * 0.4 + age)
		&"die":
			_draw_defeat()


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
