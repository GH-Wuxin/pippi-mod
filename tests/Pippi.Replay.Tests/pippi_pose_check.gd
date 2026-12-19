extends SceneTree

# Run with MegaDot --headless --path <project> --script tests/Pippi.Replay.Tests/pippi_pose_check.gd
const Rig := preload("res://Pippi/scenes/creature_visuals/pippi_battle_rig.gd")
const Moves := Rig.Style
const Skills := Rig.SkillPoses.Style
var checks := 0
var failures := 0


func _initialize() -> void:
	call_deferred("run")


func check(ok: bool, label: String) -> void:
	checks += 1
	if not ok:
		print("FAIL ", label)
		failures += 1


func guard(rig: Rig, kind: int, fps: int) -> void:
	var id := rig.begin_skill(kind)
	var pen_attached := true
	var ground_error := 0.0
	var flinch := Rig.Stylus._cel(12, &"block", rig._low_health).surface()
	var clear_face := true
	var highest_drop := 0.0
	for i in fps:
		if i == roundi(0.21 * fps):
			rig.beat_skill(id, Rig.SkillPoses.Cue.GUARD)
			rig.finish_skill(id)
		rig._process(1.0 / fps)
		var body := rig._stylus
		var shoes := body.shoes()
		clear_face = clear_face and body.costume_pose() != flinch
		highest_drop = maxf(highest_drop, (body.transform * body.head_center).y + 222.0)
		ground_error = maxf(ground_error, absf(maxf((body.transform * shoes[0]).y, (body.transform * shoes[1]).y)))
		if i >= 0.19 * fps and i < 0.52 * fps:
			pen_attached = pen_attached and rig.guard_tip(kind).is_equal_approx(body.to_global(body.nib))
			pen_attached = pen_attached and body.nib.distance_to(body.barrel_cap) > 90.0
	check(clear_face, "guard skips closed-eye frame")
	if kind == Skills.DEFEND:
		check(highest_drop < 43.0, "basic guard remains upright")
	check(pen_attached, "guard tracks a single stylus throughout contact")
	check(ground_error < 0.01, "guard keeps contact with the floor")


func motion(rig: Rig, kind: int, fps: int) -> void:
	var id := rig.begin_signature(kind, 0)
	var count := 4 if kind in [2, 4, Moves.FINGER_SWITCH, Moves.RAPID, Moves.REPEAT_SLIDER, Moves.FULL_SCREEN_JUMP] else 1
	rig.time_signature(id, 0.46, 0.35, count)
	var beat := 0
	var peak := Vector2.ZERO
	var finite := true
	var flash_contacts := 0
	var flash_ended := true
	var last_hit := -1.0
	for i in 4 * fps:
		var t := float(i) / fps
		if beat < count and t >= 0.46 + 0.35 * beat:
			for target in [Vector2(600,-120), Vector2(875,-80)]:
				rig.strike_signature(id, target, beat)
			beat += 1
			last_hit = t
			check(rig._signature.hits == beat, "one gesture per wave, style %d" % kind)
			if beat == count:
				rig.finish_signature(id)
		rig._process(1.0 / fps)
		if kind == Moves.FINGER_SWITCH and rig._signature.key_flash() > 0.0:
			flash_ended = flash_ended and beat > 0 and t - last_hit < 0.11
			if rig.striking_key() >= 0 and flash_contacts == beat - 1:
				flash_contacts += 1
		peak = peak.max(rig._footwork.offset.abs())
		finite = finite and rig._stylus.transform.is_finite() and rig.action_hand_position().is_finite()
		if rig._signature.kind == 0 and rig._footwork.offset.is_zero_approx():
			break
	check(finite, "finite body and hand transforms")
	check(beat == count and rig._signature.kind == 0 and rig._footwork.offset.is_zero_approx(), "return home, style %d" % kind)
	if kind == Moves.FINGER_SWITCH:
		check(flash_contacts == count, "each hit lights a finger in contact")
		check(flash_ended, "no finger light during windup or between taps")
	if kind == Moves.JUMP:
		check(peak.x > 120.0 and peak.y > 64.0, "jump reaches the full arc")


func run() -> void:
	for fps in [30, 60, 120]:
		for wounded in [false, true]:
			var rig := Rig.new()
			root.add_child(rig)
			rig.set_process(false)
			rig.set_low_health(wounded)
			rig._cosmetic_rng.seed = 123
			guard(rig, Skills.DEFEND, fps)
			guard(rig, Skills.PEN_DEFENSE, fps)
			for kind in range(1, Moves.COMBO + 1):
				if kind != Moves.OVERAIM: # The projectile owns its own contact clock.
					motion(rig, kind, fps)
			var last := -1
			for i in 9:
				var id := rig.begin_signature(Moves.STRIKE, 0)
				check(last != rig.signature_variant(), "successive strikes differ")
				last = rig.signature_variant()
				rig._process(0.12)
				rig.finish_signature(id)
			rig.free()
	print("POSE checks=", checks, " failures=", failures)
	quit(1 if failures else 0)
