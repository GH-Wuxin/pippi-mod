extends "res://Pippi/scenes/monsters/series_actor.gd"

signal sound(cue: String)
signal stop_wheel

const Cels := preload("res://Pippi/scenes/act4/ppy_cels.gd")
const Stance := preload("res://Pippi/scenes/act4/ppy_stance.gd")
const Moves := preload("res://Pippi/scenes/act4/ppy_choreography.gd")
const Effects := preload("res://Pippi/scenes/act4/ppy_score_adapter.gd")
# All gestures use one sound route. The wheel bed has a separate release.
const SEAL := {
	"buff":"edit_snap", "timing":"tape_mark", "drain_energy":"tape_mark",
	"clear":"edit_clear", "transfer":"rank_transfer", "cards":"tape_feed",
	"unban":"rank_unban", "shell":"shell_cast", "spin":"wheel_clutch",
	"spin_bonus":"wheel_bonus", "boost":"rank_post", "empty":"tape_empty",
}
const LIFT := {
	"buff":"edit_drag", "drive":"edit_swipe", "drop":"tape_suck",
	"replay":"tape_rewind", "spin":"wheel_rev", "orbit":"wheel_sweep",
	"collapse":"rank_swell", "unban":"rank_register", "transfer":"rank_lift"
}
var _wheel_run := false
var _wheel_fast := false
var _wheel_side := false
var _wheel_wait := 0.0
var _last_detail := -10.0
var _last_pebble := -10.0
var _last_award := -10.0
var _last_note := -10.0
var _last_ext := -10.0

func _stop_wheel() -> void:
	if _wheel_run:
		_wheel_run = false
		stop_wheel.emit()

func _ribbon(fast: bool) -> void:
	_stop_wheel()
	_wheel_run = true
	_wheel_fast = fast
	_wheel_side = false
	_wheel_wait = 0.0
	_bed(0.0)

func _bed(delta: float) -> void:
	if not _wheel_run:
		return
	_wheel_wait -= delta
	if _wheel_wait > .0001:
		return
	# Crossfade non-attacking portions of the recorded guiro. Only a
	# spin_tick signal can play a pitched scoring notch.
	if _wheel_fast:
		sound.emit("wheel_fast_r" if _wheel_side else "wheel_fast_l")
		_wheel_wait = .30
	else:
		sound.emit("wheel_soft_r" if _wheel_side else "wheel_soft_l")
		_wheel_wait = .40
	_wheel_side = not _wheel_side

# In these four poses the fingers pass in front of the keys. Use the same
# atlas pixels and the body's own transform, so the raised draw order cannot
# displace the hands. Only the hand against the dark jacket needs a contour.
const KEY_FINGERS := {
	"keys1": [
		[Vector2(154,218), Vector2(225,218), Vector2(225,251), Vector2(154,251)],
		[Vector2(258,223), Vector2(321,223), Vector2(321,236), Vector2(306,243),
			Vector2(293,254), Vector2(283,254), Vector2(284,248), Vector2(290,240),
			Vector2(276,252), Vector2(270,252), Vector2(271,248), Vector2(263,249),
			Vector2(263,244), Vector2(257,244)],
	],
	"keys3": [
		[Vector2(1120,218), Vector2(1192,218), Vector2(1192,259), Vector2(1120,259)],
	],
	"keys5": [
		[Vector2(769,739), Vector2(827,739), Vector2(827,753), Vector2(813,756),
			Vector2(808,768), Vector2(801,768), Vector2(803,751), Vector2(797,765),
			Vector2(792,770), Vector2(786,769), Vector2(787,760), Vector2(791,751),
			Vector2(779,767), Vector2(771,767), Vector2(773,759), Vector2(778,752),
			Vector2(767,762), Vector2(760,761), Vector2(762,754)],
	],
	"keys6": [
		[Vector2(1123,736), Vector2(1206,736), Vector2(1206,776), Vector2(1123,776)],
		[Vector2(1236,757), Vector2(1251,747), Vector2(1309,747), Vector2(1309,759),
			Vector2(1295,770), Vector2(1290,784), Vector2(1283,785), Vector2(1283,778),
			Vector2(1285,768), Vector2(1275,784), Vector2(1267,786), Vector2(1265,781),
			Vector2(1271,765), Vector2(1258,784), Vector2(1249,784), Vector2(1250,779),
			Vector2(1256,766), Vector2(1244,780), Vector2(1235,779)],
	],
}

var _hand_layer := Node2D.new()
var _fingers: Array[Polygon2D] = []
var _body: Sprite2D
var _stance := Stance.new()
var _step_length := 0.0
var _fx := Effects.new()
var _phase := 0
var _light := false
var _mechanic := ""
var _rig_stream := false
var _low := false
var _generation := 0
var _move := ""
var _pose := ""
var _lead := false
var _attack := false
var _grounded := false
var _contacts := 0
var _beats := 0
var _sequence: Array = []
var _next := 0
var _left := 0.0
var _settle_pending := false
var _clock := 0.0
var _x := 0.0
var _tilt := 0.0
var _impulse := 0.0
var _last_cast := -10.0
var _last_hurt := -10.0
var _carry := 0.0
var _lean := 0.0
var _run_time := 0.0
var _run_distance := 0.0


func setup(body: Sprite2D, phase: int, low: bool, light := false) -> void:
	_body = body
	_light = light
	_stance.setup(body)
	_phase = phase
	_low = low
	add_child(_fx)
	_fx.mount(_body, _hand_layer)
	_idle()


func _pick(name: String, x := 0.0, angle := 0.0, resting := false) -> void:
	_x = x
	_tilt = angle
	if name == _pose:
		_stance.select_pose(name, resting)
		return
	var old_head := Vector2.ZERO
	if Cels.HEAD.has(_pose):
		old_head = _body.transform.basis_xform(Cels.HEAD[_pose])
	var leaving_pivot := _pose == "pivot"
	_pose = name
	Cels.show_pose(_body, name)
	_stance.select_pose(name,resting)
	_layer_fingers(name)
	if name == "pivot":
		_carry = 0
		_run_time = 0
		var canvas := get_global_transform_with_canvas()
		_run_distance = maxf(350, (get_viewport_rect().end.x - canvas.origin.x) / maxf(.01, canvas.x.length()) + 180)
	elif leaving_pivot and name == "run_1":
		sound.emit("run")
	if not old_head.is_zero_approx() and Cels.HEAD.has(name):
		var next_head: Vector2 = (Vector2(Cels.HEAD[name])*_body.scale).rotated(_lean)
		_carry = clampf(next_head.angle_to(old_head) * .69, -.062, .062)
		_body.rotation = _lean + _carry
	if name == "fall_08":
		sound.emit(["edit_close","tape_eject","wheel_fall","rank_fall"][_phase])
		_fx.impact_land()


func _layer_fingers(name: String) -> void:
	var regions: Array = KEY_FINGERS.get(name, [])
	for i in range(_fingers.size()):
		_fingers[i].visible = i < regions.size()
	_hand_layer.visible = not regions.is_empty()
	if regions.is_empty():
		return
	_hand_layer.global_transform = _body.global_transform
	var frame := _body.texture as AtlasTexture
	for i in range(regions.size()):
		if i == _fingers.size():
			var layer := Polygon2D.new()
			_hand_layer.add_child(layer)
			_fingers.append(layer)
		var hand := _fingers[i]
		hand.texture = frame.atlas
		hand.position = _body.offset - frame.region.position
		hand.polygon = PackedVector2Array(regions[i])
		hand.uv = hand.polygon


# Remap the portion in front of the key bed from the same finger bones.
func _pin_fingers() -> void:
	if not _stance.visible: return
	for finger in _fingers:
		if not finger.visible: continue
		var skin := finger.uv
		for j in skin.size():
			skin[j] = _stance.joint_point(skin[j]+finger.position)-finger.position
		finger.polygon = skin

func _hand() -> Vector2:
	var point := _stance.hand() if _stance.visible else Cels.hand(_pose)
	return to_local(_body.to_global(point))


func _idle() -> void:
	if _grounded:
		return
	var name := Moves.rest(_phase, _low)
	if _light and not _low:
		match _mechanic:
			"disc": name = "conduct2"
			"tape": name = "throw1"
			"read": name = "aim5" if _phase == 3 else "shift1"
	if name == "shift1" and fposmod(_clock + 0.67, 4.63) < .082:
		name = "shift2"
	_pick(name, 0.0, 0.0, true)


func _play(steps: Array) -> void:
	_sequence = steps
	_next = 0
	_left = 0.0
	if not steps.is_empty():
		_advance()


func _advance() -> void:
	var step: Array = _sequence[_next]
	_next += 1
	_pick(step[0], float(step[2]) if step.size() > 2 else 0.0, float(step[3]) if step.size() > 3 else 0.0)
	_step_length = float(step[1])
	_left += _step_length


func focus_target(at: Vector2) -> void:
	_fx.focus_target(at)

func begin_move(move: String, phase: int, low: bool, segments: int = 0) -> int:
	_generation += 1
	_phase = phase
	_low = low
	_grounded = false
	_move = move
	_attack = move in Moves.ATTACKS
	_settle_pending = false
	_impulse = 0
	if move in ["fall","rise","escape"]:
		_mechanic = ""
		_stance.cue("spin_end",0)
	_rig_stream = _light and move == "stream"
	var steps := Moves.prepare(move, phase)
	if _rig_stream:
		# Hold the reach while beats drive the skeleton. Only anticipation
		# and the end of the phrase change the arm's silhouette.
		steps[-1][0] = ["keys1","aim5","keys1","cross5"][phase]
	var duration := 0.0
	for step in steps:
		duration += float(step[1])
	_lead = not steps.is_empty()
	_play(steps)
	_fx.start(move, phase, duration)
	if _attack:
		_fx.score.set_segments(segments)
	if move in ["fall","escape","rise"]:
		_stop_wheel()
		_heard_shell = -1.0
	if LIFT.has(move):
		sound.emit(LIFT[move])
	elif move == "block" and phase == 3:
		sound.emit("rank_rally")
	elif move == "rise":
		sound.emit(["edit_drag","tape_load","wheel_wake","rank_procession"][phase])
	elif move == "stream":
		sound.emit(["edit_skim","tape_cue","wheel_rev","rank_lift"][phase])
	return _generation


func waiting(id: int) -> bool:
	return id == _generation and _lead and is_instance_valid(_body)


func _finish_phrase() -> void:
	_sequence = []
	if _lead:
		_lead = false
		if _move in ["fall", "escape"]:
			if _move == "escape":
				_body.hide()
			_grounded = true
			_fx.stop()
			return
		if _attack:
			return
		_fx.release(_move)
		if _move == "block":
			if _phase == 3:
				sound.emit("rank_block")
				sound.emit("rank_wing")
			else:
				sound.emit("block")
		elif _move == "rise":
			sound.emit(["edit_snap","tape_on","wheel_engage","rank_post"][_phase])
		elif _move == "cards" and _phase == 3:
			sound.emit("rank_stamp")
		elif _move == "boost" and _phase == 0:
			sound.emit("edit_snap")
		elif SEAL.has(_move):
			sound.emit(SEAL[_move])
			if _move == "spin":
				_ribbon(false)
		_play(Moves.settle(_move, _phase))
		if not _sequence.is_empty():
			return
	if _settle_pending:
		_settle_pending = false
		_play(Moves.settle(_move, _phase))
		if not _sequence.is_empty():
			return
	if not _attack:
		_fx.stop()
		_idle()


func beat(index: int, total: int) -> void:
	if not _attack or _grounded:
		return
	beat_no=index+1
	beat_count=total
	_beats += 1
	_stance.beat(index,index+1==total)
	if _rig_stream and index+1<total:
		_stance.advance(0.0,_clock)
	else:
		var strokes:=Moves.hit(_move, _phase, index, index == total - 1)
		if index+1<total:
			for frame in strokes:frame[1]*=.34
		_play(strokes)
	_fx.beat(_move, index, total, _hand())
	# One cue per native Beat, never per target. Replays are driven by the
	# recorded hit count rather than independent loops or invented echoes.
	var last := index + 1 == total
	var even := index % 2 == 0
	var stroke := ""
	match _move:
		"stream":
			if _phase == 0:
				stroke = "edit_l" if even else "edit_r"
				if index % 4 == 0: stroke = "edit_down"
				if last: stroke = "edit_end"
			elif _phase == 1:
				stroke = "tape_l" if even else "tape_r"
				if index % 4 == 2: stroke = "tape_up"
				if last: stroke = "tape_out"
			else:
				stroke = "rank_l" if even else "rank_r"
				if index % 3 == 0: stroke = "rank_down"
				if last: stroke = "rank_end"
		"replay":
			stroke = "tape_re_l" if even else "tape_re_r"
			if last: stroke = "tape_re_end"
		"drop": stroke = "tape_drop"
		"accelerate": stroke = "wheel_kick"
		"cash_out": stroke = "wheel_cash"
		"orbit": stroke = "wheel_orbit"
		"collapse": stroke = "rank_crash"
		"drive": stroke = "edit_drive"
		_: stroke = "edit_strike"
	sound.emit(stroke)


func contact(at: Vector2, feet: Vector2) -> void:
	if not _attack:
		return
	_contacts += 1
	_fx.contact(_move, at, feet)


func release_strike(low: bool) -> void:
	if not _attack:
		return
	_low = low
	_attack = false
	_fx.stop()
	_settle_pending = true
	if _sequence.is_empty():
		_finish_phrase()


func send(effect: String, target: Vector2, index: int) -> void:
	# Applications to several players can share a single gesture. Keep their
	# separate destinations, and never interrupt a defeat or the next attack.
	if not _grounded and not _lead and not _attack and _clock - _last_cast > .045:
		match effect:
			"curse", "status":
				_last_cast = _clock
				_play([["throw5", .061, -3, -1], ["throw6", .067], ["throw2", .080], ["throw1", .065]])
			"weak", "frail", "vulnerable", "weaken":
				_last_cast = _clock
				var high := effect in ["weak", "frail"]
				_play([["aim3" if high else "aim5", .071, -2], ["aim4", .075], ["aim2", .055], ["aim1", .057]])
			"fracture":
				_last_cast = _clock
				_settle_pending = false
				_play([["cross6", .077, -2], ["cross5", .053], ["cross4", .077], ["ward4", .065]])
	if effect in ["curse", "status"] and _clock - _last_note > .03:
		_last_note = _clock
		match _phase:
			2: sound.emit("wheel_card")
			3: sound.emit("rank_slip")
			_: sound.emit("tape_card_a" if index % 2 == 0 else "tape_card_b")
	elif effect == "energy" and _clock - _last_detail > .04:
		_last_detail = _clock
		sound.emit("tape_pull")
	elif effect == "penalty" and _clock - _last_ext > .055:
		_last_ext = _clock
		sound.emit("rank_stamp")
	elif effect == "fracture" and _clock - _last_pebble > .065:
		_last_pebble = _clock
		sound.emit("rank_shard")
	elif effect in ["weak","vulnerable","frail","weaken"] and _clock - _last_detail > .04:
		_last_detail = _clock
		sound.emit("rank_slip" if _phase == 3 else ("edit_mark_b" if effect in ["vulnerable","weaken"] else "edit_mark_a"))
	_fx.send(effect, target, index, _hand())


var _heard_shell := -1.0

func armor(remaining: float) -> void:
	_fx.armor(remaining)
	var prev := _heard_shell
	_heard_shell = remaining
	if remaining < 0.0 or prev < 0.0 or _grounded:
		return
	if remaining == 0.0:
		sound.emit("shell_lock" if prev > 0.0 else "shell_sealed")
	elif prev == 0.0:
		sound.emit("shell_release")
	elif remaining < prev:
		sound.emit("shell_slide")


func lift_effect(icon: Texture2D, origin: Vector2, spin: bool) -> void:
	if not _grounded:
		_fx.score.lift_effect(icon,origin,spin)

func lock_attack(target: Vector2) -> void:
	if not _grounded:
		_fx.score.lock_attack(target)
		if _clock - _last_detail > .09:
			_last_detail = _clock
			sound.emit("rank_stamp")

func grow_max_hp(gain: int, bar: Vector2) -> void:
	_fx.score.grow_max_hp(gain, bar)
	sound.emit("rank_grant")


func cue(which: String, count: int) -> void:
	if which == "ban" and not _lead and not _attack and not _grounded:
		_move = "ban"
		_settle_pending = false
		_play([["ward4", .047], ["ward5", .079], ["ward6", .083], ["ward3", .054], ["ward2", .054]])
	_stance.cue(which,count)
	if _light:
		match which:
			"spin_light","spin_resume": _mechanic = "disc"
			"deck_rewind": _mechanic = "tape"
			"deck_read": _mechanic = "read"
			"rewind":
				if not _grounded and not _lead and not _attack:
					_move = "rewind"
					_settle_pending = false
					_play([["throw2",.054],["throw3",.068],["throw4",.045],["throw5",.457],["throw6",.078],["throw2",.059]])
	_fx.cue(which, count)
	match which:
		"read": sound.emit("edit_snap")
		"rewind": sound.emit("tape_rewind")
		"deck_rewind": sound.emit("tape_load")
		"deck_read": sound.emit("edit_drag")
		"spin_resume":
			sound.emit("wheel_clutch")
			_ribbon(false)
		"spin_tick":
			if count >= 1:
				sound.emit("wheel_point_%d" % (1+(count-1)%4))
		"spin_bank":
			sound.emit("wheel_gear")
			_ribbon(true)
		"spin_end":
			_stop_wheel()
			sound.emit("wheel_brake")
		"ban": sound.emit("tape_stop" if _phase == 1 else "ban")
		"perfect": sound.emit("tape_perfect")
		"restore": sound.emit("wheel_return")
		"vigor","strength","artifact":
			if _clock - _last_award > .06:
				_last_award = _clock
				sound.emit(["edit_grant","tape_win","wheel_return","rank_grant"][_phase])


func react(blocked: bool, low: bool) -> void:
	_low = low
	if _grounded or _move in ["fall", "escape"]:
		return
	if _phase == 3 and _heard_shell >= 0.0:
		sound.emit("rank_brace" if blocked else "shell_impact")
	_fx.recoil(blocked)
	_stance.recoil(blocked)
	if _move == "rewind" and not _sequence.is_empty(): return
	if _light and _stance.visible and not _lead and not _attack and not _grounded:
		if _sequence.is_empty(): _idle()
		return
	_impulse = minf(_impulse + (2.5 if blocked else 6.5), 9.0)
	if _lead or _attack:
		return
	var repeated := _move == "recoil" and _clock - _last_hurt < .31
	_last_hurt = _clock
	_move = "recoil"
	_settle_pending = false
	if repeated and not blocked:
		_play([["shift4", .075, 4, 1.4], ["shift5", .12, 2], ["shift6", .065], ["return5", .060]])
		return
	if blocked:
		_play([["ward3", .038, 2], ["ward4", .060, 3, 1], ["ward3", .054], ["ward2", .047]])
	else:
		_play([["shift3", .038, 3, 1.1], ["shift4", .073, 6, 2.4], ["shift5", .066, 3, 1], ["shift6", .057], ["return5", .060]])


func _process(delta: float) -> void:
	if not is_instance_valid(_body):
		return
	_clock += delta
	_bed(delta)
	_carry *= exp(-23.0 * delta)
	if not _sequence.is_empty():
		_left -= delta
		if _left <= 0.0:
			if _next < _sequence.size():
				_advance()
			else:
				_finish_phrase()
			# At low frame rates still present the intermediate drawings. A new
			# native hit takes precedence over any remaining follow-through.
			_left = maxf(_left, 0.0)
	elif not _attack and not _grounded:
		_idle()
	_stance.advance(delta,_clock)
	_impulse *= exp(-18.0 * delta)
	var follow := 1.0 - exp(-29.0 * delta)
	if _move == "escape" and (_pose == "pivot" or _pose.begins_with("run_")):
		_run_time += delta
		var push := clampf(_run_time / .18, 0, 1)
		var stride := clampf((_run_time - .18) / .94, 0, 1)
		_body.position = Vector2(23 * push * push + _run_distance * stride,
			-6 * absf(sin(stride * 6 * PI)))
	else:
		_body.position = _body.position.lerp(Vector2(_x + _impulse, 0), follow)
	# Let the wind-up keep gathering momentum during a long exposure.
	# Rotate about the shoe pin; the key surface and fingers stay registered.
	var gather := 0.0
	if _lead and _attack and _step_length > .11:
		var dt := clampf(1 - _left/_step_length,0,1)
		gather = sin(PI*dt) * (1.95 if _move in ["drop","collapse","orbit"] else .98)
	_lean = lerpf(_lean, deg_to_rad(_tilt + gather + .23 * _impulse), follow)
	_body.rotation = _lean + _carry
	if _hand_layer.visible:
		_hand_layer.global_transform = _body.global_transform
		_pin_fingers()
	_fx.update(delta, _hand())
