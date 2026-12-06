extends "res://Pippi/scenes/monsters/series_actor.gd"

signal sound(cue: String)
signal tap_sound(phase: int, beat_index: int)

const Cels := preload("res://Pippi/scenes/act4/ppy_cels.gd")
const Moves := preload("res://Pippi/scenes/act4/ppy_choreography.gd")
const Effects := preload("res://Pippi/scenes/act4/ppy_effects.gd")
const SOUNDS := {
	"buff": "select", "timing": "select", "drain_energy": "select", "clear": "save",
	"transfer": "save", "cards": "select", "unban": "save", "replay": "select",
	"block": "block", "shell": "block", "spin": "spin", "spin_bonus": "perfect",
	"boost": "charge", "rise": "rise",
}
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
var _fx := Effects.new()
var _phase := 0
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


func setup(body: Sprite2D, phase: int, low: bool) -> void:
	_body = body
	_phase = phase
	_low = low
	add_child(_fx)
	_fx.mount(_body, _hand_layer)
	_idle()


func _pick(name: String, x := 0.0, angle := 0.0) -> void:
	_x = x
	_tilt = angle
	if name == _pose:
		return
	var old_head := Vector2.ZERO
	if Cels.HEAD.has(_pose):
		old_head = _body.transform.basis_xform(Cels.HEAD[_pose])
	var leaving_pivot := _pose == "pivot"
	_pose = name
	Cels.show_pose(_body, name)
	_layer_fingers(name)
	if name == "pivot":
		_carry = 0
		_run_time = 0
		var canvas := get_global_transform_with_canvas()
		_run_distance = maxf(350, (get_viewport_rect().end.x - canvas.origin.x) / maxf(.01, canvas.x.length()) + 180)
	elif leaving_pivot and name == "run_1":
		sound.emit("run")
	if not old_head.is_zero_approx() and Cels.HEAD.has(name):
		var next_head: Vector2 = Vector2(Cels.HEAD[name]).rotated(_lean)
		_carry = clampf(next_head.angle_to(old_head) * .69, -.062, .062)
		_body.rotation = _lean + _carry
	if name == "fall_08":
		sound.emit("fall")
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


func _hand() -> Vector2:
	return to_local(_body.to_global(Cels.hand(_pose)))


func _idle() -> void:
	if _grounded:
		return
	var name := Moves.rest(_phase, _low)
	if name == "shift1" and fposmod(_clock + 0.67, 4.63) < .082:
		name = "shift2"
	_pick(name, 0.0, .36 * sin(_clock * 2.34) + (.18 if _low else 0.0))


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
	_left += float(step[1])


func begin_move(move: String, phase: int, low: bool) -> int:
	_generation += 1
	_phase = phase
	_low = low
	_grounded = false
	_move = move
	_attack = move in Moves.ATTACKS
	_settle_pending = false
	_impulse = 0
	var steps := Moves.prepare(move, phase)
	var duration := 0.0
	for step in steps:
		duration += float(step[1])
	_lead = not steps.is_empty()
	_play(steps)
	_fx.start(move, phase, duration)
	if move in ["drop", "collapse", "orbit"]:
		sound.emit("charge")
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
		if SOUNDS.has(_move):
			sound.emit(SOUNDS[_move])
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
	var strokes:=Moves.hit(_move, _phase, index, index == total - 1)
	if index+1<total:
		for frame in strokes:frame[1]*=.34
	_play(strokes)
	_fx.beat(_move, index, total, _hand())
	match _move:
		"stream":
			if index == total - 1:
				sound.emit("strike")
			else:
				tap_sound.emit(_phase, index)
		"collapse", "drop", "orbit":
			sound.emit("heavy")
		_:
			if index == 0:
				sound.emit("strike")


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
	_fx.send(effect, target, index, _hand())


func armor(remaining: float) -> void:
	_fx.armor(remaining)


func cue(which: String, count: int) -> void:
	if which == "ban" and not _lead and not _attack and not _grounded:
		_move = "ban"
		_settle_pending = false
		_play([["ward4", .047], ["ward5", .079], ["ward6", .083], ["ward3", .054], ["ward2", .054]])
	_fx.cue(which, count)
	if which in ["spin_tick", "ban", "perfect"]:
		sound.emit(which)


func react(blocked: bool, low: bool) -> void:
	_low = low
	if _grounded or _move in ["fall", "escape"]:
		return
	_fx.recoil(blocked)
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
	_lean = lerpf(_lean, deg_to_rad(_tilt + .23 * _impulse), follow)
	_body.rotation = _lean + _carry
	if _hand_layer.visible:
		_hand_layer.global_transform = _body.global_transform
	_fx.update(delta, _hand())
