extends "res://Pippi/scenes/vfx/pippi_skill_ink.gd"

const Poses = preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const Machine = preload("res://Pippi/scenes/vfx/pippi_auto_machine.gd")
const Style = Poses.Style
const Cue = Poses.Cue
const CLAY := Color("#5e434b")
const PARCHMENT := Color("#e8c78f")
const MOSS := Color("#b9d3a8")
const ASH := Color("#a69fa5")
# Midtone, shade and highlight from the original map backgrounds and their combo colours.
const MAP_INK := {
	Style.CYCLE_HIT: [Color("#b63f3b"), Color("#704b4c"), Color("#dfd1c7")], # Home Run
	Style.SAVE_ME: [Color("#6486a2"), Color("#24384c"), Color("#bcc9d6")], # Tragedy
	Style.FURIOSO: [Color("#aa5744"), Color("#4f231e"), Color("#ddb06f")], # Wrath
	Style.DISCO: [Color("#6faed0"), Color("#90aa5e"), Color("#c9dbce")], # DISCO PRINCE
	Style.MY_LOVE: [Color("#dc503a"), Color("#952a1e"), Color("#edb8a4")], # Insane
	Style.SIDETRACKED: [Color("#7694c2"), Color("#5e567e"), Color("#efbe8d")], # Infinity Inside
	Style.TSUKINAMI: [Color("#a5c3da"), Color("#587b9d"), Color("#eac675")], # Nostalgia
	Style.UNFORGIVING: [Color("#708465"), Color("#34442d"), Color("#b3a489")], # Marathon
}
const SELECTORS := [Style.REPLAY, Style.BOX_SELECT, Style.DELETE_BEATMAP, Style.EZ_POWER, Style.SONG_SELECT,
	Style.COLLECTION, Style.SKIP_INTRO, Style.FURIOSO, Style.COMMUNITY]

var style := 0
var age := 0.0
var finished_at := -1.0
var last_cue := 0
var cue_counts := PackedInt32Array()
var is_accent := false
var _caster := Vector2.ZERO
var _floor := Vector2.ZERO
var _body: Node2D
var _beats: Array[Array] = []
var _machine: Machine
var _last_visual := 0.0
var _windowed := false

func begin(kind: int, body: Node2D, actor_at: Vector2) -> void:
	style = kind
	_body = body
	cue_counts.resize(Cue.size() + 1)
	_caster = to_local(actor_at)
	_floor = to_local(body.global_position)
	_windowed = kind in SELECTORS
	if style == Style.AUTO:
		_machine = Machine.new()
		_machine.name = &"AutoDealer"
		_machine.position = _floor + Vector2(162, -7)
		add_child(_machine)
	queue_redraw()

func accent(kind: int, cue: int, at: Vector2) -> void:
	style = kind
	is_accent = true
	cue_counts.resize(Cue.size() + 1)
	_caster = to_local(at)
	_floor = _caster + Vector2(0, 98)
	pulse(cue, at, true, 0)
	finish()

func pulse(cue: int, point: Vector2, has_point: bool, variant: int) -> void:
	if style == 0:
		return
	last_cue = cue
	cue_counts[cue] += 1
	if cue == Cue.QUEUE and is_instance_valid(_machine):
		_machine.advance(age)
		_machine.dispense()
		return
	var origin := to_local(point) if has_point else _caster
	# Keep rapid pulses legible, while fitting all simultaneous block or draw steps in a short window.
	var beat_at := age
	if cue in [Cue.GUARD, Cue.DRAW, Cue.EXHAUST]:
		var previous := -1.0
		for i in range(_beats.size() - 1, -1, -1):
			if int(_beats[i][0]) == cue:
				previous = float(_beats[i][1])
				break
		beat_at = minf(age + 0.38, maxf(age, previous + 0.028))
	_last_visual = maxf(_last_visual, beat_at + 0.56)
	_beats.append([cue, beat_at, origin, cue_counts[cue], variant])
	queue_redraw()

func finish() -> void:
	if finished_at >= 0.0:
		return
	finished_at = age
	if is_instance_valid(_machine):
		_machine.advance(age)
		_machine.stop()

func _process(delta: float) -> void:
	age += delta
	if style == 0:
		return
	if not is_accent and not is_instance_valid(_body):
		queue_free()
		return
	if is_instance_valid(_machine):
		_machine.advance(age)
	if finished_at >= 0:
		var end := maxf(1.28, maxf(finished_at + 0.49, _last_visual))
		if is_accent:
			end = _last_visual + 0.10
		if is_instance_valid(_machine):
			end = maxf(end, float(_machine.get("stopped_at")) + 0.86)
		if age >= end:
			queue_free()
			return
	while not _beats.is_empty() and float(_beats[0][1]) + 0.72 < age:
		_beats.pop_front()
	queue_redraw()

func _draw() -> void:
	if style == 0:
		return
	if not is_accent:
		var alpha := smoothstep(0.035, 0.18, age) * (1.0 - smoothstep(0.49, 1.13, age))
		if _windowed:
			alpha = smoothstep(0.04, 0.18, age) * (0.74 if finished_at < 0.0 else 1.0 - smoothstep(0.13, 0.56, age - finished_at))
		if alpha > 0.003:
			_draw_opening(Vector2(102, -147) + _floor, alpha * 0.91)
	for beat in _beats:
		var t := (age - float(beat[1])) / 0.56
		if t >= 0.0 and t < 1.0:
			_draw_beat(int(beat[0]), beat[2], t, int(beat[3]), int(beat[4]))

func _draw_opening(p: Vector2, a: float) -> void:
	var t := minf(age, 1.0)
	match style:
		Style.DEFEND:
			_guard(p + Vector2(-19, 20), t * 0.44, a, SILVER)
		Style.HAND_SPEED:
			_keyboard(p, a, t * 25.0)
		Style.WARMUP:
			_keyboard(p, a, t * 9.1)
			for i in range(3):
				var s := fposmod(t * 1.8 + i * 0.24, 1.0)
				_stroke(PackedVector2Array([p + Vector2(-25 + 21 * i, -12 - s * 38), p + Vector2(-17 + 21 * i, -30 - s * 38),
					p + Vector2(-23 + 21 * i, -46 - s * 38)]), Color(BRASS, (1.0 - s) * a), 2.6)
		Style.SPEED_CHANGE:
			_tempo(p + Vector2(-31, 0), a, 2, t)
		Style.REPLAY:
			_page(p + Vector2(48.0 - 77.0 * smoothstep(0.05, 0.50, t), -46), -0.26 - t * 0.32, Color(VIOLET, a))
			_arrow(p + Vector2(30, -12), p + Vector2(-46, -12), Color(VIOLET, a), 3.0)
		Style.MISS:
			var cross := p + Vector2(-14, -16 + 55.0 * t * t)
			for side in [-1, 1]:
				_line(cross + Vector2(-19, -18 * side).rotated(-t * 0.6), cross + Vector2(19, 18 * side).rotated(-t * 0.6),
					Color(RED, a * 0.84), 6.0)
			_chips(cross, t, Color(RED, a), 45.0, 6)
		Style.STACK:
			for i in range(3):
				_tile(p + Vector2(float(i) * 3, 35 - 21 * i), Color(SILVER, a * 0.37), -0.17)
		Style.BOX_SELECT:
			var size := Vector2(68, 44) * (0.42 + 0.58 * smoothstep(0.08, 0.38, t))
			_brackets(p, size, Color(SILVER, a))
			_needle(p + size * Vector2(1, -1), Color(CREAM, a))
		Style.PEN_DEFENSE:
			var reach := p + Vector2(24, -12)
			var guard_point := reach.lerp(_pen_tip(reach) + Vector2(3, 24), smoothstep(0.14, 0.29, t))
			_guard(guard_point, t * 0.37, a * 0.95, BRASS.lerp(SILVER, 0.48))
			_paint(Art.BRUSH, guard_point - Vector2(1, 20), Vector2(38, 12), Color(CREAM, a * 0.52), -0.7)
			_dust(p + Vector2(-111, 142), t, Color(PARCHMENT, a))
		Style.FLOW:
			var river := PackedVector2Array()
			for i in range(22):
				var u := float(i) / 21.0
				river.append(p + Vector2(192.0 * u - 80, sin(u * TAU - 0.25) * 36.0 + 47.0 * (1.0 - u)))
			_ribbon(river.slice(0, clampi(ceili(44 * t), 2, 22)), 10.0, Color(TEAL, a * 0.61), Color(SILVER, a * 0.93))
		Style.BONUS_PP:
			_ticket(p + Vector2(21, -63 + 38 * t), -0.20, a, TEAL)
			_star(p + Vector2(54, -78 + 32 * t), 12, Color(CREAM, a), 0.12)
		Style.LOW_AR:
			_low_ar(p + Vector2(-8, -5), 0.36 + t * 0.63, a * 0.64)
		Style.BREAK_SECTION:
			_seat_stone(_floor + Vector2(-57, -5), a)
			_plate(p + Vector2(-10, -17), Vector2(138, 9), Color(SHADOW, a), Color(MOSS, a * 0.54))
			for i in range(2):
				_rect(p + Vector2(-27 + i * 22, -65), Vector2(9, 25), Color(CREAM, a * 0.73))
			_disc(p + Vector2((1.0 - t) * 115 - 66, -17), 6, Color(MOSS, a))
		Style.DELETE_BEATMAP:
			_page(p + Vector2(37, -40), 0.15, Color(ASH, a))
			_line(p + Vector2(-1, -20), p + Vector2(67, -58), Color(RED, a), 6.0)
			_brackets(p + Vector2(37, -39), Vector2(41, 28), Color(RED, a * 0.81))
		Style.BOOKMARK:
			_bookmark(p + Vector2(37, -29), a, 1.0)
		Style.DOUBLETAP:
			for i in range(2):
				var point := p + Vector2(46 * i - 14, -12 - i * 22)
				var progress := clampf(t * 3.1 - i * 0.53, 0.0, 1.0)
				_note(point, 12.0 + 15.0 * (1.0 - progress), CREAM if i == 0 else PINK, a * (0.52 + 0.48 * progress))
		Style.EZ_POWER:
			for i in range(3):
				_shelf(p + Vector2(50 + (i - 1) * 51, -26 + abs(i - 1) * 16), i, Color(MOSS, a))
		Style.SONG_SELECT:
			_tracks(p + Vector2(39, -33), t, a, false)
		Style.COLLECTION:
			_plate(p + Vector2(50, -26), Vector2(98, 68), Color(CLAY, a), Color(PARCHMENT, a), -0.09)
			_plate(p + Vector2(29, -61), Vector2(44, 12), Color(CLAY, a), Color(PARCHMENT, a), -0.13)
			_bookmark(p + Vector2(58, -37), a, 0.62)
		Style.SALVAGE:
			for j in range(6):
				var heading := -PI * 0.94 + float(j) * 0.33
				var point := p + Vector2(0, 16) + Vector2.from_angle(heading) * (70.0 - 46.0 * ease(t, 0.46))
				_diamond(point, Vector2(11, 23), Color(TEAL.lerp(SILVER, j / 5.0), a * 0.73), heading)
		Style.SKIP_INTRO:
			_tracks(p + Vector2(48, 9), t, a, true)
		Style.CAMP_OVERTIME:
			_ticket(p + Vector2(23, -41), -0.30 + t * 0.30, a, BRASS)
			var ember := 12.0 * sin(t * PI) + 8.0
			_star(p + Vector2(29, -79), ember, Color(CREAM, a), -0.08)
		Style.HIT_300:
			_grade(p + Vector2(38, -12), a, true)
		Style.CYCLE_HIT:
			_loop_arrows(p + Vector2(30, 3), t, a * 0.68)
		Style.SAVE_ME:
			var wave := PackedVector2Array()
			for i in range(19):
				var u := i / 18.0
				wave.append(p + Vector2(u * 114 - 49, -13 + 21 * sin(u * TAU + t * 5.0)))
			_ribbon(wave, 6.0, Color(MAP_INK[style][1], a * 0.84), Color(_tint(), a * 0.92))
			for i in [2, 6, 10, 14]:
				_note(wave[i], 7.0 + i * 0.38, _tint(), a * (0.44 + 0.48 * sin(PI * (t + float(i) / 18.0))))
			_page(wave[-1] - Vector2(8, 8), -t * 0.85, Color(MAP_INK[style][2], a), 25, 36)
		Style.DOUBLE_TIME:
			_tempo(p + Vector2(-10, 1), a, 4, t)
		Style.RELAX:
			for i in range(3):
				_page(p + Vector2(18 + i * 31, -40 - sin(t * 5.5 + i * 0.8) * 11.0), -0.18 + 0.11 * i, Color(VIOLET, a * 0.64))
		Style.FURIOSO:
			for i in range(4):
				var aim := -2.58 + 0.46 * i
				var point := p + Vector2(36, -14) + Vector2.from_angle(aim) * (60.0 + t * 14.0)
				var edge := Color(_tint().lerp(MAP_INK[style][2], i / 4.0), a * (0.66 + i * 0.075))
				_paint(Art.BRUSH, point + Vector2(3, 20), Vector2(51, 11), edge, aim + 0.73)
				_page(point, aim + PI * 0.5, edge, 25, 38)
		Style.COMMUNITY:
			for i in range(5):
				var center := p + Vector2(6 + i * 40, -89 - 21 * sin(i * PI / 4.0))
				_plate(center, Vector2(34, 25), Color(SHADOW, a * 0.91), Color(TEAL.lerp(PINK, i / 4.0), a), -0.06)
				_star(center, 9, Color(CREAM, a), i * 0.28)
		Style.CINEMA:
			_seat_stone(_floor + Vector2(-57, -5), a)
			_curtain(_floor + Vector2(2, -150), t, a)
		Style.NO_FAIL:
			_lantern(p + Vector2(-1, -5), t, a)
		Style.SCORE_V2:
			_grade(p + Vector2(27, -31), a, false)
			_ticket(p + Vector2(59, -52), -0.09, a * 0.90, BRASS)
		Style.DISCO:
			_disco(p + Vector2(42, -149), t, a)
		Style.MY_LOVE:
			_petals(p + Vector2(-54, 33), t * 0.44, 0, a)
		Style.SIDETRACKED:
			_side_stream(_floor + Vector2(0, -145), t, a)
		Style.TSUKINAMI:
			_ritual(_floor + Vector2(38, -12), t, a)
		Style.UNFORGIVING:
			_hush(p + Vector2(-13, 8), t, a)

func _draw_beat(cue: int, at: Vector2, t: float, order: int, variant: int) -> void:
	var alpha := (1.0 - smoothstep(0.14, 1.0, t)) * smoothstep(0.0, 0.11, t)
	match cue:
		Cue.GUARD:
			match style:
				Style.STACK:
					_tile(_floor + Vector2(95 + order % 2 * 12, -49 - (order - 1) % 5 * 21 + 25.0 * (1.0 - t)), Color(SILVER, alpha), -0.16)
				Style.MY_LOVE:
					_petals(at + Vector2(34, 2), t, order, alpha)
				Style.SIDETRACKED:
					var side := -1.0 if order % 2 == 1 else 1.0
					var hue: Color = MAP_INK[style][0 if side < 0 else 2]
					_guard(_floor + Vector2(side * 98, -122), t, alpha, hue, side)
				Style.CINEMA:
					_chips(_floor + Vector2(105, -27), t, Color(BRASS, alpha), 92.0, 10)
				Style.PEN_DEFENSE, Style.SALVAGE:
					if is_accent:
						_followup(at, t, alpha, false)
					elif style == Style.PEN_DEFENSE:
						_chips(_pen_tip(at + Vector2(63, 5)), t, Color(CREAM, alpha * 0.71), 41.0, 7)
					else:
						_guard(at + Vector2(63, 12), t, alpha, _tint())
				Style.UNFORGIVING:
					_hush(at + Vector2(54, 8), t, alpha)
				_:
					_guard(at + Vector2(55 + (order - 1) % 4 * 8, 12), t, alpha, _tint())
		Cue.TEMPO:
			if style == Style.COLLECTION and is_accent:
				_bookmark(at + Vector2(55.0, -18.0 - t * 43.0), alpha, 0.92)
			var origin := _floor + Vector2(60.0 + (order - 1) % 6 * 13, -177.0)
			_diamond(origin + Vector2(19, -80) * t, Vector2(6, 16) * (1.0 - 0.45 * t), Color(_tint(), alpha), 0.33)
			_line(origin + Vector2(0, -47 * t), origin + Vector2(13, -65 * t), Color(CREAM, alpha * 0.65), 2.4)
		Cue.DRAW, Cue.SELECT, Cue.QUEUE:
			_card_move(cue, at, t, order, variant, alpha)
		Cue.EXHAUST:
			var x := _floor + Vector2(99 + (order - 1) % 3 * 39, -165)
			_page(x + Vector2(9, 26) * t, t * 1.05, Color(ASH.lerp(RED, t), alpha * (1.0 - t)))
			_chips(x, t, Color(RED.lerp(CREAM, t), alpha), 92.0, 12)
		Cue.EFFECT, Cue.RESCUE:
			_followup(at, t, alpha, cue == Cue.RESCUE)
		Cue.HEAL:
			var hue: Color = MAP_INK[style][1] if style == Style.DISCO else MOSS
			for i in range(3):
				var x := at + Vector2(-37 + 35 * i, -16 - t * 55 + 12 * sin(i + t * 3.6))
				_line(x - Vector2(0, 7), x + Vector2(0, 7), Color(hue, alpha * 0.92), 2.7)
				_line(x - Vector2(7, 0), x + Vector2(7, 0), Color(hue, alpha * 0.92), 2.7)
			_chips(at, t, Color(hue, alpha * 0.76), 72.0, 8)
		Cue.PAY:
			_ticket(at + Vector2(29, -49.0 * t), -0.46 + 0.57 * t, alpha, BRASS if style == Style.SCORE_V2 else TEAL)
			_chips(at, t, Color(CREAM, alpha), 77.0, 12)

func _tint() -> Color:
	if MAP_INK.has(style):
		return MAP_INK[style][0]
	match style:
		Style.DEFEND, Style.STACK, Style.BREAK_SECTION:
			return SILVER
		Style.BONUS_PP, Style.FLOW, Style.SALVAGE:
			return TEAL
		Style.PEN_DEFENSE, Style.BOOKMARK, Style.CAMP_OVERTIME, Style.NO_FAIL, Style.SCORE_V2:
			return BRASS
		Style.HAND_SPEED, Style.DOUBLETAP:
			return PINK
	return VIOLET

func _card_move(cue: int, at: Vector2, t: float, order: int, variant: int, a: float) -> void:
	var x := (order - 1) % 6
	var from := _floor + Vector2(62 + 24 * x, -161 + (x % 2) * 17)
	var to := _floor + Vector2(37 + x * 8, -275 + (x % 3) * 14)
	if cue == Cue.SELECT:
		from = _floor + Vector2(167 + (variant % 3) * 26, -195)
		to = _floor + Vector2(67, -176)
	elif cue == Cue.QUEUE:
		from = _floor + Vector2(82 + (x % 4) * 17, -146)
		to = at if at != _caster else from + Vector2(142, -52)
		to = from.lerp(to, 0.29)
	var point := from.lerp(to, ease(t, 0.6)) - Vector2(0, 43.0 * sin(t * PI))
	_page(point, -0.20 + (x % 3 - 1) * 0.24 + t * 0.45, Color(_tint(), a * 0.92), 32.0, 46.0)
	if cue != Cue.DRAW:
		_chips(point, t, Color(CREAM, a), 53.0, 5)
	if cue == Cue.SELECT:
		_brackets(point, Vector2(25, 31), Color(TEAL, a))

func _followup(at: Vector2, t: float, a: float, rescue: bool) -> void:
	match style:
		Style.PEN_DEFENSE:
			_guard(at + Vector2(91, 12), t, a, BRASS)
			_chips(at + Vector2(70, 23), t, Color(CREAM, a), 117.0, 13)
		Style.LOW_AR:
			_low_ar(at, t, a)
		Style.BOOKMARK:
			_bookmark(at + Vector2(33, -31 - 19 * t), a, 0.75)
			_chips(at, t, Color(RED, a), 82.0, 8)
		Style.CYCLE_HIT:
			_loop_arrows(at, t, a)
		Style.DOUBLETAP:
			for i in range(2):
				_diamond(at + Vector2(16 + 25 * i, -37 - 30 * t), Vector2(8, 22), Color(CREAM, a), 0.20)
		Style.COLLECTION:
			_bookmark(at + Vector2(26, -26), a, 0.86)
		Style.SALVAGE:
			_guard(at + Vector2(36, 8), t, a, TEAL)
		Style.CINEMA:
			if is_accent:
				_curtain(at, t, a * 0.69)
			else:
				_chips(at + Vector2(92, 20), t, Color(_tint(), a), 88.0, 10)
		Style.UNFORGIVING:
			_chips(at + Vector2(52, 24), t, Color(MAP_INK[style][2], a), 67.0, 8)
		Style.SIDETRACKED:
			var clasp := at + Vector2(68, -27 - 23 * t)
			_tile(clasp, Color(MAP_INK[style][2], a * 0.89), 0.20)
			_note(clasp, 13, MAP_INK[style][0], a)
		Style.NO_FAIL:
			_lantern(at, t, a)
			if rescue:
				_chips(at, t, Color(CREAM, a), 96.0, 12)
		Style.TSUKINAMI:
			_ritual(_floor + Vector2(30, -4), t, a)
		_:
			_disperse(at, t, Color(_tint(), a))

func _keyboard(p: Vector2, a: float, beat: float) -> void:
	if not _paint(Art.KEYPAD, p + Vector2(9, 32), Vector2(95, 44), Color(Color.WHITE, a), -0.07):
		_plate(p + Vector2(9, 34), Vector2(90, 38), Color(SHADOW, a), Color(CLAY.lightened(0.30), a), -0.12)
	var index := floori(beat) % 2
	var center := p + Vector2(-11 + index * 37, 26 - index * 5)
	_note(center, 9, BRASS if style == Style.WARMUP else PINK, a * (1.0 - fposmod(beat, 1.0)))

func _pen_tip(fallback: Vector2) -> Vector2:
	if is_instance_valid(_body):
		var stylus := _body.get_node_or_null("Stylus") as Node2D
		if stylus != null and stylus.visible:
			return to_local(stylus.to_global(stylus.get("nib")))
	return fallback

func _tempo(p: Vector2, a: float, spacing: int, t: float) -> void:
	for rail in range(2):
		var start := p + Vector2(-43, rail * 29)
		_line(start, start + Vector2(178, -65), Color(PARCHMENT, a * 0.66), 2.4)
		for i in range(6):
			var u := i / 5.0 if spacing == 4 else pow(i / 5.0, 0.61)
			var x := start + Vector2(178, -65) * u
			var on := absf(t * 1.55 - u - rail * 0.16) < 0.10
			_note(x, 10.0 if on else 5.5, CREAM if on else (TEAL if rail == 0 else PINK), a * (0.99 if on else 0.54))

func _guard(p: Vector2, t: float, a: float, ink: Color, direction := 1.0) -> void:
	var bulge := 24.0 + 17.0 * t
	var height := 54.0 + 13.0 * t
	var hue := Color.WHITE.lerp(ink, 0.73)
	var rim_at := p + Vector2(direction * (7.0 + bulge * 0.36), -1)
	if _paint(Art.MICA, rim_at, Vector2(45.0 + t * 16.0, height * 2.0),
		Color(hue, a * 0.87), direction * 0.10, direction < 0.0):
		_chips(rim_at + Vector2(direction * 15, 10), t, Color(ink, a), 53, 7)
		return
	var rim := PackedVector2Array()
	for i in range(19):
		var angle := lerpf(-PI * 0.50, PI * 0.50, i / 18.0)
		rim.append(p + Vector2(direction * (8 + cos(angle) * bulge), sin(angle) * height))
	var veil := rim.duplicate()
	veil.append(p - Vector2(direction * 21.0, 0))
	_poly(veil, Color(ink, a * 0.37))
	_ribbon(rim, 5.0, Color(ink, a * 0.82), Color(CREAM, a * 0.92))
	_diamond(p + Vector2(direction * (bulge + 9.0), 0), Vector2(5, 12), Color(CREAM, a))
	_chips(p + Vector2(direction * bulge, 11), t, Color(ink, a), 65.0, 6)

func _tile(p: Vector2, ink: Color, angle: float) -> void:
	if _paint(Art.SLATE, p, Vector2(82, 24), Color(Color.WHITE.lerp(ink, 0.62), ink.a), angle):
		return
	_plate(p + Vector2(4, 6), Vector2(83, 23), Color(SHADOW, ink.a), Color(ASH, ink.a * 0.49), angle)
	_plate(p, Vector2(83, 20), Color(CLAY.lerp(ink, 0.72), ink.a * 0.85), Color(ink, ink.a), angle)
	_line(p + Vector2(-34, 0).rotated(angle), p + Vector2(29, 0).rotated(angle), Color(CREAM, ink.a * 0.46), 1.9)

func _brackets(p: Vector2, size: Vector2, ink: Color) -> void:
	for side in [-1, 1]:
		for row in [-1, 1]:
			var edge := p + Vector2(side, row) * size
			_stroke(PackedVector2Array([edge - Vector2(side * 18, 0), edge, edge - Vector2(0, row * 17)]), ink, 3.4)

func _needle(p: Vector2, ink: Color) -> void:
	_diamond(p, Vector2(9, 16), Color(SHADOW, ink.a), -0.46)
	_diamond(p, Vector2(5, 11), ink, -0.46)

func _arrow(from: Vector2, to: Vector2, ink: Color, thick: float) -> void:
	_line(from, to, ink, thick)
	var shaft := (to - from).normalized()
	for angle in [-0.50, 0.50]:
		_line(to, to - shaft.rotated(angle) * 22.0, ink, thick)

func _ticket(p: Vector2, angle: float, a: float, ink: Color) -> void:
	if _paint(Art.TICKET, p, Vector2(58, 29), Color(Color.WHITE.lerp(ink, 0.32), a), angle):
		return
	_plate(p, Vector2(62, 27), Color(ink.darkened(0.60), a), Color(CREAM, a), angle)
	for i in range(5):
		_line(p + Vector2(-24 + i * 7, -7).rotated(angle), p + Vector2(-24 + i * 7, 7).rotated(angle), Color(ink, a), 1.8)
	_star(p + Vector2(18, 0).rotated(angle), 8.0, Color(CREAM, a), angle)

func _low_ar(p: Vector2, t: float, a: float) -> void:
	for i in range(3):
		var radius := 15.0 + 16.0 * i + 38.0 * (1.0 - t)
		_arc(p + Vector2(7 * i, 4 * i), radius, -1.91 + i * 0.11, 2.39 - i * 0.09,
			Color(VIOLET.lerp(ASH, i / 3.0), a * (0.92 - i * 0.14)), 2.2)
	_note(p, 13.5, VIOLET, a * 0.87)

func _bookmark_tail(p: Vector2, a: float, s: float) -> void:
	_poly(PackedVector2Array([p + Vector2(-9, 12) * s, p + Vector2(10, 12) * s, p + Vector2(10, 52) * s,
		p + Vector2(1, 43) * s, p + Vector2(-14, 53) * s]), Color(RED.darkened(0.23), a))

func _bookmark(p: Vector2, a: float, s: float) -> void:
	_bookmark_tail(p, a, s)
	_disc(p, 17.0 * s, Color(CLAY, a))
	_disc(p - Vector2(1, 2), 13.5 * s, Color(RED, a))
	_diamond(p - Vector2(0, 2), Vector2(5, 8) * s, Color(CREAM, a))

func _shelf(p: Vector2, i: int, ink: Color) -> void:
	_plate(p + Vector2(0, 7), Vector2(36, 10), Color(SHADOW, ink.a), Color(PARCHMENT, ink.a))
	_page(p - Vector2(0.0, 11.0), (i - 1) * 0.15, ink, 24.0, 33.0)

func _tracks(p: Vector2, t: float, a: float, skip: bool) -> void:
	for i in range(3):
		var center := p + Vector2(-11 + 11 * i, 22 * i - 22)
		var width := (169.0 if i == 1 else 131.0)
		_plate(center, Vector2(width, 14), Color(CLAY, a * 0.84), Color(VIOLET if i == 1 else ASH, a * 0.72))
	if skip:
		_arrow(p + Vector2(-67 + 87 * t, 0), p + Vector2(-17 + 87 * t, 0), Color(CREAM, a), 4.0)
	else:
		_diamond(p + Vector2(-63, -2), Vector2(7, 12), Color(CREAM, a))

func _grade(p: Vector2, a: float, high: bool) -> void:
	_plate(p, Vector2(83, 54), Color(CLAY, a * 0.95), Color(CREAM, a), -0.10)
	var text_ink := TEAL if high else BRASS
	var rows := ["111 111 111", "001 101 101", "111 101 101", "001 101 101", "111 111 111"] if high else ["111 111", "100 001", "111 111", "001 100", "111 111"]
	for y in range(5):
		var row: String = rows[y]
		for x in range(row.length()):
			if row[x] == "1":
				_rect(p + Vector2((x - row.length() / 2.0) * 5.3, (y - 2.5) * 5.7), Vector2(5.0, 5.3), Color(text_ink, a))
	_star(p + Vector2(38, -23), 14.0, Color(CREAM, a), -0.22)

func _note(p: Vector2, radius: float, hue: Color, a: float) -> void:
	if a <= 0.005:
		return
	_disc(p, radius + 1.2, Color(SHADOW, a * 0.85))
	_disc(p, radius * 0.83, Color(hue.darkened(0.42), a * 0.84))
	_arc(p, radius, -2.88, 2.73, Color(hue.lightened(0.19), a * 0.92), 1.65)
	_paint(Art.BRUSH, p + Vector2(-radius * 0.12, -radius * 0.63), Vector2(radius * 1.08, radius * 0.39),
		Color(hue.lightened(0.46), a * 0.67), -0.19)

func _loop_arrows(p: Vector2, t: float, a: float) -> void:
	var colors: Array = MAP_INK[Style.CYCLE_HIT]
	for i in range(2):
		var angle := i * PI - 1.1 + t * 2.6
		var point := p + Vector2.from_angle(angle) * 47.0
		var ink := Color(colors[0 if i == 0 else 2], a * 0.83)
		_arc(p, 47.0, angle - 1.28, angle, Color(colors[1], a * 0.60), 3.8)
		_arc(p, 46.8, angle - 1.13, angle - 0.11, Color(colors[2], a * 0.64), 1.4)
		var tangent := Vector2.from_angle(angle + PI * 0.5)
		_paint(Art.BRUSH, point - tangent * 14.0, Vector2(38, 12), ink, tangent.angle())
		var head := point + tangent * 9.0
		_poly(PackedVector2Array([head, point - tangent * 8.0 + tangent.orthogonal() * 6.0,
			point - tangent * 6.0, point - tangent * 11.0 - tangent.orthogonal() * 6.0]), ink)
		_note(p + Vector2.from_angle(angle - 0.89) * 47.0, 5.5, colors[2], a * 0.67)

func _seat_stone(p: Vector2, a: float) -> void:
	var level := smoothstep(0.09, 0.25, age) * (1.0 - smoothstep(0.82, 1.04, age))
	if _paint(Art.SEAT, p + Vector2(1, -31), Vector2(73, 64), Color(Color.WHITE, level * a)):
		return
	var path := PackedVector2Array([p + Vector2(-32, 0), p + Vector2(-35, -29), p + Vector2(-19, -43),
		p + Vector2(24, -47), p + Vector2(40, -32), p + Vector2(39, 0)])
	_poly(path, Color(CLAY, level * a * 0.89))
	_stroke(path.slice(0, 5), Color(ASH, level * a * 0.65), 2.2)
	_line(p + Vector2(-28, -30), p + Vector2(31, -34), Color(ASH, level * a * 0.40), 1.7)

func _curtain(p: Vector2, t: float, a: float) -> void:
	var unfold := smoothstep(0.0, 0.48, t)
	var spread := lerpf(93.0, 133.0, unfold)
	var cloth := Color("#c6a59a")
	for side in [-1, 1]:
		var center := p + Vector2(side * spread, -13)
		var panel_size := Vector2(87.0 - unfold * 16.0, 153.0)
		if not _paint(Art.CURTAIN, center, panel_size, Color(cloth, a * 0.91), side * -0.035, side > 0):
			_line(center + Vector2(0, -73), center + Vector2(side * 11, 59), Color(cloth, a * 0.66), 4.2)
		_chips(center + Vector2(-side * 26, 52), t, Color(BRASS, a * 0.53), 56.0, 8)

func _hush(p: Vector2, t: float, a: float) -> void:
	var ink: Array = MAP_INK[Style.UNFORGIVING]
	var radius := 41.0 + 27.0 * (1.0 - t)
	for side in [-1, 1]:
		var center := p + Vector2(side * radius, 11 + 19 * t)
		_paint(Art.MICA, center, Vector2(36 + 14 * t, 96.0 + 12 * t), Color(ink[0], a * 0.75), side * 0.25, side < 0)
		_paint(Art.BRUSH, center + Vector2(side * 13, 55), Vector2(63, 13), Color(ink[1], a * 0.72), side * 0.13, side < 0)
	_chips(p, t, Color(ink[2], a * 0.72), 74.0, 9)

func _lantern(p: Vector2, t: float, a: float) -> void:
	var center := p + Vector2(0, -13 * t)
	if _paint(Art.LANTERN, center, Vector2(40, 55), Color(Color.WHITE, a), 0.12 * sin(t * 7.4)):
		_paint(Art.FLECKS, center + Vector2(5, -21 - 9 * t), Vector2(39, 29), Color(BRASS, a * 0.45))
		return
	_plate(center + Vector2(0, 6), Vector2(33, 42), Color(CLAY, a), Color(BRASS, a), 0.12)
	_diamond(center + Vector2(0, 4), Vector2(7, 15) * (1.0 + 0.14 * sin(t * 14.0)), Color(CREAM, a), 0.07)
	_arc(center - Vector2(0, 15), 9.0, -PI, 0.0, Color(PARCHMENT, a), 2.5)

func _disco(p: Vector2, t: float, a: float) -> void:
	var colors: Array = MAP_INK[Style.DISCO]
	var at := p + Vector2(sin(t * 5.0) * 11.0, 2.0)
	if not _paint(Art.MIRROR, at, Vector2(48, 50), Color(Color.WHITE.lerp(colors[0], 0.28), a), sin(t * 6.2) * 0.08):
		_disc(at, 22, Color(colors[0], a))
	for i in range(5):
		var heading := (i * TAU / 5.0) + t * 2.4
		var ray := Vector2.from_angle(heading)
		var color := Color(colors[i % 3], a * (0.58 + i % 2 * 0.15))
		_paint(Art.BRUSH, at + ray * (34 + (i % 2) * 13), Vector2(23, 9), color, heading)
		_diamond(at + ray * (46 + (i % 2) * 13), Vector2(2.5, 4.5), color, heading)

func _petals(p: Vector2, t: float, index: int, a: float) -> void:
	var inks: Array = MAP_INK[Style.MY_LOVE]
	for i in range(2 if index > 0 else 5):
		var angle := -2.86 + fposmod(index * 1.31 + i * 0.67, 2.67)
		var ray := Vector2.from_angle(angle)
		var q := p + ray * (26.0 + (52.0 + 7 * (i % 4)) * t) + Vector2(0, 19.0 * t * t)
		var size := Vector2(14.0 + i % 2 * 3, 29.0) * (1.0 - t * 0.49)
		var color := Color(inks[0].lerp(inks[2], i % 2 * 0.48), a * 0.91)
		if not _paint(Art.PETAL, q, size, color, angle + t * 0.83):
			_diamond(q, size * 0.43, color, angle + t * 0.83)

func _side_stream(p: Vector2, t: float, a: float) -> void:
	var hues: Array = MAP_INK[Style.SIDETRACKED]
	for row in range(2):
		var origin := p + Vector2(-110 + row * 180, row * 24)
		var path := PackedVector2Array()
		for i in range(13):
			path.append(origin + Vector2(i * 6.5, sin(i * 0.18) * (-24 if row == 0 else 27)))
		_ribbon(path, 4.8, Color(hues[1], a * 0.72), Color(hues[row * 2], a * 0.78))
		for i in [2, 6, 10]:
			var glow := sin(PI * fposmod(t * 1.7 + i * 0.075 + row * 0.28, 1.0))
			_note(path[i], 6.0 + glow * 3.5, hues[row * 2], a * (0.46 + glow * 0.42))

func _ritual(p: Vector2, t: float, a: float) -> void:
	var hues: Array = MAP_INK[Style.TSUKINAMI]
	var ring := _circle_path(p, Vector2(76, 22), -PI * 0.8)
	var curve := ring.slice(0, clampi(ceili(t * 123.0), 2, ring.size()))
	_ribbon(curve, 3.2, Color(hues[1], a * 0.87), Color(hues[0], a * 0.92))
	_stroke(_circle_path(p, Vector2(57, 14)), Color(hues[2], a * 0.46), 1.25)
	for i in range(3):
		var point := p + Vector2.from_angle(-2.9 + i * 1.04) * Vector2(70, 20)
		var rise := maxf(0.0, t - i * 0.15)
		_note(point - Vector2(0, rise * (21 + i * 9)), 6.0 + i * 0.6, hues[2], a * 0.68)

func _disperse(p: Vector2, t: float, ink: Color) -> void:
	_chips(p, t, ink, 95.0, 10)
	_arc(p, 12.0 + 36.0 * t, -2.7, 1.7, ink, 2.6)
