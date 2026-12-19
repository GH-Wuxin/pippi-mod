extends "res://Pippi/scenes/vfx/pippi_skill_ink.gd"

const BrushLayer := preload("res://Pippi/scenes/vfx/pippi_deck_particles.gd")
const Accents := preload("res://Pippi/scenes/vfx/pippi_skill_accents.gd")
const DeckArt := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const Poses = preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const Machine = preload("res://Pippi/scenes/vfx/pippi_auto_machine.gd")
const Pigment = preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Painting = preload("res://Pippi/scenes/vfx/pippi_skill_painting.gd")
const Instruments = preload("res://Pippi/scenes/vfx/pippi_tempo_instruments.gd")
const ChoiceProps = preload("res://Pippi/scenes/vfx/pippi_selection_props.gd")
const BeatmapArt = preload("res://Pippi/scenes/vfx/pippi_beatmap_skill_art.gd")
const Props = preload("res://Pippi/scenes/vfx/pippi_skill_props.gd")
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
# Guard, tempo, draw, select, exhaust, queue, effect, heal, pay, rescue and energy.
const PULSE_TIME := [0.0, 0.43, 0.45, 0.53, 0.55, 0.45, 0.47, 0.59, 0.66, 0.62, 0.68, 0.44]
const PULSE_SPACING := [0.0, 0.075, 0.06, 0.068, 0.08, 0.08, 0.054, 0.05, 0.08, 0.08, 0.08, 0.065]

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
var _cue_times := PackedFloat32Array()
var _first_cues := PackedFloat32Array()
var _machine: Machine
var _last_visual := 0.0
var _windowed := false
var _windup := 0.55
var _front_paint := BrushLayer.new()
var _back_paint: BrushLayer
var _pigment: Node2D
var _rear_pigment: Node2D
var _guard_tip := Vector2.INF
var _input_pads := PackedVector2Array()
var _pad_times := PackedFloat32Array([-5.0, -5.0])
var _last_pad := -1
var _instrument := Vector2.ZERO
var _wheel_bpm := 120.0
var _tempo_goal := 120.0
var _wheel_angle := -1.5
var _warm_press := -5.0
var _redirect_path := PackedVector2Array()
var _relax_cup := Vector2.ZERO
var _relax_parked := false

func _ready() -> void:
	super._ready()
	_pigment = Pigment.layer(self, _draw_pigment)
	_pigment.show_behind_parent = true
	add_child(_front_paint)

func set_back_layer(layer: Node) -> void:
	if layer is Node2D:
		_rear_pigment = Pigment.layer(layer, _draw_ground)
		_rear_pigment.global_transform = global_transform
		_back_paint = BrushLayer.new()
		_rear_pigment.add_child(_back_paint)

func begin(kind: int, body: Node2D, actor_at: Vector2, bpm := 120) -> void:
	style = kind
	_body = body
	cue_counts.resize(Cue.size() + 1)
	_cue_times.resize(Cue.size() + 1)
	_cue_times.fill(-1.0)
	_first_cues.resize(Cue.size() + 1)
	_caster = to_local(actor_at)
	_floor = to_local(body.global_position)
	var rear := _back_paint if is_instance_valid(_back_paint) else _front_paint
	Accents.opening(_front_paint, rear, kind, _floor)
	_windowed = kind in SELECTORS
	_windup = Poses.skill_duration(kind)
	_wheel_bpm = float(bpm if bpm > 0 else 120)
	_tempo_goal = _wheel_bpm
	_instrument = _floor + Vector2(87, -126)
	_relax_cup = _floor + Vector2(52, -79)
	if kind == Style.WARMUP:
		var keys: PackedVector2Array = body.hand_speed_pads()
		if keys.size() == 2:
			_instrument = to_local(keys[0])
	if style == Style.AUTO:
		_machine = Machine.new()
		_machine.name = &"AutoDealer"
		var sole := to_local(_body.pedal_anchor())
		_machine.position = sole - Vector2(Machine.PEDAL_X, Machine.REST_SURFACE + Machine.PEDAL_TRAVEL)
		add_child(_machine)
	queue_redraw()

func accent(kind: int, cue: int, at: Vector2) -> void:
	style = kind
	is_accent = true
	cue_counts.resize(Cue.size() + 1)
	_cue_times.resize(Cue.size() + 1)
	_cue_times.fill(-1.0)
	_first_cues.resize(Cue.size() + 1)
	_caster = to_local(at)
	_floor = _caster + Vector2(0, 98)
	pulse(cue, at, true, 0)
	finish()

func redirect(from: Vector2, to: Vector2) -> void:
	accent(Style.CYCLE_HIT, Cue.EFFECT, to)
	_redirect_path = PackedVector2Array([to_local(from), to_local(to)])


func pulse(cue: int, point: Vector2, has_point: bool, variant: int) -> void:
	if style == 0 or cue <= 0 or cue >= cue_counts.size():
		return
	last_cue = cue
	cue_counts[cue] += 1
	if cue == Cue.QUEUE and is_instance_valid(_machine):
		_machine.dispense()
		return
	var origin := to_local(point) if has_point else _caster
	# A burst keeps its order even when the game settles several effects on the same frame.
	var spacing := 0.031 if style == Style.MY_LOVE and cue == Cue.GUARD else float(PULSE_SPACING[cue])
	var ready_at := age if is_accent else maxf(age, Poses.cue_start(style, cue))
	var window := 0.64 if style == Style.MY_LOVE and cue == Cue.GUARD else 0.44
	var beat_at := minf(ready_at + window, maxf(ready_at, _cue_times[cue] + spacing))
	_cue_times[cue] = beat_at
	if cue_counts[cue] == 1:
		_first_cues[cue] = beat_at
	_last_visual = maxf(_last_visual, beat_at + float(PULSE_TIME[cue]))
	_beats.append([cue, beat_at, origin, cue_counts[cue], variant, false])
	queue_redraw()

func finish() -> void:
	if finished_at >= 0.0:
		return
	finished_at = age
	if is_instance_valid(_machine):
		_machine.stop()

func _process(delta: float) -> void:
	if finished_at < 0.0:
		delta *= float(get_meta("pippi_motion_rate", 1.0))
	age += delta
	if style == 0:
		return
	if not is_accent and not is_instance_valid(_body):
		queue_free()
		return
	if is_instance_valid(_machine):
		var sole: Vector2 = _body.pedal_sole()
		_machine.advance(age, _machine.to_local(sole) if sole.is_finite() else Vector2.INF)
	if not is_accent:
		if style in [Style.DEFEND, Style.PEN_DEFENSE]:
			var tip: Vector2 = _body.guard_tip(style)
			if tip.is_finite():
				_guard_tip = to_local(tip)
		elif style == Style.HAND_SPEED:
			_update_input_pads()
		elif style == Style.WARMUP:
			if _warm_press < 0.0 and _body.striking_key(Style.WARMUP) == 0:
				_warm_press = age
		elif style in [Style.SPEED_CHANGE, Style.LOW_AR, Style.SONG_SELECT, Style.DOUBLETAP, Style.REPLAY,
				Style.EZ_POWER, Style.SKIP_INTRO, Style.COLLECTION, Style.CAMP_OVERTIME, Style.CYCLE_HIT, Style.BREAK_SECTION,
				Style.FURIOSO, Style.MY_LOVE, Style.BONUS_PP, Style.BOOKMARK, Style.RELAX, Style.COMMUNITY]:
			var hand: Vector2 = _body.skill_hand(style)
			if hand.is_finite():
				_instrument = to_local(hand)
			if style == Style.SPEED_CHANGE:
				_update_tempo(delta)
			elif style == Style.RELAX:
				var on_coaster := not hand.is_finite() or cue_counts[Cue.QUEUE] > 0
				var parked := _floor + Vector2(67, -29)
				var target := parked if on_coaster else _instrument
				_relax_cup = _relax_cup.lerp(target, 1.0 - exp(-delta * 21.0))
				_relax_parked = on_coaster and _relax_cup.distance_squared_to(parked) < 120.0
	if finished_at >= 0:
		var end := maxf(_windup + 0.46, maxf(finished_at + 0.38, _last_visual + 0.06))
		if is_accent:
			end = _last_visual + 0.10
		if is_instance_valid(_machine):
			end = maxf(end, float(_machine.get("stopped_at")) + 0.86)
		var painting := _front_paint.is_processing() or (is_instance_valid(_back_paint) and _back_paint.is_processing())
		if age >= end and not painting:
			queue_free()
			return
	for i in range(_beats.size() - 1, -1, -1):
		var beat := _beats[i]
		if not beat[5] and age >= float(beat[1]):
			beat[5] = true
			var rear := _back_paint if is_instance_valid(_back_paint) else _front_paint
			var hand := _guard_tip if _guard_tip.is_finite() else _instrument
			if not is_accent or style == Style.CYCLE_HIT:
				Accents.on_beat(_front_paint, rear, style, beat[0], beat[3], _floor, hand, beat[2])
		if float(beat[1]) + float(PULSE_TIME[int(beat[0])]) <= age:
			_beats.remove_at(i)
	queue_redraw()
	_pigment.queue_redraw()
	if is_instance_valid(_rear_pigment):
		_rear_pigment.global_transform = global_transform
		_rear_pigment.queue_redraw()

func _update_tempo(delta: float) -> void:
	for beat in _beats:
		if int(beat[0]) == Cue.TEMPO and float(beat[1]) <= age:
			_tempo_goal = float(beat[4])
	_wheel_bpm = lerpf(_wheel_bpm, _tempo_goal, 1.0 - exp(-delta * 8.3))
	_wheel_angle = fposmod(_wheel_angle + delta * _wheel_bpm * TAU / 146.0, TAU)

func _draw() -> void:
	if style == 0:
		return
	if not is_accent:
		var alpha := _opening_alpha()
		if alpha > 0.003:
			_draw_opening(Vector2(102, -147) + _floor, alpha)
	for beat in _beats:
		var t := (age - float(beat[1])) / float(PULSE_TIME[int(beat[0])])
		if t >= 0.0 and t < 1.0:
			_draw_beat(int(beat[0]), beat[2], t, int(beat[3]), int(beat[4]))

func _opening_alpha() -> float:
	var entrance := smoothstep(0.016, 0.145, age)
	if not _windowed:
		return entrance * (1.0 - smoothstep(_windup * 0.79, _windup + 0.42, age))
	var hold := lerpf(1.0, 0.68, smoothstep(_windup, _windup + 0.24, age))
	var release := 1.0 if finished_at < 0.0 else 1.0 - smoothstep(0.01, 0.34, age - finished_at)
	return entrance * hold * release

func _draw_pigment(canvas: Node2D) -> void:
	if style == 0:
		return
	if not is_accent:
		var alpha := _opening_alpha()
		if alpha > 0.003:
			var progress := minf(age / _windup, 1.0)
			if style in [Style.SAVE_ME, Style.DISCO, Style.TSUKINAMI, Style.DOUBLE_TIME]:
				if not is_instance_valid(_rear_pigment):
					_draw_ground(canvas)
			else:
				Painting.opening(canvas, style, _floor, progress, alpha)
	for beat in _beats:
		var event: int = beat[0]
		var t := (age - float(beat[1])) / float(PULSE_TIME[event])
		if t < 0.0 or t >= 1.0:
			continue
		if style == Style.SIDETRACKED and event == Cue.GUARD:
			if not is_instance_valid(_rear_pigment):
				_draw_sidetracked_wave(canvas, int(beat[3]), t)
		else:
			Painting.cue(canvas, style, event, beat[2], _floor, t)

func _draw_ground(canvas: Node2D) -> void:
	if not is_accent and style != 0:
		var alpha := _opening_alpha()
		if alpha > 0.003:
			var progress := minf(age / _windup, 1.0)
			match style:
				Style.SAVE_ME:
					BeatmapArt.shelter(canvas, _floor, progress, alpha, cue_counts[Cue.GUARD] > 0)
				Style.DISCO:
					BeatmapArt.rainbow(canvas, _floor, progress, alpha, cue_counts[Cue.HEAL] > 0)
				Style.TSUKINAMI:
					BeatmapArt.sunrise(canvas, _floor, progress, alpha * 0.68)
				Style.DOUBLE_TIME:
					Props.sprint(canvas, _floor, progress, alpha * (0.36 + 0.64 * (1.0 - _windup_fade(Cue.TEMPO))))
	if style == Style.SIDETRACKED:
		for beat in _beats:
			if int(beat[0]) == Cue.GUARD:
				var t := (age - float(beat[1])) / float(PULSE_TIME[Cue.GUARD])
				if t >= 0.0 and t < 1.0:
					_draw_sidetracked_wave(canvas, int(beat[3]), t)

func _draw_sidetracked_wave(canvas: Node2D, order: int, t: float) -> void:
	var side := -1.0 if order % 2 == 1 else 1.0
	var a := smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.36, 1.0, t))
	BeatmapArt.daylight(canvas, _floor, side, t, a)

func _windup_fade(cue: int) -> float:
	return 1.0 if cue_counts[cue] == 0 else 1.0 - smoothstep(0.0, 0.16, age - _first_cues[cue])

func _draw_opening(p: Vector2, a: float) -> void:
	var t := minf(age / _windup, 1.0)
	match style:
		Style.DEFEND:
			if _guard_tip.is_finite():
				_pen_ward(_guard_tip, smoothstep(0.22, 0.62, t), a * _windup_fade(Cue.GUARD))
		Style.HAND_SPEED:
			for i in range(_input_pads.size()):
				var pressed := 1.0 - smoothstep(0.01, 0.14, age - float(_pad_times[i]))
				_input_pad(_input_pads[i], pressed, a, VIOLET if i == 0 else PINK)
		Style.WARMUP:
			var since := age - _warm_press
			var press := (1.0 - smoothstep(0.045, 0.18, since)) * smoothstep(0.0, 0.045, since)
			Instruments.warmup(self, _instrument, press, a * smoothstep(0.15, 0.43, t))
		Style.SPEED_CHANGE:
			var charge := 1.0 - _windup_fade(Cue.TEMPO)
			Instruments.wheel(self, _instrument + Vector2(24, 7), _wheel_angle, charge, a)
		Style.REPLAY:
			var tempo := 1.0 - _windup_fade(Cue.TEMPO)
			var moved := 1.0 - _windup_fade(Cue.SELECT)
			ChoiceProps.rewind_player(self, _instrument + Vector2(15, 8), (age * 2.4 + tempo) * (1.0 - 0.50 * moved), tempo, a)
		Style.STACK:
			var drops: Array[float] = []
			var settled := cue_counts[Cue.GUARD]
			var active_drops: Array[float] = []
			for beat in _beats:
				if beat[0] == Cue.GUARD and float(beat[1]) > age:
					settled -= 1
				elif beat[0] == Cue.GUARD:
					active_drops.append(smoothstep(0.0, 0.20, age - float(beat[1])))
					settled -= 1
			for i in range(clampi(settled, 0, 7)):
				drops.append(1.0)
			drops.append_array(active_drops)
			if drops.size() > 7:
				drops.resize(7)
			Props.stack(self, _floor, drops, a)
		Style.PEN_DEFENSE:
			var tip := _pen_tip(p + Vector2(24, -15))
			_glint(tip, Vector2(8, -15), 2.0, Color(PARCHMENT, a * sin(PI * t) * 0.70))
		Style.LOW_AR:
			_low_aperture(_instrument + Vector2(39, -9), t * 0.62, a * _windup_fade(Cue.GUARD), false)
		Style.BOOKMARK:
			Props.bookmark(self, _instrument, t, a * _windup_fade(Cue.EFFECT))
		Style.EZ_POWER:
			ChoiceProps.easy_case(self, _instrument + Vector2(17, 7), t, 1.0 - _windup_fade(Cue.SELECT), a)
		Style.SONG_SELECT:
			var choose := 1.0 - _windup_fade(Cue.SELECT)
			Instruments.album(self, _instrument, t * (1.0 - 0.68 * choose),
				(1.0 - _windup_fade(Cue.TEMPO)) * (0.6 + 0.4 * choose), a)
		Style.COLLECTION:
			var filed := 1.0 - _windup_fade(Cue.SELECT)
			ChoiceProps.tab_folder(self, _instrument + Vector2(8, 0), smoothstep(0.02, 0.62, t) * (1.0 - 0.68 * filed),
				a * (1.0 - 0.8 * filed))
		Style.SALVAGE:
			var gather := smoothstep(0.12, 0.76, t)
			for j in range(5):
				var angle := -PI * 0.95 + float(j) * 0.69
				var point := p + Vector2(0, 23 + 86 * gather) + Vector2.from_angle(angle + t) * (81 - 67 * gather)
				DeckArt.stamp(self, &"Frost", point, Vector2(15, 24), angle + t, a * (1.0 - gather * 0.88))
		Style.SKIP_INTRO:
			ChoiceProps.skip_reflection(self, _instrument + Vector2(14, 7), t, a)
		Style.BREAK_SECTION:
			var hold := a * smoothstep(0.19, 0.34, t) * (1.0 - smoothstep(0.74, 0.87, t))
			var cup := _instrument + Vector2(0, -14)
			DeckArt.stamp(self, &"Tea", cup, Vector2(44, 35), -0.11 * sin(PI * t), hold)
			for i in range(2):
				var lift := fposmod(age * 1.36 + i * 0.5, 1.0)
				var steam := cup + Vector2(5 * sin(lift * 5.0 + i), -14 - 37 * lift)
				DeckArt.stamp(self, &"Steam", steam, Vector2(30, 48) * (0.45 + lift), 0.16 * sin(age * 4), hold * sin(PI * lift) * 0.68)
		Style.CYCLE_HIT:
			var turn := lerpf(-2.25, 0.37, smoothstep(0.22, 0.67, t))
			BeatmapArt.bat(self, _instrument, turn + 0.22 * smoothstep(0.61, 0.87, t), a)
		Style.RELAX:
			if _relax_parked:
				var stand := _relax_cup + Vector2(9, 7)
				_line(stand, Vector2(stand.x - 8.0, _floor.y - 2.0), Color(CLAY, a * 0.91), 5.3)
				_line(stand, Vector2(stand.x + 12.0, _floor.y), Color(CLAY, a * 0.91), 5.3)
				_disc(stand, 14.0, Color(SHADOW, a * 0.80))
			Props.cold_drink(self, _relax_cup, a)
		Style.FURIOSO:
			var position := _instrument + Vector2(45, -20)
			BeatmapArt.eclipse(self, position, smoothstep(0.02, 0.73, t), a * _windup_fade(Cue.QUEUE))
		Style.COMMUNITY:
			Props.community(self, _instrument, smoothstep(0.06, 0.60, t), a * _windup_fade(Cue.SELECT))
		Style.CINEMA:
			_curtain(_floor + Vector2(2, -150), t, a)

func _draw_beat(cue: int, at: Vector2, t: float, order: int, variant: int) -> void:
	var alpha := smoothstep(0.0, 0.14, t) * (1.0 - smoothstep(0.27, 1.0, t))
	match cue:
		Cue.GUARD:
			match style:
				Style.DEFEND:
					if _guard_tip.is_finite():
						_pen_ward(_guard_tip, 1.0, alpha, t)
				Style.HAND_SPEED:
					if _input_pads.size() == 2:
						var midpoint := _input_pads[0].lerp(_input_pads[1], 0.5)
						var rim := Vector2(28 + 22 * t, 13 + 16 * t)
						_stroke(_circle_path(midpoint + Vector2(1, -5), rim).slice(0, 23), Color(PINK, alpha * 0.91), 3.1)
				Style.SPEED_CHANGE:
					Instruments.dial_guard(self, _instrument + Vector2(25, 11), t, alpha)
				Style.LOW_AR:
					_low_aperture(_instrument + Vector2(39, -9), t, alpha, false)
				Style.DOUBLETAP:
					_doubletap_guard(t, alpha)
				Style.COLLECTION:
					var folio := _instrument + Vector2(37 + 10 * t, -8)
					ChoiceProps.tab_folder(self, folio, smoothstep(0.0, 0.3, t), alpha * 0.91)
				Style.FLOW:
					_flow_guard(t, alpha)
				Style.BREAK_SECTION, Style.BOX_SELECT, Style.DELETE_BEATMAP:
					pass # The cup, selection corners and page respond in the painted layer.
				Style.STACK, Style.MY_LOVE, Style.SAVE_ME, Style.SIDETRACKED:
					pass # These guard cues are drawn with their props or ground effects.
				Style.HIT_300:
					Props.strike_ring(self, _floor + Vector2(45, -37), t, alpha)
				Style.CINEMA:
					var foot := _floor + Vector2(96, -22)
					_glint(foot, Vector2(39, 0) * (0.25 + t), 2.8, Color(BRASS, alpha))
					_chips(foot, t, Color(BRASS, alpha * 0.72), 81.0, 8)
				Style.PEN_DEFENSE:
					Props.pen_block(self, _guard_tip if _guard_tip.is_finite() else at + Vector2(63, 5), -0.89, t, alpha)
				Style.SALVAGE:
					var stone := _floor + Vector2(55, -16)
					_glint(stone, Vector2(-13, -26) * t, 3.5, Color(TEAL, alpha))
					_glint(stone + Vector2(17, -3), Vector2(13, -17) * t, 2.8, Color(PARCHMENT, alpha))
				_:
					var x := at + Vector2(94 + (order - 1) % 4 * 9, 12)
					_guard(x, t, alpha, _tint())
		Cue.TEMPO:
			if style == Style.WARMUP:
				var light := _instrument + Vector2(-29, 10)
				_glint(light, Vector2(-6, -18), 2.2, Color(CREAM, alpha))
			elif style in [Style.SPEED_CHANGE, Style.SONG_SELECT, Style.REPLAY, Style.DOUBLE_TIME]:
				pass # The prop or the footwork reacts here.
			elif style == Style.HAND_SPEED and _input_pads.size() == 2:
				_hand_speed_tempo(_input_pads[0].lerp(_input_pads[1], 0.5) + Vector2(17, -34), t, alpha)
			else:
				_tempo_pulse(at, t, order, alpha)
		Cue.DRAW, Cue.SELECT, Cue.QUEUE:
			if cue == Cue.DRAW and style == Style.FLOW:
				_flow_draw(t, order, alpha)
			elif cue == Cue.DRAW and style == Style.WARMUP:
				var at_key := _instrument + Vector2(7, -15) + Vector2(19, -29) * t
				_note(at_key, 6.7, BRASS, alpha * 0.85)
			elif cue == Cue.DRAW and style == Style.CAMP_OVERTIME:
				var ember := _floor + Vector2(83 + order * 3, -38 - 30 * t)
				_glint(ember, Vector2(9, -20) * t, 1.9, Color(PARCHMENT, alpha))
			elif style == Style.FURIOSO and cue == Cue.QUEUE:
				BeatmapArt.eclipse(self, _instrument + Vector2(51, -17), smoothstep(0.0, 0.77, t), alpha, true)
			elif ((cue == Cue.SELECT and style in [Style.SONG_SELECT, Style.REPLAY, Style.EZ_POWER, Style.SKIP_INTRO,
					Style.COLLECTION, Style.FURIOSO, Style.COMMUNITY]) or (cue == Cue.DRAW and style in
					[Style.SAVE_ME, Style.FURIOSO, Style.DOUBLE_TIME, Style.HIT_300, Style.SCORE_V2]) or
					(cue == Cue.QUEUE and style == Style.RELAX)):
				pass # The actual card's flight provides the draw and selection.
			else:
				_card_move(cue, at, t, order, variant, alpha)
		Cue.EFFECT, Cue.RESCUE:
			_followup(at, t, alpha, cue == Cue.RESCUE)
		Cue.HEAL:
			if style == Style.DISCO:
				return # The native heal amount and rainbow provide the recovery.
			if style == Style.HIT_300:
				Props.strike_ring(self, _caster + Vector2(4, 24), t, alpha * 0.65)
				return
			var hue := MOSS
			for i in range(3):
				var x := at + Vector2(-32 + 33 * i, -14 - t * 58 + 8 * sin(i + t * 4.2))
				var radius := (6.5 if i == 1 else 4.8) * lerpf(0.87, 1.0, smoothstep(0.0, 0.4, t))
				_line(x - Vector2(0, radius), x + Vector2(0, radius), Color(hue, alpha * 0.95), 3.3)
				_line(x - Vector2(radius, 0), x + Vector2(radius, 0), Color(hue, alpha * 0.95), 3.3)
				_star(x, radius * 0.94, Color(CREAM, alpha * 0.64), 0.08)
			_chips(at, t, Color(hue, alpha * 0.79), 78.0, 8)
		Cue.PAY:
			if style == Style.CAMP_OVERTIME and not is_accent:
				var slip := _floor + Vector2(91 + 12 * t, -43 - 49 * ease(t, 0.71))
				DeckArt.stamp(self, &"Ticket", slip, Vector2(38, 29), -0.29 + 0.53 * t, alpha)
				return
			if style == Style.BONUS_PP and not is_accent:
				var slip := _instrument + Vector2(17 + 36 * t, -8 - 22 * t)
				DeckArt.stamp(self, &"Ticket", slip, Vector2(42, 32), -0.34 + 0.52 * t, alpha)
				return
			var ink := TEAL if style == Style.BONUS_PP else PARCHMENT
			var x := at + Vector2(25 + t * 12, -12 - 41.0 * ease(t, 0.56))
			_ticket(x, -0.44 + 0.52 * t, alpha, ink)
			_glint(x + Vector2(26, -10), Vector2(19, -19), 2.8, Color(ink, alpha * 0.82))
			_chips(at, t, Color(ink, alpha), 78.0, 10)
		Cue.ENERGY:
			var lift := _floor + Vector2(65, -66) + Vector2(31, -145) * ease(t, 0.66)
			var from := lift + Vector2(-15, 38) * (1.0 - t)
			Pigment.tapered_line(self, from, lift, 5.0, Color(BRASS, alpha))
			_diamond(lift, Vector2(7, 16), Color(CREAM, alpha), -0.26)

func _exit_tree() -> void:
	if is_instance_valid(_rear_pigment) and not _rear_pigment.is_queued_for_deletion():
		_rear_pigment.queue_free()

func _tint() -> Color:
	if MAP_INK.has(style):
		return MAP_INK[style][0]
	match style:
		Style.DEFEND, Style.STACK:
			return SILVER
		Style.BONUS_PP, Style.FLOW, Style.SALVAGE, Style.BOX_SELECT:
			return TEAL
		Style.PEN_DEFENSE, Style.CAMP_OVERTIME, Style.NO_FAIL, Style.SCORE_V2, Style.COLLECTION:
			return PARCHMENT
		Style.BOOKMARK, Style.DELETE_BEATMAP, Style.MISS:
			return RED
		Style.HAND_SPEED, Style.DOUBLETAP:
			return PINK
		Style.BREAK_SECTION, Style.EZ_POWER:
			return MOSS
		Style.WARMUP:
			return BRASS
	return VIOLET

func _tempo_pulse(at: Vector2, t: float, order: int, a: float) -> void:
	if style == Style.COLLECTION and is_accent:
		_bookmark(at + Vector2(55.0, -17.0 - t * 40.0), a, 0.81)
	var from := _floor + Vector2(59.0 + (order - 1) % 4 * 14, -157.0)
	var drift := Vector2(26, -72)
	match style:
		Style.HAND_SPEED:
			drift = Vector2((order % 2 * 2 - 1) * 17, -69)
		Style.DOUBLE_TIME:
			drift = Vector2(82, -49)
	var x := from + drift * ease(t, 0.61)
	var axis := drift.normalized()
	var ink := _tint()
	Pigment.tapered_line(self, x - axis * 41.0, x + axis * 18.0, 6.8 * (1.0 - 0.44 * t), Color(SHADOW, a * 0.93))
	Pigment.tapered_line(self, x - axis * 37.0 - axis.orthogonal() * 2.0, x + axis * 21.0,
		2.9, Color(ink.lightened(0.44), a))
	if style == Style.DOUBLE_TIME:
		var echo := x + Vector2(-17, 16)
		Pigment.tapered_line(self, echo - axis * 32.0, echo + axis * 17.0, 3.8, Color(TEAL, a * 0.74))

func _card_move(cue: int, at: Vector2, t: float, order: int, variant: int, a: float) -> void:
	var lane := (order - 1) % 5
	var from := _floor + Vector2(73 + 20 * lane, -154 + (lane % 2) * 17)
	var to := _floor + Vector2(42 + lane * 14, -248 + (lane % 3) * 13)
	var arc := Vector2(-13, -40)
	var hue := _tint()
	match cue:
		Cue.DRAW:
			match style:
				Style.DOUBLE_TIME:
					from += Vector2(32, -13)
					to += Vector2(66, 2)
					arc = Vector2(12, -25)
				Style.MISS, Style.DELETE_BEATMAP:
					from += Vector2(16, 21)
				Style.BOOKMARK, Style.NO_FAIL:
					hue = PARCHMENT
		Cue.SELECT:
			from = _floor + Vector2(160 + (variant % 3) * 24, -182)
			to = _floor + Vector2(71, -172)
			arc = Vector2(4, -52)
		Cue.QUEUE:
			from = _floor + Vector2(82 + lane * 15, -157)
			var target := from + Vector2(159, -55) if at == _caster else at
			to = from.lerp(target, 0.34)
			arc = Vector2(6, -25 if style == Style.RELAX else -44)
	var u := ease(t, 0.64 if cue == Cue.QUEUE else 0.86)
	var control := from.lerp(to, 0.5) + arc * 2.0
	var x := Pigment.curve_point(from, control, to, u)
	var previous := Pigment.curve_point(from, control, to, maxf(0.0, u - 0.19))
	var angle := lerpf(-0.36 + (lane % 3) * 0.18, 0.26, u)
	var width := 30.0 * lerpf(0.57, 1.0, absf(cos(u * PI)))
	Pigment.trail(self, from, control, to, u, 0.48, 7.5 if cue == Cue.QUEUE else 10.0,
		Color(hue.lightened(0.29), a * 0.86))
	_glint(x + Vector2(2, 9), x - previous, 1.9, Color(hue, a * 0.71))
	_page(x, angle, Color(hue, a), width, 43.0)
	if cue == Cue.SELECT:
		_brackets(x, Vector2(23, 28) * lerpf(1.34, 0.92, u), Color(hue.lerp(CREAM, 0.52), a * 0.95))

func _followup(at: Vector2, t: float, a: float, rescue: bool) -> void:
	match style:
		Style.LOW_AR:
			_low_aperture(at, t, a, true)
		Style.BOOKMARK:
			pass # The mark is anchored to the actual enemy.
		Style.CYCLE_HIT:
			if _redirect_path.size() == 2:
				BeatmapArt.caught_ball(self, _redirect_path[0], _redirect_path[1], t)
		Style.DOUBLETAP:
			pass # The cuffs are registered on the performer.
		Style.COLLECTION:
			_bookmark(at + Vector2(26, -26), a, 0.86)
		Style.CINEMA:
			if is_accent:
				_curtain(at, t, a * 0.69)
			else:
				_chips(at + Vector2(92, 20), t, Color(_tint(), a), 88.0, 10)
		Style.UNFORGIVING, Style.SIDETRACKED, Style.TSUKINAMI:
			pass # Active protection, the seal, and the sunlight are carried by the figure.
		Style.NO_FAIL:
			if rescue:
				_chips(at + Vector2(55, -13), t, Color(CREAM, a * 0.83), 63.0, 7)
		_:
			_disperse(at, t, Color(_tint(), a))

func _flow_guard(t: float, a: float) -> void:
	var palm := _pen_tip(_floor + Vector2(101, -132))
	var progress := smoothstep(0.0, 0.51, t)
	var marks := PackedVector2Array()
	for i in range(25):
		var angle := lerpf(-1.48, 1.19, i / 24.0 * progress)
		marks.append(palm + Vector2(38.0 * cos(angle), 56.0 * sin(angle)))
	_stroke(marks, Color(SHADOW, a * 0.71), 7.0)
	_stroke(marks, Color(TEAL.lightened(0.30), a), 3.4)
	for i in range(3):
		var bloom := smoothstep(0.04 + i * 0.14, 0.21 + i * 0.14, progress)
		var angle := -1.22 + i * 1.03
		var note := palm + Vector2(38.0 * cos(angle), 56.0 * sin(angle))
		_arc(note, 6.5, 0.0, TAU, Color(CREAM, a * bloom), 2.6)


func _low_aperture(at: Vector2, t: float, a: float, on_enemy: bool) -> void:
	var crawl := smoothstep(0.0, 1.0, t)
	var width := lerpf(53.0, 25.0, crawl) if not on_enemy else lerpf(83.0, 26.0, crawl)
	var height := width * (1.11 if on_enemy else 0.81)
	var center := at + (Vector2(10, -1) if on_enemy else Vector2(5, 0))
	for i in range(3):
		var extra := (i - 1) * 7.4
		var shape := Vector2(width + extra, height + extra)
		var points := _circle_path(center, shape)
		var ink := RED.lerp(BRASS, (float(i) + 1.0) / 3.0)
		_stroke(points, Color(SHADOW, a * 0.57), 4.1)
		_stroke(points, Color(ink, a * (0.95 - 0.22 * i)), 1.9)
	if on_enemy:
		for side: float in [-1.0, 1.0]:
			var half := center + Vector2(side * width, 0)
			_line(half - Vector2(0, height * 0.21), half + Vector2(0, height * 0.22), Color(CREAM, a), 2.7)


func _doubletap_guard(t: float, a: float) -> void:
	# The block stays by the forearm. The two switches themselves remain on the cuff.
	var ring := _instrument + Vector2(12, 5)
	var lift := smoothstep(0.0, 0.46, t)
	for i in range(2):
		var radius := Vector2(19 + 9 * i + lift * 17.0, 28 + 11 * i + lift * 19.0)
		var path := _circle_path(ring + Vector2(i * 12, -i * 6), radius, -PI * 0.59).slice(0, 17)
		_stroke(path, Color(SHADOW, a * 0.81), 4.2)
		_stroke(path, Color(TEAL.lerp(CREAM, 0.16 + i * 0.31), a * 0.94), 2.1)


func _flow_draw(t: float, order: int, a: float) -> void:
	var away := _floor + Vector2(185, -109)
	var toward := _floor + Vector2(70 + mini(order, 4) * 7, 29)
	var bend := _floor + Vector2(84, -190)
	var u := smoothstep(0.0, 1.0, t)
	var from := Pigment.curve_point(away, bend, toward, maxf(0.0, u - 0.20))
	var at := Pigment.curve_point(away, bend, toward, u)
	Pigment.tapered_line(self, from, at, 5.1, Color(TEAL.lightened(0.27), a * 0.73))
	_page(at, (at - from).angle() - PI / 2.0, Color(TEAL.lerp(CREAM, 0.46), a), 25.0, 36.0)


func _update_input_pads() -> void:
	var key: int = _body.striking_key(Style.HAND_SPEED)
	if key >= 0 and key != _last_pad:
		if _input_pads.is_empty():
			for pad: Vector2 in _body.hand_speed_pads():
				_input_pads.append(to_local(pad))
		_pad_times[key] = age
	_last_pad = key


func _input_pad(at: Vector2, pressed: float, a: float, tint: Color) -> void:
	var deck := _circle_path(at + Vector2(0, 5), Vector2(20, 8))
	_poly(deck, Color(SHADOW, a * 0.92))
	var rim := _circle_path(at + Vector2(0, pressed * 3), Vector2(18, 7))
	_poly(rim, Color(tint.darkened(0.58).lerp(tint, pressed * 0.62), a * 0.93))
	_stroke(rim, Color(tint.lerp(CREAM, pressed * 0.63), a), 2.1)
	if pressed > 0.02:
		var wave := _circle_path(at, Vector2(20, 7) * (1.0 + 0.65 * (1.0 - pressed)))
		_stroke(wave, Color(CREAM, a * pressed * 0.80), 1.8)


func _hand_speed_tempo(at: Vector2, t: float, a: float) -> void:
	var cradle := PackedVector2Array([at + Vector2(-14, 14), at + Vector2(-8, -16),
		at + Vector2(8, -16), at + Vector2(14, 14), at + Vector2(-14, 14)])
	_poly(cradle, Color(SHADOW, a * 0.89))
	_stroke(cradle, Color(PINK, a * 0.93), 2.0)
	var pivot := at + Vector2(0, 8)
	var needle := pivot + Vector2(sin(t * 19.0) * 12.0, -20.0)
	_line(pivot, needle, Color(CREAM, a), 2.2)


func _pen_ward(at: Vector2, opened: float, a: float, impact := 0.0) -> void:
	if opened <= 0.01 or a <= 0.005:
		return
	# The leading edge grows out of the tip. A bright point runs down the curve
	# on contact, then the guard opens and breaks into two receding arcs.
	var recoil := sin(PI * smoothstep(0.0, 0.44, impact))
	var split := smoothstep(0.42, 1.0, impact)
	var center := at + Vector2(6.0 + split * 31.0 - 6.0 * recoil, 12.0)
	var size := Vector2(22.0 + 9.0 * opened + 13.0 * split, (63.0 + 17.0 * recoil) * opened)
	var light := lerpf(-1.20, 1.20, smoothstep(0.0, 0.74, impact))
	for side: float in [-1.0, 1.0]:
		var arc := PackedVector2Array()
		for i in range(13):
			var angle := side * lerpf(0.62 * split, 1.24, float(i) / 12.0)
			arc.append(center + Vector2.from_angle(angle) * size)
		draw_polyline(arc, Color(TEAL, 0.31 * a), 7.0, true)
		draw_polyline(arc, Color(SILVER.lerp(Color.WHITE, recoil), 0.92 * a), 2.3, true)
	var point := center + Vector2.from_angle(light) * size
	draw_circle(point, 3.2 + 2.8 * recoil, Color(CREAM, a), true, -1.0, true)


func _pen_tip(fallback: Vector2) -> Vector2:
	if is_instance_valid(_body):
		var stylus := _body.get_node_or_null("Stylus") as Node2D
		if stylus != null and stylus.visible:
			return to_local(stylus.to_global(stylus.get("nib")))
	return fallback

func _guard(p: Vector2, t: float, a: float, ink: Color, direction := 1.0) -> void:
	var open := ease(t, 0.61)
	var bulge := 24.0 + 18.0 * open
	var height := 48.0 + 19.0 * open
	var rim := PackedVector2Array()
	for i in range(19):
		var angle := lerpf(-PI * 0.50, PI * 0.50, i / 18.0)
		rim.append(p + Vector2(direction * (8 + cos(angle) * bulge), sin(angle) * height))
	var veil := rim.duplicate()
	veil.append(p - Vector2(direction * 21.0, 0))
	_poly(veil, Color(ink, a * 0.37))
	_ribbon(rim, 5.0, Color(ink, a * 0.82), Color(CREAM, a * 0.92))
	var highlight := _path_point(rim, open)
	_glint(highlight, Vector2(direction * 9, 21), 2.4, Color(CREAM, a * sin(PI * t) * 0.87))
	_chips(p + Vector2(direction * bulge, 11), t, Color(ink, a), 65.0, 6)

func _tile(p: Vector2, ink: Color, angle: float) -> void:
	if _paint(Art.SLATE, p + Vector2(2, 4), Vector2(82, 29), Color(SHADOW, ink.a * 0.70), angle):
		_paint(Art.SLATE, p, Vector2(82, 29), Color(Color.WHITE.lerp(ink, 0.54), ink.a), angle)
		_line(p + Vector2(-32, -6).rotated(angle), p + Vector2(16, -9).rotated(angle), Color(CREAM, ink.a * 0.57), 1.4)
		return
	_plate(p + Vector2(4, 6), Vector2(83, 23), Color(SHADOW, ink.a), Color(ASH, ink.a * 0.49), angle)
	_plate(p, Vector2(83, 20), Color(CLAY.lerp(ink, 0.72), ink.a * 0.85), Color(ink, ink.a), angle)
	_line(p + Vector2(-34, 0).rotated(angle), p + Vector2(29, 0).rotated(angle), Color(CREAM, ink.a * 0.46), 1.9)

func _brackets(p: Vector2, size: Vector2, ink: Color) -> void:
	for side in [-1, 1]:
		for row in [-1, 1]:
			var edge := p + Vector2(side, row) * size
			var corner := PackedVector2Array([edge - Vector2(side * minf(18.0, size.x * 0.72), 0),
				edge, edge - Vector2(0, row * minf(17.0, size.y * 0.72))])
			_stroke(corner, Color(SHADOW, ink.a * 0.79), 5.8)
			_stroke(corner, ink, 2.8)
			_disc(edge, 2.0, Color(CREAM, ink.a * 0.73))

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

func _bookmark_tail(p: Vector2, a: float, s: float) -> void:
	_poly(PackedVector2Array([p + Vector2(-9, 12) * s, p + Vector2(10, 12) * s, p + Vector2(10, 52) * s,
		p + Vector2(1, 43) * s, p + Vector2(-14, 53) * s]), Color(RED.darkened(0.23), a))

func _bookmark(p: Vector2, a: float, s: float) -> void:
	_bookmark_tail(p, a, s)
	_disc(p, 17.0 * s, Color(CLAY, a))
	_disc(p - Vector2(1, 2), 13.5 * s, Color(RED, a))
	_arc(p - Vector2(1, 2), 11.4 * s, -2.91, -0.22, Color(PARCHMENT, a * 0.77), 1.5)
	_diamond(p - Vector2(0, 2), Vector2(5, 8) * s, Color(CREAM, a))

func _note(p: Vector2, radius: float, hue: Color, a: float) -> void:
	if a <= 0.005:
		return
	var outline := PackedVector2Array([
		p + Vector2(-1.33, 0.35) * radius, p + Vector2(-0.32, -0.81) * radius,
		p + Vector2(1.30, -0.36) * radius, p + Vector2(0.54, 0.71) * radius,
		p + Vector2(-0.85, 0.69) * radius,
	])
	_poly(outline, Color(hue.darkened(0.42), a * 0.96))
	outline.append(outline[0])
	_stroke(outline, Color(SHADOW, a * 0.9), 2.2)
	_line(outline[1], outline[2], Color(hue.lightened(0.48), a * 0.97), 1.8)
	_line(p + Vector2(-0.12, -0.37) * radius, p + Vector2(-0.56, 0.25) * radius,
		Color(CREAM, a * 0.73), 1.3)

func _curtain(p: Vector2, t: float, a: float) -> void:
	var unfold := smoothstep(0.0, 0.48, t)
	var spread := lerpf(93.0, 133.0, unfold)
	var cloth := Color("#c6a59a")
	for side in [-1, 1]:
		var center := p + Vector2(side * spread, -13)
		var panel_size := Vector2(87.0 - unfold * 16.0, 153.0)
		var top := p + Vector2(side * 71, -77)
		var foot := p + Vector2(side * 85, 107)
		_poly(PackedVector2Array([top - Vector2(3, 0), top + Vector2(3, 0),
			foot + Vector2(28, 0), foot + Vector2(-28, 0)]), Color(PARCHMENT, a * unfold * 0.11))
		_arc(foot, 13.0 + 7.0 * unfold, -1.14, -0.28, Color(PARCHMENT, a * unfold * 0.69), 1.6)
		_star(foot, 5.3, Color(CREAM, a * unfold * 0.78), 0.17)
		_paint(Art.CURTAIN, center + Vector2(side * 4, 4), panel_size, Color(SHADOW, a * 0.56), side * -0.035, side > 0)
		if not _paint(Art.CURTAIN, center, panel_size, Color(cloth, a * 0.91), side * -0.035, side > 0):
			_line(center + Vector2(0, -73), center + Vector2(side * 11, 59), Color(cloth, a * 0.66), 4.2)
		_chips(center + Vector2(-side * 26, 52), t, Color(BRASS, a * 0.53), 56.0, 8)

func _disperse(p: Vector2, t: float, ink: Color) -> void:
	_chips(p, t, ink, 95.0, 10)
	_arc(p, 12.0 + 36.0 * t, -2.7, 1.7, ink, 2.6)
