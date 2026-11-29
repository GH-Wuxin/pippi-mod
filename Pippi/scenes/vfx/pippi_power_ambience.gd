extends "res://Pippi/scenes/vfx/pippi_power_ink.gd"

const LIGHT_SHADER := preload("res://Pippi/scenes/vfx/pippi_power_field.gdshader")
const NIGHT_VIOLET := Color("#a849f9")
const NIGHT_EDGE := Color("#e5acf9")
const FIELD_STYLES := [P.NIGHTCORE, P.GALAXY_COLLAPSE, P.FREEDOM_DIVE, P.HIDDEN, P.SUDDEN_DEATH,
	P.REST_SLIDER, P.BURNING_HEART, P.EASY, P.HARUMACHI, P.SPUN_OUT, P.PERFECT, P.VIBRO]
const SIDE_SLOTS := {
	P.BURNING_HEART: Vector2(1, -62), P.BURST: Vector2(1, -130), P.BP_FIFTY: Vector2(1, -181),
	P.SLASH_ALT: Vector2(-1, -133), P.REST_SLIDER: Vector2(1, -96), P.KEY_SEQUENCE: Vector2(1, -56),
	P.BACKHAND_FLICK: Vector2(1, -147), P.SUPPORTER: Vector2(-1, -163), P.COMBO_BREAK: Vector2(-1, -84),
	P.AI_NO_SUKIMA: Vector2(-1, -57), P.AUTOPILOT: Vector2(1, -196), P.COMPOSURE: Vector2(-1, -138),
	P.EASY: Vector2(-1, -45), P.HALF_TIME: Vector2(-1, -189), P.HIDDEN: Vector2(-1, -116),
	P.MOD_FORM: Vector2(1, -175), P.NUMBER_ONE: Vector2(1, -215), P.PERFECT: Vector2(1, -229),
	P.PP_REWORK: Vector2(1, -117), P.SEE_YOU_NEXT_TIME: Vector2(-1, -99),
	P.SUDDEN_DEATH: Vector2(1, -165), P.FREEDOM_DIVE: Vector2(1, -76), P.BLUE_ZENITH: Vector2(-1, -201),
	P.HARUMACHI: Vector2(-1, -151), P.VIBRO: Vector2(1, -135),
}

var _marks: Dictionary[int, Array]
var _kicks: Dictionary[int, float] = {}
var _slots := {}
var _last_keys: Array[int] = []
var _field := ColorRect.new()
var _field_material := ShaderMaterial.new()
var _field_color := Color.TRANSPARENT
var _field_strength := 0.0
var _retiring := false


func bind(marks: Dictionary[int, Array]) -> void:
	_marks = marks


func _ready() -> void:
	super()
	show_behind_parent = true
	_field_material.shader = LIGHT_SHADER
	_field.material = _field_material
	_field.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_field.position = Vector2(-201, -291)
	_field.size = Vector2(402, 333)
	_field.show_behind_parent = true
	_field.hide()
	add_child(_field)


func accent(kind: int) -> void:
	_kicks[kind] = _clock


func update_frame(clock: float) -> void:
	var blend := 1.0 - exp(-15.0 * maxf(0.0, clock - _clock))
	_clock = clock
	var keys: Array[int] = _marks.keys()
	if keys != _last_keys:
		_last_keys = keys
		_place_marks()
	var focus := _primary_field()
	var next_tint: Color = NIGHT_VIOLET if focus == P.NIGHTCORE else INK.get(focus, Color.TRANSPARENT)
	var alpha := 0.0
	if focus != 0:
		var phase := smoothstep(0.0, 0.32, _clock - float(_marks[focus][3]))
		alpha = (1.0 if focus == P.NIGHTCORE else 0.47) * phase
	var peak := _kick(focus)
	if focus != 0:
		_field_color = next_tint if _field_strength < 0.01 else _field_color.lerp(next_tint, blend)
	_field_strength = lerpf(_field_strength, alpha, blend)
	_field.visible = _field_strength > 0.003
	if _field.visible:
		_field_material.set_shader_parameter("nightcore", focus == P.NIGHTCORE)
		_field_material.set_shader_parameter("strength", _field_strength)
		_field_material.set_shader_parameter("tint", _field_color)
		_field_material.set_shader_parameter("clock", fmod(clock, 240.0))
		_field_material.set_shader_parameter("rush", peak)
	if not keys.is_empty() or _retiring:
		queue_redraw()
	_retiring = not keys.is_empty()


func _primary_field() -> int:
	for kind: int in FIELD_STYLES:
		if not _marks.has(kind):
			continue
		var n: int = _marks[kind][0]
		if n == 0 and kind in [P.HIDDEN, P.BURNING_HEART]:
			continue
		if kind == P.SUDDEN_DEATH and int(_marks[kind][2]) == 0:
			continue
		return kind
	return 0


func _place_marks() -> void:
	_slots.clear()
	var rows := {}
	for kind: int in _last_keys:
		if not SIDE_SLOTS.has(kind):
			continue
		var want: Vector2 = SIDE_SLOTS[kind]
		var row := roundi((want.y + 228.0) / 38.0)
		var side := int(want.x)
		var placed := Vector2i(side, row)
		var column := 0
		while rows.has(placed):
			column += 1
			placed.x = side * (1 + column)
		rows[placed] = true
		_slots[kind] = Vector2(side * (112.0 + column * 66.0), want.y)


func _kick(kind: int) -> float:
	return 1.0 - smoothstep(0.05, 0.52, _clock - _kicks.get(kind, -99.0))


func _draw() -> void:
	for index in _marks:
		var data: Array = _marks[index]
		var appeared := smoothstep(0.0, 0.26, _clock - float(data[3]))
		var p: Vector2 = _slots.get(index, Vector2.ZERO)
		p.y += sin(_clock * 2.35 + index) * 5.8
		_ambient_mark(index, p, int(data[0]), int(data[2]), appeared)


func _ambient_mark(kind: int, p: Vector2, n: int, state: int, a: float) -> void:
	var ink: Color = Color(INK.get(kind, VIOLET), a * (0.84 + 0.16 * _kick(kind)))
	var cycle := _clock * 1.72 + kind
	match kind:
		P.NIGHTCORE:
			_nightcore(n, a)
		P.BURNING_HEART:
			_prop(0, p, 77, a * (0.97 if n > 0 else 0.66), -0.07 + sin(cycle) * 0.05)
			if n > 0:
				_embers(p - Vector2(0, 12), fposmod(_clock * 0.79, 1.0), a)
				var coal := p + Vector2(12 * sin(cycle), -23 + 3 * cos(cycle * 2.0))
				_diamond(coal, Vector2(5, 8), Color(IVORY, a * 0.86), 0.20)
		P.BURST:
			for i in range(4):
				var t := fposmod(_clock * 1.1 + i * 0.25, 1.0)
				var q := p + Vector2((i - 1.5) * 16.0, -17.0 * t + i * 12.0 - 21.0)
				_bead(q, 6.2, Color(ink, a * (0.68 + 0.26 * sin(t * PI)) if n > 0 else a * 0.44))
		P.BP_FIFTY:
			_ticket(p, -0.13 + sin(cycle) * 0.12, a * 0.85, CREAM)
			if n > 0:
				_star(p + Vector2(27, -21), 9, Color(IVORY, ink.a), cycle * 0.10)
		P.SLASH_ALT:
			for i in range(2):
				var rotation := sin(_clock * 2.3 - i * 0.89) * 0.30
				_ellipse_segment(p + Vector2(-9 + i * 25, 6 - i * 16), Vector2(33, 39), -2.61 + rotation,
					0.71 + rotation, Color(ink, a * (0.93 if n > 0 else 0.53)), 4.7 - i)
		P.REST_SLIDER:
			_slider(p - Vector2(0, 5), 0.5 + 0.44 * sin(cycle * 0.59), a)
			for i in range(mini(n, 6)):
				_bead(p + Vector2(-18 + 10 * i, 15), 4.2, ink)
		P.KEY_SEQUENCE:
			_key_chain(p, n, a)
		P.BACKHAND_FLICK:
			var q := p + Vector2(7 * sin(cycle), 4 * cos(cycle))
			_return_hook(q, 24, Color(ink, a * (0.95 if n > 0 else 0.49)))
			_ellipse_segment(q, Vector2(32, 31), -1.39, 0.24, Color(IVORY, a * 0.46), 2.2)
		P.SUPPORTER:
			_prop(1, p, 71, a * 0.95, 0.04 + 0.10 * sin(cycle))
			_star(p + Vector2(31, -18), 8.5, Color(PINK.lightened(0.41), a * (0.64 + 0.28 * sin(cycle))), 0.23)
		P.COMBO_BREAK:
			_return_spring(p, 38, ink, _clock * 0.65)
			_return_spring(p + Vector2(0, 9), 31, Color(IVORY, a * 0.43), _clock * 0.65 + 0.43)
		P.AI_NO_SUKIMA:
			for i in range(3):
				var wave := sin(_clock * 1.85 + i * 0.93)
				var q := p + Vector2((i - 1) * 16.0 + 10 * wave, -13 + 17 * i)
				_bead(q, 5.8, Color(IVORY.lerp(ASH_PINK, i * 0.22), a * (0.93 if i < n else 0.5)))
		P.AUTOPILOT:
			_ellipse_segment(p, Vector2(26, 23), cycle * 0.49, cycle * 0.49 + 2.82, ink, 2.5)
			_diamond(p + Vector2(0, -1), Vector2(5, 9), Color(IVORY, a * 0.75), cycle * 0.13)
		P.COMPOSURE:
			_small_receipt(p, a * 0.87, true, Color("#dec49c"), 2.55)
			_shelf_line(p + Vector2(0, 29), 40, Color("#e7cbb3", a * 0.75))
		P.EASY:
			var cells := mini(n, 4)
			for i in range(cells):
				var col := (float(i) - (cells - 1) * 0.5) * 27.0
				var q := p + Vector2(col, sin(_clock * 2.6 - i * 0.6) * 4.0 + 2.0 * absf(col) / 5.0)
				_prop(4, q, 31, a, sin(cycle + i * 0.57) * 0.11)
			if n > cells:
				draw_string(ThemeDB.fallback_font, p + Vector2(45, -5), str(n), HORIZONTAL_ALIGNMENT_LEFT, -1, 23, Color(IVORY, a))
		P.HALF_TIME:
			_half_clock(p, 32, a, _clock * 0.87)
			_ellipse_segment(p, Vector2(38, 35), PI + 0.21, TAU - 0.21, Color(SILVER, a * 0.57), 2.0)
		P.HIDDEN:
			if n > 0:
				for i in range(2):
					var q := p + Vector2(-7 - 22 * i, sin(cycle + i * 1.61) * 16)
					_paint(Art.PAGE, q, Vector2(44 + 12 * i, 91), Color(SILVER.lerp(VIOLET, i * 0.47), a * 0.36), -0.25 + sin(cycle) * 0.26)
				_ellipse_segment(p, Vector2(40, 57), -2.93, 0.24, Color(VIOLET, a * 0.78), 3.0)
			if state > 0:
				_diamond(p + Vector2(-12, -28), Vector2(9, 17), Color(EMBER, a * 0.93), 0.21)
		P.MOD_FORM:
			_mod_tray(p, 0.84, a, 0.47 + 0.19 * sin(cycle), state)
		P.NUMBER_ONE:
			_flag(p + Vector2(0, 11), 1.23, a, _clock * 0.49)
		P.PERFECT:
			_seal(p, 19, a, false)
			_ellipse_segment(p, Vector2(27, 27), cycle * 0.47, cycle * 0.47 + 3.1, Color(IVORY, a * 0.79), 2.8)
			_star(p + Vector2.from_angle(cycle * 0.47 + 3.1) * 27.4, 6, Color(IVORY, a))
		P.PP_REWORK:
			_dial(p, 28, a, _clock * 1.12)
			_cost_clip(p + Vector2(0, 30), 0.87, a * 0.86)
		P.SEE_YOU_NEXT_TIME:
			_arc(p, 22.0, -PI / 2, -PI / 2 + TAU * minf(0.98, 0.29 + n * 0.115), ink, 4.0)
			_bead(p, 5, Color(IVORY, a))
			_star(p + Vector2.from_angle(cycle * 0.32) * 31, 5.5, Color(PINK.lightened(0.36), a))
		P.SPUN_OUT:
			_turntable(a)
		P.SUDDEN_DEATH:
			_trails(p, a * (0.95 if state > 0 else 0.53))
		P.FREEDOM_DIVE:
			_shelf_line(p + Vector2(0, 17), 65, Color("#eb786d", a))
			_bead(p + Vector2(10 * sin(cycle * 0.55), -9 + 7 * cos(cycle)), 9.8, Color(SKY, a))
			_arc(p + Vector2(0, -1), 27, PI + 0.35, TAU - 0.38, Color(SKY, a * 0.66), 3.2)
		P.BLUE_ZENITH:
			_prop(2, p, 46, a * 0.79, sin(cycle) * 0.13)
		P.GALAXY_COLLAPSE:
			_nebula(a)
		P.HARUMACHI:
			_plant(p, n, a)
		P.VIBRO:
			_tempo_wake(p, n, a)


func _nightcore(n: int, a: float) -> void:
	var surge := _kick(P.NIGHTCORE)
	var beat := _clock * 2.9
	var y := Vector2(0, -15)
	_ellipse_segment(y, Vector2(147, 31), -PI, PI, Color(NIGHT_VIOLET, a * 0.61), 8.2 + 4 * surge)
	_ellipse_segment(y, Vector2(147, 31), -PI, PI, Color(NIGHT_EDGE, a * 0.87), 3.0)
	_ellipse_segment(y, Vector2(111, 23), beat, beat + 4.61, Color(NIGHT_EDGE, a * 0.58), 2.0)
	for side: float in [-1.0, 1.0]:
		for i in range(2):
			var spine := PackedVector2Array()
			for j in range(24):
				var u := j / 23.0
				var curl := sin(u * 5.9 - beat * 0.86 + i * 2.1)
				var x := side * (85.0 + 30.0 * u + (12.0 + 10.0 * u) * curl + i * 24.0)
				spine.append(Vector2(x, -12.0 - 225.0 * u + i * 20.0))
			_stroke(spine, Color(NIGHT_VIOLET, a * (0.49 - i * 0.16)), 12.0 - 4.1 * i + surge * 4.0)
			_stroke(spine, Color(NIGHT_EDGE, a * (0.64 - i * 0.16)), 2.8 - 0.7 * i)
	for i in range(12):
		var lift := fposmod(_clock * (0.46 + 0.055 * (i % 3)) + i * 0.187, 1.0)
		var side := -1.0 if i % 2 == 0 else 1.0
		var x := side * (80.0 + 69.0 * lift + 16.0 * sin(beat * 0.56 + i))
		var q := Vector2(x, -27.0 - lift * 217.0)
		var strength := (0.4 + 0.49 * sin(PI * lift)) * a
		_diamond(q, Vector2(3.2, 8.9) * (1.0 - 0.37 * lift), Color(NIGHT_EDGE, strength), side * 0.32)
	for i in range(4):
		var q := Vector2(-46.5 + i * 31.0, -20.7 + 1.8 * absf(i - 1.5))
		var lit := i < n
		_diamond(q, Vector2(6.4, 7.5), Color(NIGHT_EDGE if lit else NIGHT_VIOLET, a * (0.98 if lit else 0.68)), 0.04)
		if lit:
			_star(q, 12, Color(Color.WHITE, a * 0.75))


func _key_chain(p: Vector2, count: int, a: float) -> void:
	for i in range(3):
		var q := p + Vector2((i - 1) * 31, sin(_clock * 1.8 - i * 0.8) * 3.5)
		var tint := VIOLET if i == 1 else PINK
		var core := tint.darkened(0.55) if i >= count else tint.darkened(0.13)
		_plate(q, Vector2(26, 25), Color(core, a * 0.87), Color(tint, a))
		draw_string(ThemeDB.fallback_font, q + Vector2(-6.6, 7), "X" if i == 1 else "Z",
			HORIZONTAL_ALIGNMENT_LEFT, -1, 19, Color(IVORY, a * (1.0 if i < count else 0.75)))


func _turntable(a: float) -> void:
	var p := Vector2(0, -7)
	var turn := _clock * 3.5
	_ellipse_segment(p, Vector2(101, 20), 0.0, TAU, Color(VIOLET, a * 0.73), 4.7)
	_ellipse_segment(p, Vector2(115, 23), turn, turn + 1.85, Color(IVORY, a * 0.93), 3.7)
	for i in range(3):
		var angle := turn + i * TAU / 3.0
		var q := p + Vector2(cos(angle) * 100, sin(angle) * 20)
		_diamond(q, Vector2(4.2, 9.1), Color(VIOLET.lightened(0.36), a), angle + PI * 0.5)


func _trails(p: Vector2, a: float) -> void:
	for i in range(2):
		var strip := PackedVector2Array()
		for j in range(14):
			var u := j / 13.0
			strip.append(p + Vector2(-22 + 91 * u, -8 + i * 12 - 18 * sin(u * 4.23 - _clock * 3.6 + i * 1.5) * u))
		_stroke(strip, Color(SHADOW, a * 0.9), 10 - 2 * i)
		_stroke(strip, Color(BLOOD.lightened(0.22), a * 0.88), 5.6 - 1.2 * i)
		_star(strip[-1], 4.5, Color(BLOOD.lightened(0.67), a))


func _nebula(a: float) -> void:
	var p := Vector2(0, -78)
	_ellipse_segment(p, Vector2(149, 42), 0.15, TAU, Color(PLUM.lightened(0.35), a * 0.78), 7.0)
	_ellipse_segment(p + Vector2(0, -33), Vector2(168, 69), -2.86, 0.34, Color(STELLAR, a * 0.81), 2.7)
	for i in range(8):
		var angle := _clock * 0.77 + i * TAU / 8.0
		var q := p + Vector2(cos(angle) * 158.0, sin(angle) * (42.0 + i * 6.9))
		var tint: Color = Color("#d494a3") if i % 3 == 0 else IVORY
		_star(q, 5.7 + 3.1 * (0.5 + sin(angle * 3.0 + i) * 0.5), Color(tint, a * 0.91), angle * 0.33)


func _plant(p: Vector2, n: int, a: float) -> void:
	var count := clampi(n, 1, 4)
	if count == 4:
		_prop(3, p, 58, a, sin(_clock * 1.9) * 0.20)
	else:
		_line(p, p + Vector2(-12, 26), Color(GREEN, a), 2.4)
		for i in range(count):
			_leaf(p, 28.5, i * TAU / 4.0 + 0.78 + 0.11 * sin(_clock * 1.94),
				Color(EMBER.lightened(0.30) if count == 1 else GREEN, a))
	_star(p + Vector2(29 + sin(_clock * 1.1) * 7.0, -26), 5.8, Color(IVORY, a * 0.85))


func _tempo_wake(p: Vector2, n: int, a: float) -> void:
	for i in range(4):
		var t := fposmod(_clock * (1.32 + n * 0.005) + i * 0.25, 1.0)
		var at := p + Vector2(-13 + 65 * t, (i - 1.5) * 9.3 - 8 * sin(t * PI))
		_line(at, at + Vector2(20 + 9 * sin(t * PI), -5), Color(PINK.lightened(0.36), a * (0.42 + 0.49 * sin(t * PI))), 2.6)


func _ellipse_segment(p: Vector2, radius: Vector2, from: float, to: float, color: Color, thickness: float) -> void:
	var points := PackedVector2Array()
	for i in range(41):
		var angle := lerpf(from, to, i / 40.0)
		points.append(p + Vector2.from_angle(angle) * radius)
	_stroke(points, color, thickness)


func _shelf_line(p: Vector2, width: float, ink: Color) -> void:
	_line(p + Vector2(-width / 2.0, 3), p + Vector2(width / 2.0, 3), Color(SHADOW, ink.a * 0.9), 7.2)
	_line(p + Vector2(-width / 2.0, 0), p + Vector2(width / 2.0, 0), ink, 3.6)
