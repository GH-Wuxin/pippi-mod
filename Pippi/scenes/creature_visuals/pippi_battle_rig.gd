extends Node2D

# Keep the packed scenes resident for this rig's lifetime. Otherwise the first
# guard and strike parse their entire effect scripts in the middle of a frame.
# Only resources are loaded here. Live stages still belong to the card command.
const CARD_SCENES := [
	preload("res://Pippi/scenes/vfx/pippi_skill_stage.tscn"),
	preload("res://Pippi/scenes/vfx/pippi_card_stage.tscn"),
	preload("res://Pippi/scenes/vfx/pippi_power_stage.tscn"),
	preload("res://Pippi/scenes/vfx/folio/folio.tscn"),
	preload("res://Pippi/scenes/vfx/pippi_card_trail.tscn"),
]

const Motions = preload("res://Pippi/scenes/creature_visuals/pippi_battle_motions.gd")
const Stylus = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_motions.gd")
const Signature = preload("res://Pippi/scenes/creature_visuals/pippi_signature_poses.gd")
const SkillPoses = preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const SkillMotion = preload("res://Pippi/scenes/creature_visuals/pippi_skill_motion.gd")
const PowerPoses = preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd")
const Wounded = preload("res://Pippi/scenes/creature_visuals/pippi_wounded_motions.gd")
const Footwork = preload("res://Pippi/scenes/creature_visuals/pippi_footwork.gd")
const MotionEntry = preload("res://Pippi/scenes/creature_visuals/pippi_motion_entry.gd")
const PoseFrame = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")
const Paint = preload("res://Pippi/scenes/creature_visuals/pippi_gesture_art.gd")
const TossedStylus = preload("res://Pippi/scenes/creature_visuals/pippi_tossed_stylus.gd")
const TouchTablet = preload("res://Pippi/scenes/creature_visuals/pippi_touch_tablet.gd")
const Hourglass = preload("res://Pippi/scenes/creature_visuals/pippi_hourglass.gd")
const SafetyNet = preload("res://Pippi/scenes/creature_visuals/pippi_safety_net.gd")
const SpunOutDisk = preload("res://Pippi/scenes/creature_visuals/pippi_spun_out_disk.gd")
const RestSliderGuard = preload("res://Pippi/scenes/creature_visuals/pippi_rest_slider_guard.gd")
const ComboClasp = preload("res://Pippi/scenes/creature_visuals/pippi_combo_clasp.gd")
const DoubletapCuff = preload("res://Pippi/scenes/creature_visuals/pippi_doubletap_cuff.gd")
const ArtifactSeal = preload("res://Pippi/scenes/creature_visuals/pippi_artifact_seal.gd")
const PowerWear = preload("res://Pippi/scenes/creature_visuals/pippi_power_wear.gd")
const CollectionFolder = preload("res://Pippi/scenes/creature_visuals/pippi_collection_folder.gd")
const DeckArt = preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const BODY_INK := preload("res://Pippi/scenes/creature_visuals/pippi_body_ink.gdshader")
const NIGHTCORE_HEADPHONES := preload("res://Pippi/images/vfx/power/nightcore_headphones.svg")
const SEATED := preload("res://Pippi/images/creature_visuals/pippi/pippi_rest_site.png")
const WOUNDED_SEATED := preload("res://Pippi/images/creature_visuals/pippi/wounded/seat.png")
const SEATED_FACE := Rect2(340, 141, 483, 457)
const SEATED_FLOOR := Vector2(654, 1458)
const SEATED_SCALE := 0.180
const SEATED_OFFSET := Vector2(25, 0)
const DEFEAT_FLOOR := Vector2(575, 1244)
const ART_SCALE := 0.178
const DEFAULT_PORTRAIT := Rect2(291, 12, 423, 388)
const ROSE := Color("#f99fc3")
const LILAC := Color("#d8c6ff")
const GOLD := Color("#ffdbac")
const TEAR := Color("#a9dff8")
const TUCK_CENTER_Y := -149.0
const Style := Signature.CardMotion.Style
# Distance and apex in local units. The third component is the push-off time.
const ATTACK_STEPS := {
	Signature.Attack.YOMI: Vector3(104, 23, 0.19),
	Signature.Attack.BLACK: Vector3(35, 30, 0.15),
	Signature.Attack.STREAM: Vector3(26, 7, 0.14),
	Style.SIDE_TO_SIDE: Vector3(50, 15, 0.14),
	Style.FULL_SCREEN_JUMP: Vector3(58, 58, 0.12),
	Style.RAPID: Vector3(25, 7, 0.12),
	Style.COMBO: Vector3(34, 9, 0.17),
	Style.ENDING_SPIKE: Vector3(63, 26, 0.16),
}
const SKILL_STEPS := {
	SkillPoses.Style.HIT_300: Vector3(27, 22, 0.15),
	SkillPoses.Style.DISCO: Vector3(19, 13, 0.23),
}
const POWER_STEPS := {
	PowerPoses.Power.FREEDOM_DIVE: Vector3(61, 40, 0.13),
	PowerPoses.Power.GALAXY_COLLAPSE: Vector3(7, 16, 0.24),
}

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

var _painted_pose := Sprite2D.new()
var _stylus := Stylus.new()
var _tossed_stylus := TossedStylus.new()
var _holding_toss_recoil := false
var _cosmetic_rng := RandomNumberGenerator.new()
var _attack_variant := -1
var _summit_landed := false
var _effects := Node2D.new()
var _animator := AnimationPlayer.new()
var _displayed_pose: StringName = &""
var _drawing_origin := Vector2.ZERO
var _sob_time := 0.0
var _low_health := false
var _note_released := false
var _note_origin := Vector2.ZERO
var _signature := Signature.new()
var _signature_id := 0
var _heavy_recoil := false
var _skill := SkillMotion.new()
var _power_card := PowerPoses.new()
var _surface_ink: ShaderMaterial
var _sprite_ink: ShaderMaterial
var _sudden_visible := false
var _hidden_visible := false
var _heart_visible := false
var _score_ink_visible := false
var _fabric_visible := false
var _ending_rest := false
var _combo_guard := 0.0
var _combo_tempo := 0.0
var _skill_id := 0
var _skill_seat := Sprite2D.new()
var _seat_support := Node2D.new()
var _headphones := Sprite2D.new()
var _hourglass := Hourglass.new()
var _net := SafetyNet.new()
var _disk := SpunOutDisk.new()
var _rest_guard := RestSliderGuard.new()
var _combo_clasp := ComboClasp.new()
var _doubletap := DoubletapCuff.new()
var _artifact_seal := ArtifactSeal.new()
var _power_wear := PowerWear.new()
var _collection_folder := CollectionFolder.new()
var _touch_tablet: TouchTablet
var _auto_return := 0.0
var _footwork := Footwork.new()
var _motion_entry := MotionEntry.new()
var _landing_at := Vector2.ZERO
var _landing_age := 1.0
var _hop_landing_age := INF


func _ready() -> void:
	_cosmetic_rng.randomize()
	_painted_pose.name = "PaintedPose"
	_painted_pose.centered = false
	_painted_pose.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	add_child(_painted_pose)
	_stylus.name = "Stylus"
	add_child(_stylus)
	_tossed_stylus.name = &"TossedStylus"
	_tossed_stylus.z_index = 7
	_tossed_stylus.hide()
	add_child(_tossed_stylus)
	_seat_support.name = &"SkillSeatSupport"
	_seat_support.draw.connect(_draw_seat_support)
	_seat_support.hide()
	add_child(_seat_support)
	_skill_seat.name = "SkillSeat"
	_skill_seat.texture = SEATED
	_skill_seat.centered = false
	_skill_seat.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_skill_seat.offset = -SEATED_FLOOR
	_skill_seat.scale = Vector2.ONE * SEATED_SCALE
	_skill_seat.hide()
	add_child(_skill_seat)
	_headphones.name = &"NightcoreHeadphones"
	_headphones.texture = NIGHTCORE_HEADPHONES
	_headphones.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_headphones.scale = Vector2.ONE * 0.55
	_headphones.hide()
	add_child(_headphones)
	_hourglass.name = &"HalfTimeHourglass"
	_hourglass.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_hourglass.hide()
	add_child(_hourglass)
	_net.name = &"NoFailNet"
	_net.z_index = 1
	add_child(_net)
	_disk.name = &"SpunOutDisk"
	_disk.position = Vector2(84.0, -25.0)
	_disk.hide()
	add_child(_disk)
	_rest_guard.name = &"RestSliderGuard"
	_rest_guard.hide()
	add_child(_rest_guard)
	_combo_clasp.name = &"ComboBreakClasp"
	_combo_clasp.hide()
	add_child(_combo_clasp)
	_doubletap.name = &"DoubletapCuff"
	_doubletap.hide()
	add_child(_doubletap)
	_artifact_seal.name = &"AimLockArtifactSeal"
	_artifact_seal.hide()
	add_child(_artifact_seal)
	_power_wear.name = &"PowerWear"
	_power_wear.hide()
	add_child(_power_wear)
	_collection_folder.name = &"HandCollectionFolder"
	_collection_folder.hide()
	add_child(_collection_folder)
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
	if _defer_toss_recoil(motion):
		return
	_footwork.return_home()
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
	if _defer_toss_recoil(motion):
		_animator.stop(true)
		return
	_holding_toss_recoil = false
	if motion == &"block":
		_capture_motion_entry()
	else:
		_motion_entry.clear()
	_stylus.free_hands = false
	_signature.kind = 0
	_skill.kind = 0
	_power_card.kind = 0
	_tossed_stylus.cancel()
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
	if kind == Signature.CardMotion.Style.OVERAIM:
		_motion_entry.clear()
	else:
		_capture_motion_entry()
	_animator.stop(true)
	_skill.kind = 0
	_power_card.kind = 0
	_tossed_stylus.cancel()
	_skill_seat.hide()
	_auto_return = 0.0
	_signature_id += 1
	_hop_landing_age = INF
	if kind == Style.STRIKE:
		phase = _pick_attack_variant()
	_stylus.free_hands = kind in [Style.FINGER_SWITCH, Style.SIDE_TO_SIDE, Style.ENDING_SPIKE, Style.COMBO_X2, Style.OPENER]
	_signature.start(kind, phase)
	_start_footwork(_attack_step(kind, phase))
	_apply_signature()
	if kind == Signature.CardMotion.Style.OVERAIM:
		_tossed_stylus.begin(self)
	return _signature_id


func time_signature(id: int, lead: float, interval: float, count := 1) -> void:
	if id == _signature_id and _signature.kind != 0:
		_signature.schedule(lead, interval, count)


func _attack_step(kind: int, phase: int) -> Vector3:
	if kind == Style.SIDE_TO_SIDE and phase == 1:
		return Vector3.ZERO
	if kind in [Style.STRIKE, Style.HARD_ROCK, Style.JUMP, Style.DAIDAI_GENOME,
			Style.FARM_PP, Style.FINGERLOCK, Style.MAP_BOUNTY]:
		# Move the feet on a single arc. Applying the raw offset to a grounded
		# drawing every frame would slide both shoes through the floor.
		var keys := Signature.CardMotion.keys_for(kind, phase)
		var impact: Vector4 = keys[2]
		if keys[0] == &"hop":
			return Vector3(impact.y * 0.74, -impact.z * 1.92, 0.12)
		return Vector3(impact.y * 0.67, clampf(impact.y * 0.13, 8.0, 18.0), 0.17)
	return ATTACK_STEPS.get(kind, Vector3.ZERO)


func queue_stylus_impact(id: int, point: Vector2, beat: int, stage: Node2D = null) -> bool:
	if _signature.kind != Signature.CardMotion.Style.OVERAIM or (id != 0 and id != _signature_id):
		return false
	if not _tossed_stylus.queue_hit(point, beat, stage):
		return false
	if id != 0:
		_signature.strike(beat)
		_signature.advance(0.0, true)
	return true


func hold_stylus_recoil() -> void:
	_holding_toss_recoil = _tossed_stylus.in_flight()


func _defer_toss_recoil(motion: StringName) -> bool:
	return _holding_toss_recoil and _tossed_stylus.in_flight() and motion in [&"hurt", &"block"]


func release_traveling_stylus(recoil: bool) -> bool:
	_holding_toss_recoil = false
	return _tossed_stylus.resolve(recoil)


func toss_recoil() -> void:
	if _signature.kind == Signature.CardMotion.Style.OVERAIM:
		accent_recoil()


func signature_variant() -> int:
	return _signature.variant


func signature_source_point(style: int) -> Vector2:
	if not _stylus.visible or style != _signature.kind:
		return Vector2.INF
	if style == Signature.CardMotion.Style.AIM_LOCK:
		return _stylus.to_global(_stylus.nib)
	return action_hand_position()


func strike_signature(id: int, world_point: Vector2, beat: int) -> void:
	if _signature.kind == 0 or id != _signature_id:
		return
	if _signature.kind == Signature.CardMotion.Style.OVERAIM:
		queue_stylus_impact(id, world_point, beat)
		return
	if _signature.kind == Signature.CardMotion.Style.TOUCH and is_instance_valid(_touch_tablet):
		_touch_tablet.tap(_signature.variant)
	_signature.strike(beat)
	_signature.advance(0.0)
	_apply_signature()


func finish_signature(id: int) -> void:
	if _signature.kind != 0 and id == _signature_id:
		if _signature.hits == 0 and _signature.kind == Signature.CardMotion.Style.OVERAIM:
			_tossed_stylus.cancel()
		_signature.finish(_holding_signature_prop())


func _holding_signature_prop() -> bool:
	return _tossed_stylus.in_flight() or (_signature.kind == Signature.CardMotion.Style.TOUCH and
		is_instance_valid(_touch_tablet) and _touch_tablet.is_open())


func is_signature_casting() -> bool:
	return _signature.kind != 0 and _signature.released < 0.0


func begin_skill(kind: int) -> int:
	return _start_skill(kind)


func _start_skill(kind: int, return_only := false) -> int:
	var visible_pose := _skill.samples if _skill.kind != 0 else _stylus.shown_pose()
	var visible_layer := _current_painting()
	var visible_angle := visible_layer.rotation_degrees
	_animator.stop(true)
	_motion_entry.clear()
	_signature.kind = 0
	_power_card.kind = 0
	_tossed_stylus.cancel()
	_auto_return = 0.0
	_skill_id += 1
	_stylus.free_hands = false
	_skill.start(kind, visible_pose, Vector2.ZERO, visible_angle, return_only)
	_start_footwork(SKILL_STEPS.get(kind, Vector3.ZERO))
	_apply_skill()
	return _skill_id


func beat_skill(id: int, cue: int) -> void:
	if _skill.kind != 0 and id == _skill_id:
		_skill.beat(cue)


func finish_skill(id: int) -> void:
	if _skill.kind != 0 and id == _skill_id:
		_skill.finish()


func finish_auto() -> void:
	if _skill.kind == SkillPoses.Style.AUTO:
		_skill.return_from_auto()
	else:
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


func paint_body(sudden: Vector4, hidden: Vector2, clock: float, heart := Vector3.ZERO,
		score := Vector4.ZERO, reaction := Vector3.ZERO, galaxy := Vector2.ZERO,
		easy_count := 0, orbit_beat := Vector2.ZERO, burst_stitches := Vector4.ZERO,
		key_threads := Vector4.ZERO, fabric_motion := Vector2.ZERO) -> void:
	var was_painted := _sudden_visible or _hidden_visible or _heart_visible or _score_ink_visible or _fabric_visible
	_sudden_visible = sudden.x > 0.003
	_hidden_visible = hidden.x > 0.003
	_heart_visible = heart.x > 0.003
	_score_ink_visible = score.length_squared() > 0.00001 or reaction.length_squared() > 0.00001 or galaxy.x > 0.003
	_fabric_visible = burst_stitches.x > 0.003 or key_threads.x > 0.003
	var show_ink := _sudden_visible or _hidden_visible or _heart_visible or _score_ink_visible or _fabric_visible
	if not show_ink and not was_painted:
		return
	if _surface_ink == null:
		_surface_ink = ShaderMaterial.new()
		_surface_ink.shader = BODY_INK
		_sprite_ink = ShaderMaterial.new()
		_sprite_ink.shader = BODY_INK
		for material_ink: ShaderMaterial in [_surface_ink, _sprite_ink]:
			material_ink.set_shader_parameter("fittings", DeckArt.FITTINGS)
			material_ink.set_shader_parameter("band_region", _detail_region(&"WristBand"))
			material_ink.set_shader_parameter("stud_region", _detail_region(&"Stud"))
			material_ink.set_shader_parameter("seal_region", _detail_region(&"GoldSeal"))
		_sprite_ink.set_shader_parameter("collar_frame", Vector3(-26, -161, 1))
		_sprite_ink.set_shader_parameter("wrist_frame", Vector4(0, -124, 0.19, 0.98))
	if was_painted != show_ink:
		_stylus.set_body_ink(_surface_ink if show_ink else null)
		_skill_seat.material = _sprite_ink if show_ink else null
		_painted_pose.material = _sprite_ink if show_ink else null
	if show_ink:
		for ink: ShaderMaterial in [_surface_ink, _sprite_ink]:
			ink.set_shader_parameter("presence", sudden.x)
			ink.set_shader_parameter("pressure", sudden.y)
			ink.set_shader_parameter("contact", sudden.z)
			ink.set_shader_parameter("sudden_drain", sudden.w)
			ink.set_shader_parameter("hidden", hidden.x)
			ink.set_shader_parameter("hidden_contact", hidden.y)
			ink.set_shader_parameter("burning_heart", heart)
			ink.set_shader_parameter("score_paint", score)
			ink.set_shader_parameter("score_reaction", reaction)
			ink.set_shader_parameter("galaxy", galaxy)
			ink.set_shader_parameter("easy_count", easy_count)
			ink.set_shader_parameter("orbit_beat", orbit_beat)
			ink.set_shader_parameter("burst_stitches", burst_stitches)
			ink.set_shader_parameter("key_threads", key_threads)
			ink.set_shader_parameter("fabric_motion", fabric_motion)
			ink.set_shader_parameter("clock", fmod(clock, 512.0))
		_surface_ink.set_shader_parameter("grip", _stylus.hand_position)
		if (_sudden_visible or _heart_visible or _score_ink_visible or _fabric_visible) and _stylus.visible:
			var belt := _stylus.waist_position()
			var sternum := _stylus.head_center.lerp(belt, 0.47)
			_surface_ink.set_shader_parameter("chest", sternum + Vector2(6.0, 0.0))
			_surface_ink.set_shader_parameter("waist", belt)
		_sprite_ink.set_shader_parameter("body_scale", _skill_seat.scale.x if _skill_seat.visible else _painted_pose.scale.x)


func _detail_region(key: StringName) -> Vector4:
	var rect: Rect2 = DeckArt.DETAILS[key]
	var size := DeckArt.FITTINGS.get_size()
	return Vector4(rect.position.x / size.x, rect.position.y / size.y, rect.size.x / size.x, rect.size.y / size.y)


func sudden_hem_position() -> Vector2:
	if _stylus.visible:
		return _stylus.to_global(_stylus.waist_position() + Vector2(0, 30))
	return to_global(Vector2(0, -61))


func set_nightcore_headphones(presence: float, beat: float) -> void:
	_headphones.visible = presence > 0.004 and (_stylus.visible or _skill_seat.visible)
	if not _headphones.visible:
		return
	var portrait: Node2D = _skill_seat if _skill_seat.visible else _stylus
	var center := SEATED_FACE.get_center() - SEATED_FLOOR if _skill_seat.visible else _stylus.head_center
	_headphones.rotation = portrait.rotation
	_headphones.position = to_local(portrait.to_global(center)) + Vector2(-5.0, -18.0).rotated(_headphones.rotation)
	var opacity := presence
	if _hidden_visible:
		opacity *= 1.0 - 0.43 * float(_surface_ink.get_shader_parameter("hidden"))
	_headphones.modulate = Color(1.0 + beat * 0.19, 1.0 + beat * 0.10, 1.0 + beat * 0.28, opacity)


func set_half_time_glass(presence: float, fill: float, beat: float, clock: float) -> void:
	_hourglass.visible = presence > 0.003 and (_stylus.visible or _skill_seat.visible)
	if not _hourglass.visible:
		return
	var waist := Vector2(-4, -88)
	if _stylus.visible:
		waist = to_local(_stylus.to_global(_stylus.waist_position()))
	var clip := waist + Vector2(-18.0, 8.0)
	var fastener := 1.0
	if _power_card.kind == PowerPoses.Power.HALF_TIME and _stylus.visible:
		fastener = smoothstep(0.32, 0.64, _power_card._time)
		var hand := to_local(action_hand_position()) + Vector2(9, -17)
		clip = hand.lerp(clip, fastener)
	_hourglass.position = clip
	_hourglass.scale = Vector2.ONE * lerpf(0.87, 0.58, fastener)
	_hourglass.modulate.a = presence * (0.55 if _hidden_visible else 1.0)
	_hourglass.set_sand(fill, beat, clock)


func set_no_fail_net(protected: bool) -> void:
	_net.set_protection(protected)


func catch_no_fail() -> void:
	_net.pull_taut()
	recover_skill()


func set_ending_spike_rest(waiting: bool) -> void:
	_ending_rest = waiting


func set_spun_out_disk(presence: float, pulse: float, delta: float) -> void:
	_disk.light(presence, pulse, delta)


func spun_out_origin() -> Vector2:
	return _disk.to_global(Vector2(0, -6))


func set_rest_guard(presence: float, impact: float, clock: float, remaining := 0) -> void:
	var grip := to_local(action_hand_position()) if _stylus.visible else Vector2(12, -105)
	_rest_guard.position = grip + Vector2(7, 6)
	_rest_guard.rotation = -0.39 + (_stylus.rotation * 0.5 if _stylus.visible else 0.0)
	_rest_guard.hold(presence, impact, clock, remaining)


func set_combo_clasp(presence: float, split: float) -> void:
	var latch := Vector2(-42, -143)
	if _stylus.visible:
		var clasp := _stylus.collar_position() + Vector2(-17, 18)
		if _power_wear._parts.has(PowerPoses.Power.SUPPORTER):
			clasp += Vector2(16, 3)
		latch = to_local(_stylus.to_global(clasp))
	_combo_clasp.position = latch
	_combo_clasp.hold(presence, split)


func flash_combo_guard() -> void:
	_combo_guard = 0.34


func flash_combo_tempo() -> void:
	_combo_tempo = 0.28


func set_doubletap_ready(enabled: bool) -> void:
	_doubletap.hold(enabled)


func reserve_doubletap() -> void:
	_doubletap.reserve()


func release_doubletap() -> void:
	_doubletap.fire()


func finish_doubletap_series() -> void:
	_doubletap.finish_series()


func show_artifact_seal(charges: int, added: bool, spent: bool, from_lock := false) -> void:
	_artifact_seal.apply(charges, added, spent, from_lock)

func update_power_wear(kind: int, count: int, state: int, reaction: float, delta: float) -> void:
	_power_wear.update_piece(kind, count, state, reaction, delta)


func set_skill_wear(kind: int, amount: int, reacted: bool) -> void:
	_power_wear.set_skill_piece(kind, amount, reacted)

func clear_power_wear() -> void:
	_power_wear._parts.clear()
	_power_wear.show_mod_choices(0)

func show_mod_choices(count: int) -> void:
	_power_wear.show_mod_choices(count)


func power_feedback_point(kind: int) -> Vector2:
	var p := Vector2(13, -132)
	if not _stylus.visible:
		if _skill_seat.visible and kind == PowerPoses.Power.KEY_SEQUENCE:
			p = _skill_seat.position + Vector2(-29, -93)
		return get_global_transform_with_canvas() * p
	var waist := _stylus.waist_position()
	var chest := _stylus.head_center.lerp(waist, 0.53)
	match kind:
		PowerPoses.Power.FREEDOM_DIVE, PowerPoses.Power.SLASH_ALT:
			var feet := _stylus.shoes()
			p = feet[0].lerp(feet[1], 0.5)
		PowerPoses.Power.AI_NO_SUKIMA:
			p = _stylus.collar_position().lerp(waist, 0.73) + Vector2(-15, 21)
		PowerPoses.Power.GALAXY_COLLAPSE:
			p = waist + Vector2(12, 35)
		PowerPoses.Power.KEY_SEQUENCE:
			p = waist + Vector2(-3, 25)
		PowerPoses.Power.BURST:
			p = _stylus.wrist_frame().origin
		PowerPoses.Power.PERFECT, PowerPoses.Power.SUPPORTER:
			p = _stylus.collar_position()
		PowerPoses.Power.BURNING_HEART, PowerPoses.Power.NUMBER_ONE, PowerPoses.Power.EASY:
			p = chest
		PowerPoses.Power.COMBO_BREAK, PowerPoses.Power.SEE_YOU_NEXT_TIME:
			p = chest + Vector2(-27, 8)
		_:
			p = _stylus.hand_position.lerp(waist, 0.20)
	return _stylus.get_global_transform_with_canvas() * p

func set_collection_folder(count: int) -> void:
	_collection_folder.hold(count)


func open_collection_folder() -> void:
	_collection_folder.resolve()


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
	_capture_motion_entry()
	_animator.stop(true)
	_skill.kind = 0
	_signature.kind = 0
	_tossed_stylus.cancel()
	_auto_return = 0.0
	_stylus.free_hands = false
	_power_card.acquire(kind, rescue)
	_start_footwork(Vector3.ZERO if rescue else POWER_STEPS.get(kind, Vector3.ZERO))
	_apply_pose(_power_card)


func _capture_motion_entry() -> void:
	if _stylus.visible:
		_motion_entry.start(_stylus.shown_pose(), _stylus.rotation_degrees)
	elif _skill_seat.visible:
		var rise: Array[Array] = [[&"power", 6.0, 1.0, false, false]]
		_motion_entry.start(rise, _skill_seat.rotation_degrees)
	else:
		_motion_entry.clear()


func _current_painting() -> Node2D:
	if _skill_seat.visible:
		return _skill_seat
	return _painted_pose if _painted_pose.visible else _stylus


func _start_footwork(step: Vector3) -> void:
	if step.y > 0.0:
		_footwork.schedule(step)
	else:
		_footwork.return_home()


func _place_stylus(lean: float) -> void:
	var airborne := _footwork.airborne()
	var rotation_limit := 8.5 if airborne else 5.5
	if _stylus._skill_cel != null and _stylus._skill_cel.fixed_contacts and not _stylus.free_hands:
		lean = 0.0
	_stylus.rotation_degrees = clampf(lean, -rotation_limit, rotation_limit)
	var planted := PoseFrame.stance_origin(_stylus.shoes(), Vector2.ZERO, _stylus.rotation)
	var origin := planted + _footwork.offset
	if airborne and not _footwork.returning() and _stylus.costume_pose().texture == Stylus.Art.SHEETS[
			&"wounded_hop" if _low_health else &"hop"][0]:
		# Tucking raises the shoes, never pull the torso backwards against its launch.
		var center := _stylus.waist_position().lerp(_stylus.head_center, 0.32)
		center = center.rotated(_stylus.rotation) + planted
		var t := _footwork.progress()
		var tuck := smoothstep(0.0, 0.30, t) * (1.0 - smoothstep(0.70, 1.0, t))
		origin.y += minf(0.0, TUCK_CENTER_Y - center.y) * tuck
	_stylus.position = origin


func ground_shadow_position() -> Vector2:
	return to_global(Vector2(_footwork.offset.x, 0))


func ground_shadow_lift() -> float:
	return -_footwork.offset.y


func pedal_anchor() -> Vector2:
	var cel: PoseFrame = Paint.layer(&"pedal", _low_health)[0]
	var shoes := cel.shoes()
	var anchored := PoseFrame.stance_origin(shoes, Vector2.ZERO, 0.0) + shoes[1]
	return to_global(anchored)


func pedal_sole() -> Vector2:
	if _skill.kind != SkillPoses.Style.AUTO or not _stylus.visible or _footwork.airborne():
		return Vector2.INF
	if _stylus._skill_cel != Paint.layer(&"pedal", _low_health)[0]:
		return Vector2.INF
	return _stylus.to_global(_stylus.shoes()[1])


func striking_key(skill_style := 0) -> int:
	if skill_style > 0 and _skill.kind != skill_style:
		return -1
	if not _stylus.visible or _stylus._skill_cel == null or _footwork.airborne():
		return -1
	if _stylus._skill_cel == Paint.layer(&"key_left", _low_health)[0]:
		return 0
	if _stylus._skill_cel == Paint.layer(&"key_right", _low_health)[0]:
		return 1
	return -1


func power_key_contact() -> int:
	return striking_key() if _power_card.kind == PowerPoses.Power.KEY_SEQUENCE else -1


func is_guarding() -> bool:
	return _skill.kind in [SkillPoses.Style.DEFEND, SkillPoses.Style.PEN_DEFENSE] or _animator.current_animation == &"block"


func guard_tip(style: int) -> Vector2:
	if _skill.kind != style or not _stylus.visible:
		return Vector2.INF
	return _stylus.to_global(_stylus.nib)


func skill_hand(style: int) -> Vector2:
	return action_hand_position() if _skill.kind == style and _stylus.visible else Vector2.INF


func open_touch_tablet(total: int) -> Node2D:
	if is_instance_valid(_touch_tablet):
		_touch_tablet.hide()
		_touch_tablet.queue_free()
	_touch_tablet = TouchTablet.new()
	_touch_tablet.name = &"TouchDeviceTablet"
	_touch_tablet.z_index = 1
	add_child(_touch_tablet)
	_touch_tablet.open(self, total)
	return _touch_tablet


func tablet_pad(beat: int) -> Vector2:
	var clip := &"key_left" if beat % 2 == 0 else &"key_right"
	var layer := Paint.layer(clip, _low_health)
	var cel: PoseFrame = layer[0]
	var floor_point := Vector2(_footwork.grounded.x, 0.0)
	return PoseFrame.stance_origin(cel.shoes(), floor_point, 0.0) + layer[1]


func hand_speed_pads() -> PackedVector2Array:
	var pads := PackedVector2Array()
	for clip in [&"key_left", &"key_right"]:
		var layer := Paint.layer(clip, _low_health)
		var cel: PoseFrame = layer[0]
		var home := PoseFrame.stance_origin(cel.shoes(), Vector2(_footwork.grounded.x, 0.0), 0.0)
		var side := -1.0 if clip == &"key_left" else 1.0
		pads.append(to_global(home + layer[1] + Vector2(14.0 * side, 3.7)))
	return pads


func _apply_skill() -> void:
	_painted_pose.hide()
	var seated := 0.0
	for sample in _skill.samples:
		if sample[0] == &"seat":
			seated += float(sample[2])
	seated = clampf(seated, 0.0, 1.0)
	_skill_seat.visible = seated >= 0.5
	_skill_seat.position = _footwork.offset + SEATED_OFFSET
	_skill_seat.rotation_degrees = clampf(_skill.lean, -1.5, 1.5)
	_skill_seat.texture = WOUNDED_SEATED if _low_health else SEATED
	_stylus.visible = not _skill_seat.visible
	if _stylus.visible:
		var seat_head := (SEATED_FACE.get_center() - SEATED_FLOOR) * SEATED_SCALE + SEATED_OFFSET
		_stylus.display_skill(_skill.samples, _low_health, seated, seat_head)
		_place_stylus(_skill.lean + clampf(_skill.shift.x * 0.065, -1.6, 1.6))


func _apply_pose(motion: SkillPoses) -> void:
	_painted_pose.hide()
	var seated: bool = motion.clip == &"seat"
	_skill_seat.visible = seated
	_stylus.visible = not seated
	_skill_seat.modulate.a = 1.0
	_stylus.modulate.a = 1.0
	if seated:
		_skill_seat.position = _footwork.offset + SEATED_OFFSET
		_skill_seat.rotation_degrees = clampf(motion.lean, -1.5, 1.5)
		_skill_seat.texture = WOUNDED_SEATED if _low_health else SEATED
	else:
		_draw_entering_motion(motion.clip, motion.frame, motion.carry_pen, motion.transition)
		_place_stylus(_motion_entry.lean_to(motion.lean + clampf(motion.shift.x * 0.065, -1.6, 1.6)))


func _draw_entering_motion(clip: StringName, frame: float, carry: bool, transition: Array) -> void:
	var entry := _motion_entry.blend(clip, frame, carry, transition)
	if entry.is_empty():
		_stylus.display(frame, clip, _low_health, carry, transition)
	else:
		_stylus.display_skill(entry, _low_health)


func accent_recoil() -> void:
	_heavy_recoil = true
	if _animator.current_animation != &"hurt":
		play_motion(&"hurt")
	else:
		_apply_drawing()
	_footwork.schedule(Vector3(-27, 8, 0.02))
	_footwork.return_home(true)


func _apply_signature() -> void:
	var recover: float = _signature.recovery_blend()
	var clip: StringName = _signature.clip
	var end := Stylus.ATTACK_FRAMES
	match clip:
		&"power":
			end = Stylus.POWER_FRAMES
		&"cast":
			end = Stylus.CAST_FRAMES
		&"block":
			end = Stylus.BLOCK_FRAMES
	_stylus.show()
	_skill_seat.hide()
	_painted_pose.hide()
	if clip == &"tap" and _signature.frame < 15.0:
		end = 0
	var frame := lerpf(_signature.frame, float(end), recover)
	var transition: Array = _signature.transition
	if _signature.kind == Signature.CardMotion.Style.OVERAIM:
		if recover < 0.64 and (_tossed_stylus.visible or _signature.age == 0.0):
			_apply_toss_pose()
			return
		_tossed_stylus.cancel()
		if recover >= 0.64:
			clip = &"idle"
			frame = 0.0
			transition = []
	if clip == &"hop":
		if _footwork.airborne() and not _footwork.returning():
			frame = lerpf(7.0, 31.0, _footwork.progress())
			transition = []
		elif _hop_landing_age < 0.22:
			var settle := smoothstep(0.0, 0.22, _hop_landing_age)
			frame = lerpf(31.0, frame, settle)
			transition = []
		elif _signature.age <= 0.12:
			frame = 7.0 * smoothstep(0.0, 0.12, _signature.age)
		elif frame >= 10.0 and frame < 24.0:
			frame = 31.0 if _signature.hits > 0 else 7.0
	if recover > 0.42 and clip != &"idle" and _signature.kind != Style.OVERAIM:
		var rest := smoothstep(0.42, 1.0, recover)
		var standby := &"gather" if _ending_rest else &"idle"
		if rest < 0.5:
			transition = [standby, 0.0, rest]
		else:
			transition = [clip, frame, 1.0 - rest]
			clip = standby
			frame = 0.0
	var carry := _signature.kind not in [Signature.CardMotion.Style.FULL_SCREEN_JUMP, Signature.CardMotion.Style.COMBO_X2,
		Signature.CardMotion.Style.SIDE_TO_SIDE, Signature.CardMotion.Style.FINGER_SWITCH]
	_draw_entering_motion(clip, frame, carry, transition)
	var weight_shift := clampf(_signature.shift.x * 0.046, -1.7, 1.7)
	_place_stylus(_motion_entry.lean_to((_signature.lean + weight_shift) * (1.0 - recover)))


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
	_stylus.modulate.a = 1.0
	_skill_seat.hide()
	var frame := motion_time * Motions.FPS
	var pose := Wounded.pose_for(active_motion, floori(frame + 0.001)) if _low_health and active_motion == &"die" else drawn_pose
	var attacking := active_motion == &"attack"
	var holding_pen := active_motion != &"die" or pose in [&"ready", &"hit", &"low_health"]
	_stylus.visible = holding_pen
	_painted_pose.visible = not holding_pen
	if holding_pen:
		var variant := maxi(0, _attack_variant)
		var clip: StringName = Stylus.VARIANTS[variant] if attacking else active_motion
		if _ending_rest and clip == &"idle":
			clip = &"gather"
			frame = 0.0
		if active_motion == &"die":
			clip = &"hurt" if pose == &"hit" else &"idle"
		var recoil := _heavy_recoil and clip == &"hurt"
		var lean := 0.0
		if recoil:
			var slip := smoothstep(0.0, 12.0, frame) * (1.0 - smoothstep(20.0, 49.0, frame))
			lean = -4.0 * slip
		if clip == &"block":
			var brace := smoothstep(0.0, 14.0, frame) * (1.0 - smoothstep(22.0, 52.0, frame))
			_draw_entering_motion(&"guard", frame, true, [])
			lean = _motion_entry.lean_to(-3.5 * brace)
		else:
			_stylus.display(frame, clip, _low_health)
		_place_stylus(lean)
		if attacking and frame + 0.001 >= Stylus.CONTACT_FRAME:
			if not _note_released:
				_note_origin = Stylus.contact_point(variant, _low_health)
				_note_released = true
		else:
			_note_released = false
		_effects.queue_redraw()
		return
	_note_released = false
	_apply_defeat_pose(pose)


func _process(delta: float) -> void:
	# Advance the original pose clips and footwork together. Worn powers and
	# ambient effects keep their own clock after the card motion finishes.
	var real_delta := delta
	if _signature.kind != 0 or _skill.kind != 0 or _power_card.kind != 0:
		delta *= float(get_meta("pippi_motion_rate", 1.0))
	_combo_guard = maxf(0.0, _combo_guard - delta)
	_combo_tempo = maxf(0.0, _combo_tempo - delta)
	_motion_entry.advance(delta)
	var prior_position := _footwork.offset
	_footwork.advance(delta)
	_landing_age += delta
	_hop_landing_age += delta
	if _footwork.landed:
		_landing_at = _footwork.grounded
		_landing_age = _footwork.landing_elapsed
		if not _footwork.landing_returning:
			_hop_landing_age = _footwork.landing_elapsed
	if _power_card.kind != 0:
		if _power_card.advance(delta):
			_apply_pose(_power_card)
		else:
			_power_card.kind = 0
			play_motion(&"idle")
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
			_start_skill(SkillPoses.Style.AUTO, true)
	if _signature.kind != 0:
		if _signature.advance(delta, _holding_signature_prop()):
			if _signature.released >= 0.0 and _signature.released <= delta:
				_footwork.return_home()
			_apply_signature()
		else:
			_signature.kind = 0
			play_motion(&"idle")
	elif _skill.kind == 0 and _power_card.kind == 0 and prior_position != _footwork.offset:
		_apply_drawing()
	delta = real_delta
	if drawn_pose == &"defeat" and _painted_pose.visible:
		_sob_time += delta
		var beat := fmod(_sob_time, 1.16)
		var sob := exp(-pow((beat - 0.28) / 0.13, 2.0))
		sob += 0.60 * exp(-pow((beat - 0.51) / 0.105, 2.0))
		_painted_pose.rotation_degrees = drawing_tilt + sin(_sob_time * 18.0) * sob * 0.75
		var shift := Vector2(sin(_sob_time * 19.0) * sob * 1.4, -sob * 1.8)
		_painted_pose.position = drawing_offset + shift + _footwork.offset
	if _stylus.visible:
		var head := to_local(_stylus.to_global(_stylus.head_center))
		_net.track(head, _footwork.offset, delta)
	else:
		var head := to_local(_skill_seat.to_global(SEATED_FACE.get_center() - SEATED_FLOOR))
		_net.track(head, _footwork.offset, delta)
	_update_doubletap_cuff(delta)
	_update_artifact_seal(delta)
	_locate_power_wear(delta)
	_seat_support.visible = _skill.kind in [SkillPoses.Style.CAMP_OVERTIME, SkillPoses.Style.CINEMA] and _skill_seat.visible
	if _seat_support.visible:
		_seat_support.position = _skill_seat.position + Vector2(-48, -74)
		_seat_support.queue_redraw()
	var folder_anchor := Vector2(36, -97) + _footwork.offset
	if _stylus.visible:
		folder_anchor = to_local(_stylus.to_global(_stylus.waist_position() + Vector2(42, 13)))
	var folder_tilt := _stylus.rotation if _stylus.visible else _skill_seat.rotation
	_collection_folder.follow(folder_anchor, folder_tilt - 0.18, delta)
	if drawn_pose == &"defeat":
		_collection_folder.hide()
	_effects.queue_redraw()


func _update_doubletap_cuff(delta: float) -> void:
	var wrist := Vector2(32, -116) + _footwork.offset
	var angle := 0.0
	if _stylus.visible:
		var grip: Vector2 = _stylus.hand_position
		var forearm := (grip - _stylus.waist_position()).normalized()
		wrist = to_local(_stylus.to_global(grip - forearm * 12.0 + Vector2(0, 2)))
		angle = clampf(forearm.angle(), -0.86, 0.71) + _stylus.rotation
	_doubletap.follow(wrist, angle, delta, drawn_pose != &"defeat")


func _update_artifact_seal(delta: float) -> void:
	var pin := Vector2(22, -153) + _footwork.offset
	var angle := 0.0
	if _stylus.visible:
		var collar := _stylus.head_center.lerp(_stylus.waist_position(), 0.51)
		pin = to_local(_stylus.to_global(collar + Vector2(18, 5)))
		angle = _stylus.rotation
	_artifact_seal.follow(pin, angle, delta, drawn_pose != &"defeat")


func _locate_power_wear(delta: float) -> void:
	_power_wear.advance_skill_pieces(delta)
	_power_wear.show_pieces(_power_wear.has_pieces() and drawn_pose != &"defeat")
	if not _power_wear.visible:
		return
	if not _stylus.visible:
		# The seated figure has its own origin and shirt and shoe registration.
		var weight := _skill_seat.position
		_power_wear.locate(PackedVector2Array([
			weight + Vector2(0, -124), weight + Vector2(-26, -161), weight + Vector2(-45, -142),
			weight + Vector2(-32, -117), weight + Vector2(-29, -93),
			weight + Vector2(-25, -6), weight + Vector2(26, -7),
			weight + Vector2(-13, -196),
		]), _skill_seat.rotation, delta, 1.38 + _skill_seat.rotation, true)
		return
	var waist: Vector2 = _stylus.waist_position()
	var wrist := _stylus.wrist_frame().origin
	var collar := _stylus.collar_position()
	var belt := collar.lerp(waist, 0.73)
	var shoes := _stylus.shoes()
	var mounts := PackedVector2Array([
		wrist, collar, collar + Vector2(-21, 17), belt,
		belt + Vector2(0, 28), shoes[0], shoes[1], _stylus.head_center,
	])
	for i in range(mounts.size()):
		mounts[i] = to_local(_stylus.to_global(mounts[i]))
	_power_wear.locate(mounts, _stylus.rotation, delta, _stylus.wrist_frame().get_rotation() + _stylus.rotation,
		_stylus.costume_pose().collar_exposed)


func _apply_defeat_pose(pose: StringName) -> void:
	if pose != _displayed_pose:
		_displayed_pose = pose
		_sob_time = 0.0
		var drawing := _drawing_for(pose)
		_drawing_origin = drawing[1]
		_painted_pose.texture = drawing[0]
		_painted_pose.offset = -_drawing_origin
		_painted_pose.scale = Vector2.ONE * float(drawing[2])
	_painted_pose.position = drawing_offset + _footwork.offset
	_painted_pose.rotation_degrees = drawing_tilt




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
	if _stylus.visible:
		return _stylus.portrait_material()
	return null if _skill_seat.visible or _painted_pose.material == _sprite_ink else _painted_pose.material


func action_hand_position() -> Vector2:
	return _stylus.to_global(_stylus.hand_position)


func _apply_toss_pose() -> void:
	var pose := _tossed_stylus.posture()
	_stylus.display(0.0, pose[0], _low_health, false, pose[1])
	_place_stylus(0.0)


func toss_released() -> Vector2:
	_apply_toss_pose()
	return action_hand_position()


func toss_has_stable_footing() -> bool:
	return not _footwork.airborne() and absf(_footwork.grounded.x) < 0.01


func toss_catch_position() -> Vector2:
	var layer := Paint.layer(&"catch", _low_health)
	var cel: PoseFrame = layer[0]
	var hand: Vector2 = layer[1]
	return to_global(PoseFrame.stance_origin(cel.shoes(), _footwork.offset, 0.0) + hand)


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
	if _landing_age < 0.18:
		var t := _landing_age / 0.18
		DeckArt.stamp(_effects, &"DustLick", _landing_at + Vector2(0, -7),
			Vector2(77.0 + 51.0 * t, 22.0 + 12.0 * t), 0.0, 0.62 * sin(PI * t))
	var flash := _signature.key_flash()
	if flash > 0.0 and striking_key() >= 0:
		var contact := to_local(action_hand_position())
		_effects.draw_circle(contact, 9.0 - 4.0 * flash, Color(GOLD, 0.23 * flash), true, -1.0, true)
		_effects.draw_circle(contact, 2.6 * flash, Color(Color.WHITE, 0.92 * flash), true, -1.0, true)
	if _combo_guard > 0.0 and _stylus.visible:
		_draw_combo_guard()
	if _combo_tempo > 0.0 and _stylus.visible and _signature.kind != Style.FINGER_SWITCH:
		var t := 1.0 - _combo_tempo / 0.28
		var at := to_local(action_hand_position())
		var angle := -1.9 + 1.3 * t
		_effects.draw_arc(at, 6.0 + 13.0 * t, angle, angle + PI * (1.0 - t),
			16, Color(GOLD, 0.76 * sin(PI * t)), 1.8, true)
	if _signature.kind != 0 or _skill.kind != 0 or _power_card.kind != 0:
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


func _draw_seat_support() -> void:
	if _skill.kind == SkillPoses.Style.CINEMA:
		DeckArt.stamp(_seat_support, &"CinemaSeat", Vector2(17, -13), Vector2(179, 210), 0.0, 1.0)
	else:
		DeckArt.stamp(_seat_support, &"CampLog", Vector2(17, 19), Vector2(157, 110), 0.0, 1.0)


func _draw_combo_guard() -> void:
	var time := 1.0 - _combo_guard / 0.34
	var glow := smoothstep(0.0, 0.17, time) * (1.0 - smoothstep(0.31, 1.0, time))
	var grip := to_local(action_hand_position()) + Vector2(15, 11)
	var guard := PackedVector2Array([grip + Vector2(-18, -9), grip + Vector2(4, -17),
		grip + Vector2(25, -6), grip + Vector2(13, 11), grip + Vector2(-6, 15)])
	_effects.draw_colored_polygon(guard, Color(TEAR, glow * 0.14))
	_effects.draw_polyline(guard.slice(1, 5), Color(TEAR.lightened(0.26), glow * 0.79), 2.0, true)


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
	if drawn_pose != &"defeat" or not _painted_pose.visible:
		return
	var eye_points := [Vector2(653, 502), Vector2(865, 481)]
	if _displayed_pose == &"wounded_die_3":
		eye_points = [Vector2(196, 214), Vector2(269, 210)]
	for eye in range(eye_points.size()):
		var at_eye: Vector2 = eye_points[eye] - _drawing_origin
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
