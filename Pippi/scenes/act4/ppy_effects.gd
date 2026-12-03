extends Node2D

const Paint := preload("res://Pippi/scenes/act4/ppy_paint.gd")
const A := Paint.Art
const W := Paint.Way
const M := Paint.Path
const SHELL := preload("res://Pippi/images/act4/performance/carapace.png")
const PLATES := [Rect2(24, 70, 526, 877), Rect2(557, 33, 395, 961), Rect2(950, 88, 577, 902)]
const CORE := Vector2(0, -188)
const CHEST := Vector2(0, -242)
const GROUND := Vector2(0, -14)
# Coordinates below are in the BASE atlas region. Both sockets, the front
# rim and the contacts inherit the same projection, even during the reveal.
const PAD := Vector2(-58, -174)
const PAD_PLANE := Transform2D(Vector2(.775, .115), Vector2(-.065, .38), Vector2.ZERO)
const SOCKETS := [Vector2(100, 162), Vector2(202, 138)]
# The cap illustration faces the opposite way. Register its skirt to the
# three visible corners of the socket. The top stays rigid throughout travel.
const CAP_AXES := Transform2D(Vector2(-.535, -.072), Vector2(.027, .626), Vector2.ZERO)
const CAP_CORNER := Vector2(212, 282)
const SOCKET_CORNER := Vector2(-24, 49)
const CAP_SURFACE := Vector2(162, 127)
# Seven units of vertical travel in the projected view. Express it in the
# board plane so it shrinks with the housing, just like the socket spacing.
const TRAVEL := Vector2(1.5, 18)
const WHEEL := Vector2(-3, -36)

var front := Paint.new()
var back := Paint.new()
var rear := Node2D.new()
var _clock := 0.0
var _phase := 0
var _hand := CHEST
var _motion := ""
var _since := 0.0
var _lead := 0.0
var _active := false
var _pad := 0.0
var _press := Vector2(-10, -10)
var _last := 0
var _total := 1
var _origin := CHEST
var _spin := false
var _wheel := 0.0
var _angle := 0.0
var _turns := 0
var _bank := 0
var _tick := -10.0
var _guard := -10.0
var _shell := false
var _remaining := 1.0
var _closed := 0.0
var _shell_age := 0.0
var _shiver := -10.0
var _fractures := 0
var _drain_sound := -10.0
var _tap_time := -10.0
var _tap_index := -1


func mount(body: Sprite2D, fingers: Node2D) -> void:
	# Keep every drawing on the creature's own canvas depth. A positive Z
	# escapes the combat subtree and paints over the game's pile screens.
	var actor := body.get_parent()
	var behind := Node2D.new()
	behind.name = "PpyRear"
	actor.add_child(behind)
	actor.move_child(behind, body.get_index())
	tree_exiting.connect(behind.queue_free)
	behind.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	rear.draw.connect(_draw_rear)
	behind.add_child(rear)
	behind.add_child(back)
	add_child(fingers)
	add_child(front)


func start(move: String, phase: int, lead: float) -> void:
	_phase = phase
	_motion = move
	_lead = maxf(lead, 0.001)
	_since = 0.0
	_active = true
	_fractures = 0
	match move:
		"stream":
			_press = Vector2(-10, -10)
			_tap_index = -1
			_tap_time = _clock
		"spin":
			_turns = 0
			_bank = 0
			_spin = true
		"drop", "collapse":
			var red := move == "collapse"
			var crown := Vector2(-34, -353) if red else Vector2(-128, -376)
			for i in range(7):
				var v := Vector2.from_angle(i * TAU / 7.0) * (111 + (i % 3) * 17)
				front.emit(A.RUBY if red else A.ICE, M.PULL, W.WHOLE, crown + v, crown,
					Vector2(28, 36), _lead * 0.54, i, _lead * (0.24 + 0.027 * i), 2.1).bend = v.orthogonal() * 0.33
			back.emit(A.CRACK if red else A.RIPPLE, M.WAVE, W.OUT, GROUND, GROUND,
				Vector2(331, 75), _lead + 0.19, 0, 0.0, 0, 0.77)
		"orbit":
			back.emit(A.SPIRAL, M.ARC, W.IN, CHEST, Vector2(-54, -284), Vector2(382, 357), _lead + 0.19, -1, 0.0, 1.8)
		"clear", "transfer":
			for side in [-1.0, 1.0]:
				back.emit(A.VENOM, M.PULL, W.WHOLE, CORE + Vector2(side * 99, 99), Vector2(-75, -300),
					Vector2(114, 62), _lead, side * 1.2, 0.0, side * 2.7).bend = Vector2(side * 69, -54)
		"replay":
			front.emit(A.REWIND, M.FLY, W.LEFT, CHEST + Vector2(-55, 0), CHEST + Vector2(-167, -11), Vector2(131, 81), .41)
		"fall":
			_spin = false
			if _shell:
				front.scatter(A.GLASS, CORE, 11, 165, 43)
			_shell = false
			_guard = -10
		"rise":
			back.emit(A.DUST, M.WAVE, W.OUT, GROUND, GROUND, Vector2(262, 58), .68, 0, .21, 0, .61)


func update(delta: float, hand: Vector2) -> void:
	_clock += delta
	_since += delta
	_hand = hand
	_shell_age += delta
	_closed = lerpf(_closed, 1.0 - _remaining, 1.0 - exp(-13.0 * delta))
	var showing := _motion == "stream" and _active and _phase == 0
	_pad = move_toward(_pad, 1.0 if showing else 0.0, delta * (6.8 if showing else 5.0))
	_wheel = move_toward(_wheel, 1.0 if _spin else 0.0, delta * 3.65)
	_angle = fposmod(_angle + delta * (1.35 + 0.72 * _turns + 0.7 * _bank + 3.4 * _pulse(_tick, .26)), TAU)
	queue_redraw()
	rear.queue_redraw()


func stop() -> void:
	_active = false


func impact_land() -> void:
	for side in [-1.0, 1.0]:
		back.emit(A.DUST, M.WAVE, W.OUT, GROUND, GROUND + Vector2(93 * side, -9),
			Vector2(198, 65), .53, 0, 0, side * .15, .59).mirror = side > 0


func release(move: String) -> void:
	match move:
		"block", "shell":
			_guard = _clock
			back.emit(A.RIPPLE, M.WAVE, W.OUT, GROUND, GROUND, Vector2(309, 68), .53)
		"spin_bonus":
			front.scatter(A.AMBER, WHEEL, 15, 208, 31, 0.0)
			back.emit(A.SPIRAL, M.BURST, W.OUT, WHEEL, WHEEL, Vector2(480, 135), .5, 0, 0, -2.1)
		"clear", "transfer":
			back.emit(A.WIND, M.ARC, W.RIGHT, CORE, Vector2(-22, -357), Vector2(338, 161), .53, -.8, 0, 2.35)
			front.scatter(A.ICE, _hand, 6, 94, 16)
		"rise":
			back.emit(A.WIND, M.ARC, W.RIGHT, GROUND, CORE, Vector2(268, 123), .53, .4, 0, 1.65, .82)
		"timing", "drain_energy":
			front.emit(A.RIPPLE, M.BURST, W.OUT, _hand, _hand, Vector2(133, 133), .31)
		"unban":
			front.emit(A.CUT, M.BURST, W.DIAGONAL, _hand, _hand, Vector2(149, 88), .33)
		"buff", "boost":
			front.emit(A.GLINT, M.BURST, W.OUT, _hand, _hand, Vector2(131, 119), .29)


func armor(remaining: float) -> void:
	if remaining < 0.0:
		_shell = false
		return
	if not _shell:
		_shell_age = 0.0
		_closed = 0.0
	_shell = true
	if remaining <= 0.0 and _remaining > 0.0:
		front.emit(A.RIPPLE, M.BURST, W.OUT, CORE, CORE, Vector2(324, 337), .38, 0, 0, .48, .74)
	_remaining = clampf(remaining, 0.0, 1.0)


func recoil(blocked: bool) -> void:
	if _shell or blocked:
		_shiver = _clock
		var hit := CORE + Vector2(-85, -12)
		front.scatter(A.GLASS if _shell else A.ICE, hit, 4, 62, 19)
		if not _shell:
			front.emit(A.ICE_PLATE, M.BURST, W.OUT, hit, hit + Vector2(8, 0), Vector2(91, 135), .28, -.6, 0, .13, .80)


func beat(move: String, index: int, total: int, hand: Vector2) -> void:
	_last = index
	_total = total
	_origin = hand
	if move == "stream":
		_tap_index = index
		_tap_time = _clock
		if _phase == 1:
			front.emit(A.RIPPLE, M.BURST, W.OUT, hand, hand, Vector2.ONE * 114, .19, .2)
			front.emit(A.GLINT, M.BURST, W.OUT, hand, hand, Vector2(75, 64), .18)
			return
		if _phase == 3:
			var side := 1 if index % 2 == 0 else -1
			var slash := front.emit(A.CUT, M.ARC, W.DIAGONAL, hand - Vector2(0, 49 * side), hand + Vector2(0, 22 * side),
				Vector2(167, 109), .21, side * .23, 0, side * .54)
			slash.mirror = side > 0
			front.scatter(A.RUBY, hand, 3, 58, 16)
			return
		var left := index % 2 == 0
		var last := index == total - 1
		if left or last:
			_press.x = _clock
		if not left or last:
			_press.y = _clock
		var pink := _key_contact(0)
		var blue := _key_contact(1)
		_origin = pink.lerp(blue, .5) if last else (pink if left else blue)
		for i in range(2):
			if last or i == index % 2:
				var at := pink if i == 0 else blue
				front.emit(A.GLINT, M.BURST, W.OUT, at, at, Vector2(67, 37), .14)
				front.scatter(A.RUBY if i == 0 else A.ICE, at, 2, 45, 12)
	elif move in ["collapse", "drop", "orbit"]:
		impact_land()
	elif move == "replay":
		front.emit(A.REWIND, M.FLY, W.LEFT, hand, hand - Vector2(85, 0), Vector2(98, 56), .24)
	else:
		front.emit(A.GLINT, M.BURST, W.OUT, hand, hand, Vector2(108, 78), .22)


func _trace(art: int, a: Vector2, b: Vector2, height: float, life: float, alpha := 1.0) -> void:
	var v := b - a
	var mid := a.lerp(b, 0.5)
	front.emit(art, M.HOLD, W.LEFT, mid, mid + v * .07, Vector2(v.length() * 1.08, height), life,
		v.angle() - PI, 0, 0.0, alpha)


func contact(move: String, at: Vector2, feet: Vector2) -> void:
	var side := 1.0 if _last % 2 else -1.0
	match move:
		"strike", "drive":
			var hard := move == "drive"
			_trace(A.PINK, _origin, at, 89 if hard else 65, .225, .84)
			front.emit(A.ROSE_HIT, M.BURST, W.OUT, at, at - Vector2(15, 0), Vector2.ONE * (218 if hard else 172), .34)
			front.scatter(A.RUBY, at, 7 if hard else 4, 105, 23, 0, -2.5)
			if hard:
				back.emit(A.RIPPLE, M.WAVE, W.OUT, feet, feet, Vector2(261, 56), .43)
		"stream":
			var last := _last == _total - 1
			var tap := at + Vector2(10 * side, 22 * sin(_last * 2.13))
			var ink: int = [A.PINK, A.BLUE, A.GOLD_FLOW, A.CUT][_phase]
			var chip: int = [A.RUBY, A.ICE, A.AMBER, A.RUBY][_phase]
			var size := 177.0 if last else 111.0
			if _phase == 3:
				front.emit(A.CUT, M.FLY, W.DIAGONAL, tap + Vector2(51 * side, -43), tap - Vector2(50 * side, -46),
					Vector2(size * 1.45, size), .19, side * .12).mirror = side < 0
				if _last % 3 == 0:
					back.emit(A.CRACK, M.WAVE, W.OUT, feet, feet, Vector2(188, 51), .34)
			elif _phase == 1:
				var rail := tap + Vector2(0, side * 61)
				front.emit(A.BLUE, M.FLY, W.LEFT, rail + Vector2(65, 0), tap - Vector2(33, 18 * side),
					Vector2(size * 1.5, size * .7), .19, side * .56)
				back.emit(A.RIPPLE, M.BURST, W.OUT, tap, tap, Vector2.ONE * size * 1.37, .25, 0, 0, side * .55, .69)
			else:
				front.emit(A.PINK, M.FLY, W.LEFT, tap + Vector2(40, 0), tap - Vector2(31, 0),
					Vector2(size * 1.65, size * .74), .21, side * .25)
			var bolt := front.emit(ink, M.FLY, W.WHOLE, _origin, tap, Vector2(224 if last else 162, 45), .12, -0.12 * side, 0, 0, .87)
			bolt.bend = Vector2(0, side * (22 + 13 * _phase))
			front.scatter(chip, tap, 6 if last else 2, 90 if last else 53, 18 if last else 12, 0, -2.2)
			if last:
				front.emit(A.ERUPT if _phase == 3 else (A.BLUE_HIT if _phase == 1 else A.ROSE_HIT),
					M.BURST, W.OUT, tap, tap, Vector2(199, 170), .33)
		"replay":
			_trace(A.BLUE, _origin, at, 49, .21, .67)
			front.emit(A.REWIND, M.FLY, W.LEFT, at + Vector2(44, -13), at - Vector2(48, 0),
				Vector2(155, 93), .27, .12 * side)
			front.scatter(A.ICE, at, 4, 83, 17)
		"drop":
			back.emit(A.RIPPLE, M.WAVE, W.OUT, feet, feet, Vector2(370, 91), .54)
			front.emit(A.BLUE, M.FLY, W.LEFT, at - Vector2(0, 192), feet, Vector2(364, 124), .26, -PI / 2)
			front.emit(A.BLUE_HIT, M.BURST, W.OUT, at, at, Vector2(232, 211), .38, .13)
			front.scatter(A.ICE, at, 11, 162, 29)
		"accelerate", "cash_out", "orbit":
			var heavy := move == "orbit"
			var reverse := move == "cash_out"
			var arc := front.emit(A.ARC, M.ARC, W.OUT, _origin, at, Vector2(245, 237), .31, -1.0, 0, -3.6 if reverse else 3.6)
			arc.bend = Vector2(0, 77 if reverse else -115)
			back.emit(A.SPIRAL, M.ARC, W.OUT, at, at, Vector2.ONE * (358 if heavy else 248), .48, 0, 0, -3.5 if reverse else 3.5)
			front.emit(A.ARC, M.ARC, W.DIAGONAL, at, at + Vector2(-22, -4), Vector2.ONE * (263 if heavy else 174), .35, 1, 0, -2.3)
			front.scatter(A.AMBER, at, 13 if heavy else 6, 154 if heavy else 98, 26)
			if heavy:
				front.emit(A.ARC, M.ARC, W.OUT, at, at, Vector2.ONE * 291, .40, PI, .04, -2.7)
				back.emit(A.CRACK, M.WAVE, W.OUT, feet, feet, Vector2(332, 89), .61)
		"collapse":
			back.emit(A.COLUMN, M.FLY, W.DOWN, at - Vector2(0, 269), feet, Vector2(197, 488), .27)
			back.emit(A.CRACK, M.WAVE, W.OUT, feet, feet, Vector2(413, 124), .79)
			front.emit(A.ERUPT, M.BURST, W.OUT, feet - Vector2(0, 34), at, Vector2(286, 279), .42)
			front.scatter(A.GLASS, at, 13, 184, 38)
			for sign_x in [-1.0, 1.0]:
				back.emit(A.DUST, M.WAVE, W.OUT, feet, feet + Vector2(sign_x * 145, -32), Vector2(228, 101), .68, 0, .042, 0, .71)

func send(effect: String, target: Vector2, index: int, source: Vector2) -> void:
	match effect:
		"drain":
			if _clock - _drain_sound > .15:
				_drain_sound = _clock
				get_parent().emit_signal("sound", "drain")
			for i in range(3):
				var end := CHEST + Vector2(0, 13 * (i - 1))
				var ribbon := front.emit(A.GOLD_FLOW, M.PULL, W.WHOLE, target, end, Vector2(187, 48),
					.50, -.35, i * .068, .75)
				ribbon.bend = Vector2(0, -68 - 41 * i)
			front.emit(A.GLINT, M.BURST, W.OUT, CHEST, CHEST, Vector2(117, 89), .34, 0, .44)
		"status", "curse":
			var bad := effect == "curse"
			var origin := source
			var end := target + Vector2(-45 + index * 12, 124)
			var flight := front.emit(A.CURSE if bad else A.NOTE, M.CARD, W.WHOLE, origin, end,
				Vector2(67, 88) if bad else Vector2(53, 69), .43, -.33, index * .026, -1.5 - index * .26)
			flight.bend = Vector2(0, -87 - 17 * index)
			front.scatter(A.RUBY if bad else A.ICE, end, 3, 42, 12, .39 + index * .026)
		"energy":
			var snatch := front.emit(A.BLUE, M.PULL, W.WHOLE, target, source, Vector2(127, 64), .42, PI, 0, .20)
			snatch.bend = Vector2(0, -58)
			front.emit(A.RIPPLE, M.PULL, W.IN, target, target, Vector2(174, 159), .31)
		"seal_preview":
			for i in range(2):
				var seal := front.emit(A.CUT, M.BURST, W.DIAGONAL, Vector2(-298, -352), Vector2(-298, -352),
					Vector2(138, 138), .44, i * PI * .50, .31 + i * .046)
				seal.alpha = .92
		"penalty":
			var slip := front.emit(A.NOTE, M.CARD, W.WHOLE, Vector2(-140, -270), target + Vector2(0, 79), Vector2(85, 103), .45, -.2, 0, 2.0)
			slip.bend = Vector2(0, -102)
			for i in range(2):
				front.emit(A.CUT, M.BURST, W.DIAGONAL, target + Vector2(0, 78), target + Vector2(0, 78),
					Vector2(111, 98), .29, i * PI * .50, .36 + i * .045)
		"fracture":
			var angle := _fractures * 2.39996
			_fractures += 1
			var shard := target + Vector2.from_angle(angle) * 68
			front.emit(A.RUBY, M.FLY, W.WHOLE, source, shard, Vector2(41, 26), .105, angle, 0, 2.4)
			front.emit(A.GLASS, M.SHARD, W.OUT, shard, shard + Vector2.from_angle(angle) * 49,
				Vector2(52, 53), .30, angle, 0, 1.9)
			front.scatter(A.RUBY, shard, 2, 45, 12)
		_:
			var i := ["weak", "vulnerable", "frail", "weaken"].find(effect)
			var edge := target + Vector2((-1 if i % 2 == 0 else 1) * 71, -12 + 21 * i)
			var ribbon := front.emit(A.VENOM, M.FLY, W.WHOLE, source, edge,
				Vector2(135, 46), .23, .11 * i, 0, -.20)
			ribbon.bend = Vector2(0, -70 + 37 * i)
			front.emit(A.CUT if i == 1 else A.VENOM, M.ARC, W.DIAGONAL, edge, edge + Vector2(0, 38),
				Vector2(103, 58), .27, i * .83, .16, .89)


func cue(which: String, count: int) -> void:
	match which:
		"spin_tick":
			_turns = count
			_tick = _clock
			front.scatter(A.AMBER, WHEEL, 6, 114, 18)
		"spin_bank":
			_bank = count
			_tick = _clock
		"spin_end":
			_spin = false
		"ban":
			for side in [-1.0, 1.0]:
				front.emit(A.BLUE, M.FLY, W.LEFT, CORE + Vector2(265 * side, -75), CORE + Vector2(-110 * side, 50),
					Vector2(339, 65), .28, -.36 * side).mirror = side < 0
			back.emit(A.RIPPLE, M.WAVE, W.OUT, GROUND, GROUND, Vector2(465, 108), .33)
		"perfect":
			front.emit(A.GLINT, M.BURST, W.OUT, CHEST, CHEST, Vector2(121, 112), .29)
			front.scatter(A.ICE, CHEST, 6, 85, 18)
		"strength":
			for side in [-1.0, 1.0]:
				var p := GROUND + Vector2(side * 76, -58)
				back.emit(A.CUT if _phase == 3 else A.PINK, M.FLY, W.LEFT, p, p - Vector2(0, 228), Vector2(178, 66), .41, 1.63)
		"vigor":
			for side in [-1.0, 1.0]:
				var arm := CHEST + Vector2(49 * side, 13)
				front.emit(A.ARC, M.ARC, W.OUT, arm, arm, Vector2(98, 93), .41, side, 0, side * 2.1)
		"artifact":
			back.emit(A.SPIRAL, M.ARC, W.IN, CORE, CHEST, Vector2(249, 263), .56, .5, 0, 2.1)
			front.scatter(A.AMBER, CORE, 7, 118, 16)
		"restore":
			for i in range(4):
				var from := WHEEL + Vector2(-115 + i * 76, 0)
				back.emit(A.GOLD_FLOW, M.PULL, W.WHOLE, from, CHEST, Vector2(136, 48), .55, -1.57, i * .048, .39).bend = Vector2(42, 0)


func _pulse(started: float, duration: float) -> float:
	return 1.0 - smoothstep(0.0, duration, _clock - started)


func _draw_rear() -> void:
	if _wheel > .001:
		# Rotate in the plane of the floor. The hub stays under his feet.
		var shine := _pulse(_tick, .39)
		var scale_by := Vector2(1.0, .218) * (0.69 + 0.31 * _wheel + shine * .07)
		var plane := Transform2D(0, scale_by, 0, WHEEL)
		for i in range(4):
			var turn := i * PI * .5
			var center := Vector2(-108, -108).rotated(turn)
			var piece := plane * Transform2D(turn, center)
			var tint := Color(1.3, 1.16, .85, _wheel) if i < _turns else Color(.55, .47, .66, _wheel * .80)
			rear.draw_set_transform_matrix(piece)
			rear.draw_texture_rect_region(Paint.GEAR, Rect2(-108, -108, 216, 216), Paint.rect(A.GAUGE), tint)
			if i < _turns:
				rear.draw_texture_rect_region(Paint.IMPACTS, Rect2(-109, -109, 218, 218), Paint.rect(A.ARC), Color(1, 1, 1, _wheel))
		rear.draw_set_transform_matrix(plane * Transform2D(_angle, Vector2.ZERO))
		rear.draw_texture_rect_region(Paint.IMPACTS, Rect2(-174, -174, 348, 348), Paint.rect(A.SPIRAL), Color(1, 1, 1, _wheel))
		rear.draw_set_transform(Vector2.ZERO)
		var orbit := Vector2.from_angle(_angle) * 168 * scale_by
		Paint.stamp(rear, A.GLINT, WHEEL + orbit, Vector2(73, 49), _angle, _wheel)
	if _shell:
		_plates(rear, false)


# The remaining damage allowance comes straight from Hardened Shell's display
# counter. Its own reset opens the plates again, including on extra turns.
func _plates(canvas: Node2D, facing: bool) -> void:
	var hit := _pulse(_shiver, .32)
	var close := smoothstep(0.04, 1.0, _closed)
	var cover := maxf(close, hit * .92) if facing else 1.0
	if cover < .01:
		return
	var enter := smoothstep(0, .32, _shell_age)
	var side := -1.0 if facing else 1.0
	var spread := (1.0 - close) * (1.0 - .84 * hit)
	for i in range(3):
		var rim := i != 1
		var sway := sin(_clock * 2.25 + i * .62) * spread
		var x := (78.0 if rim else 106.0) + 9.0 * spread + 3.0 * sway
		var y := -196.0 + (i - 1) * (96.0 + 15.0 * spread)
		var center := Vector2(side * (x + (1.0 - cover * enter) * 37.0), y + 4.0 * sway)
		var tilt := side * ((i - 1) * (.15 * spread + .34 * (1.0 - enter)) + .025 * sway)
		var size := Vector2(72, 104) if rim else Vector2(41, 108)
		var alpha := enter * cover * (.74 + .24 * hit)
		canvas.draw_set_transform(center, tilt, Vector2(side, 1))
		canvas.draw_texture_rect_region(SHELL, Rect2(-size * .5, size), PLATES[i],
			Color(1.0 + .42 * hit, .86 + .28 * close, .91 + .22 * hit, alpha))
		canvas.draw_set_transform(Vector2.ZERO)
		var light := fposmod(_shell_age * .51 - i * .22, 1.0)
		var glint := center + Vector2(side * 8, lerpf(-40, 40, light))
		Paint.stamp(canvas, A.GLINT, glint, Vector2(29, 22) * (1.0 + hit), light * PI, alpha * sin(PI * light) * (.46 + .54 * hit))


func _pad_transform() -> Transform2D:
	var amount := smoothstep(0, 1, _pad)
	var center := PAD + Vector2.DOWN * (25.0 * (1.0 - amount))
	var board := PAD_PLANE.scaled(Vector2.ONE * amount)
	board.origin = center - board.basis_xform(Paint.rect(A.BASE).size * .5)
	return board


func _cap_transform(board: Transform2D, i: int, depth: float) -> Transform2D:
	var cap := CAP_AXES
	cap.origin = SOCKETS[i] + SOCKET_CORNER - cap.basis_xform(CAP_CORNER) + TRAVEL * depth
	return board * cap


func _key_contact(i: int) -> Vector2:
	return _cap_transform(_pad_transform(), i, 1.0) * CAP_SURFACE


func _draw_pad() -> void:
	var amount := smoothstep(0, 1, _pad)
	var board := _pad_transform()
	var base := Paint.rect(A.BASE)
	var fade := Color(Color.WHITE, smoothstep(0, .55, amount))
	draw_set_transform_matrix(board)
	draw_texture_rect_region(Paint.GEAR, Rect2(Vector2.ZERO, base.size), base, fade)
	for i in range(2):
		var t := _clock - _press[i]
		var lift := .095 if _last + 1 == _total else .066
		var depth := lerpf(.48, 1.0, smoothstep(0, .024, t)) * (1.0 - smoothstep(lift, .145, t))
		var cap := _cap_transform(board, i, depth)
		var src := Paint.rect(A.PINK_KEY if i == 0 else A.BLUE_KEY)
		draw_set_transform_matrix(cap)
		draw_texture_rect_region(Paint.GEAR, Rect2(Vector2.ZERO, src.size), src,
			Color(Color.WHITE * (1.0 + .36 * depth), fade.a))
		if depth > .01:
			Paint.stamp(self, A.GLINT, cap * CAP_SURFACE, Vector2(76, 39) * amount,
				t * 4, depth * amount)
	# Draw the original front lip over the skirts. Each key slides into its
	# well and disappears behind the same edge on every frame of the press.
	draw_set_transform_matrix(board)
	var lip := PackedVector2Array([Vector2(0, 229), Vector2(base.size.x, 155), base.size, Vector2(0, base.size.y)])
	var uv := PackedVector2Array()
	for point in lip:
		uv.append((base.position + point) / Paint.GEAR.get_size())
	draw_polygon(lip, PackedColorArray([fade]), uv, Paint.GEAR)
	draw_set_transform(Vector2.ZERO)


func _draw() -> void:
	if _shell:
		_plates(self, true)
	if _pad > .001:
		_draw_pad()
	if _active and _motion == "stream" and _phase == 1 and (_tap_index < 0 or _tap_index + 1 < _total):
		var high := (_tap_index + 1) % 2 == 0
		var at := Vector2(-157, -343) if high else Vector2(-157, -178)
		var t := clampf((_clock - _tap_time) / (_lead if _tap_index < 0 else .19), 0, 1)
		Paint.stamp(self, A.RIPPLE, at, Vector2.ONE * lerpf(111, 42, t), -t * 1.6, .78)
		Paint.stamp(self, A.GLINT, at, Vector2.ONE * (19 + 11 * t), t * 1.7, .95)
	var age := _clock - _guard
	if _guard > 0.0 and age < .90:
		var opening := 1.0 - pow(1.0 - minf(1.0, age / .30), 3.0)
		var fade := 1.0 - smoothstep(.43, .89, age)
		for i in range(3):
			var p := Vector2(-103 - 19 * sin(i * PI / 2), -290 + i * 84)
			p += Vector2(-52 + 23 * i, (i - 1) * 107) * (1 - opening)
			p.x -= (1.0 - fade) * 34
			var plate: int = A.PINK_PLATE if _shell or _motion == "shell" else A.ICE_PLATE
			Paint.stamp(self, plate, p, Vector2(80, 135) * (.70 + .30 * opening),
				-.42 + i * .29 + (1 - opening) * .61, fade * .88)
			Paint.stamp(self, A.GLINT, p + Vector2(8, -26 + 59 * opening), Vector2(66, 49), age * 2, fade * .83)
	if _active and _since < _lead:
		_draw_windup(_since / _lead)


func _draw_windup(t: float) -> void:
	var show := smoothstep(.05, .40, t)
	match _motion:
		"drop", "collapse":
			var red := _motion == "collapse"
			var focus := _hand + (Vector2(-17, -14) if red else Vector2.ZERO)
			var size := (46 + (98 if red else 55) * smoothstep(.11, .76, t)) * (1.0 - .19 * smoothstep(.77, .93, t))
			Paint.stamp(self, A.CUT if red else A.RIPPLE, focus, Vector2.ONE * size, t * 4, show * .91)
			Paint.stamp(self, A.GLINT, focus, Vector2.ONE * size * .62, -5 * t, show)
		"spin", "accelerate", "orbit", "cash_out":
			Paint.stamp(self, A.HUB, _hand, Vector2.ONE * (43 + 24 * t), _angle, show)
			Paint.stamp(self, A.ARC, _hand, Vector2.ONE * (101 + 48 * t), _angle * 1.8, show)
		"strike", "drive":
			Paint.stamp(self, A.PINK, _hand + Vector2(11, 0), Vector2(39 + t * 47, 39), -.03, show * .75)
		"cards", "unban":
			var count := 1 if _motion == "unban" else 4
			for i in range(count):
				var turn := (i - (count - 1) * .5) * .23 * show
				Paint.stamp(self, A.NOTE, _hand + Vector2(i * 10 - 16, -12), Vector2(48, 62), turn, show)
		"timing", "drain_energy", "buff":
			Paint.stamp(self, A.GLINT, _hand, Vector2.ONE * (39 + t * 44), t * PI, show)
