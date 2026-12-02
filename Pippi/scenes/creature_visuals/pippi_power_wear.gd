extends Node2D

const Power := preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const Skill := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd").Style
const STYLES := [Power.BURST, Power.BP_FIFTY, Power.SLASH_ALT, Power.KEY_SEQUENCE,
	Power.BACKHAND_FLICK, Power.SUPPORTER, Power.AI_NO_SUKIMA, Power.AUTOPILOT, Power.MOD_FORM, Power.PP_REWORK,
	Power.SEE_YOU_NEXT_TIME, Power.VIBRO, Power.FREEDOM_DIVE, Power.BLUE_ZENITH, Power.HARUMACHI]
const DARK := Color("#352944")
const PURPLE := Color("#584261")
const BRASS := Color("#e5ae78")
const PAPER := Color("#fff0bc")
const PINK := Color("#ef85ad")
const CORAL := Color("#f47f62")
const SEAGLASS := Color("#88dfcd")
const DENIM := Color("#8998d3")

var _parts: Dictionary[int, Array] = {}
var _skill_parts: Dictionary[int, Array] = {}
var _mounts := PackedVector2Array()
var _turn := 0.0
var _mod_choices := 0
var _clock := 0.0


func update_piece(kind: int, count: int, state: int, kick: float, delta: float) -> void:
	var mark: Array = _parts.get(kind, [count, state, 0.0, 0.0])
	var a := move_toward(float(mark[3]), 1.0 if count >= 0 else 0.0, delta * (7.2 if count >= 0 else 10.0))
	if a <= 0.002 and kick <= 0.002 and count < 0:
		_parts.erase(kind)
		return
	mark[0] = count if count >= 0 else mark[0]
	mark[1] = state if count >= 0 else mark[1]
	mark[2] = kick
	mark[3] = a
	_parts[kind] = mark


func set_skill_piece(kind: int, amount: int, react: bool) -> void:
	if not _skill_parts.has(kind) and amount <= 0:
		return
	var piece: Array = _skill_parts.get(kind, [0, 0.0, 0.0])
	piece[0] = amount
	if react:
		piece[2] = 1.0
	_skill_parts[kind] = piece


func advance_skill_pieces(delta: float) -> void:
	for kind in _skill_parts.keys():
		var piece: Array = _skill_parts[kind]
		var on := int(piece[0]) > 0
		piece[1] = move_toward(float(piece[1]), 1.0 if on else 0.0, delta * (5.9 if on else 6.9))
		piece[2] = move_toward(float(piece[2]), 0.0, delta * 3.25)
		if not on and float(piece[1]) == 0.0:
			_skill_parts.erase(kind)


func has_pieces() -> bool:
	return not _parts.is_empty() or not _skill_parts.is_empty()


func locate(mounts: PackedVector2Array, turn: float, delta: float) -> void:
	_mounts = mounts
	_turn = turn
	_clock = fposmod(_clock + delta, 512.0)
	queue_redraw()


func show_mod_choices(count: int) -> void:
	_mod_choices = count


func _draw() -> void:
	if _mounts.size() < 7:
		return
	for kind in STYLES:
		if not _parts.has(kind):
			continue
		var mark: Array = _parts[kind]
		var n := int(mark[0])
		var state := int(mark[1])
		var kick := float(mark[2])
		var a := float(mark[3])
		match kind:
			Power.BURST:
				_stud_wrap(_mounts[0], n, state, kick, a)
			Power.BP_FIFTY:
				_receipt_pocket(_mounts[3] + Vector2(14, -4), state != 0, kick, a)
			Power.SLASH_ALT:
				_heel_clip(_mounts[5], 1.0, n > 0, kick, a)
				_heel_clip(_mounts[6], -1.0, n > 0, kick, a)
			Power.KEY_SEQUENCE:
				_button_strip(_mounts[2], n, state != 0, kick, a)
			Power.BACKHAND_FLICK:
				_pen_keeper(_mounts[3] + Vector2(-19, -5), n > 0, kick, a)
			Power.SUPPORTER:
				_member_pin(_mounts[1] + Vector2(-14, 8), kick, a)
			Power.AI_NO_SUKIMA:
				_pleat_stitch(_mounts[4], n, state, kick, a)
			Power.AUTOPILOT:
				_aim_lens(_mounts[0] + Vector2(10, -16), kick, a)
			Power.MOD_FORM:
				var held := _mod_choices > 0
				var spot := _mounts[0] + Vector2(25, 10) if held else _mounts[4] + Vector2(-38, -16)
				_mod_holder(spot, _mod_choices if held else state, held, kick, a)
			Power.PP_REWORK:
				_cost_tools(_mounts[3] + Vector2(0, 14), state != 0, kick, a)
			Power.SEE_YOU_NEXT_TIME:
				_recovery_charm(_mounts[1] + Vector2(-32, 14), n, kick, a)
			Power.VIBRO:
				_vibration_coil(_mounts[0] + Vector2(17, 12), n, kick, a)
			Power.FREEDOM_DIVE:
				_dive_heel(_mounts[5], 1.0, state > 0, kick, a)
				_dive_heel(_mounts[6], -1.0, state > 0, kick, a)
			Power.BLUE_ZENITH:
				_zenith_crystals(_mounts[4] + Vector2(36, -12), n, a)
			Power.HARUMACHI:
				_clover_vine(_mounts[2] + Vector2(-8, 11), n, kick, a)
	for kind in _skill_parts:
		var piece: Array = _skill_parts[kind]
		var a := float(piece[1])
		var kick := float(piece[2])
		match kind:
			Skill.TSUKINAMI:
				_ritual_papers(_mounts[2] + Vector2(-5, 9), int(piece[0]), kick, a)
			Skill.UNFORGIVING:
				_leather_guard(_mounts[1] + Vector2(5, 9), kick, a)
			Skill.CINEMA:
				_film_spool(_mounts[4] + Vector2(-16, 8), int(piece[0]) > 1, kick, a)
			Skill.PEN_DEFENSE:
				_pen_brace(_mounts[0], int(piece[0]) - 1, kick, a)
			Skill.SALVAGE:
				_salvage_stones(_mounts[4] + Vector2(4, -9), kick, a)
			Skill.SCORE_V2:
				_score_meter(_mounts[3] + Vector2(-8, 3), int(piece[0]) > 1, kick, a)
	draw_set_transform(Vector2.ZERO)


func _ritual_papers(at: Vector2, stacks: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + 0.14)
	var sunlight := PAPER.lerp(Color("#e69256"), 0.33)
	var fold := Color("#a66e46")
	var top := Vector2(0, -6)
	draw_line(Vector2(-17, -5), Vector2(13, -2), Color(fold, a), 5.1, true)
	draw_line(Vector2(-16, -6), Vector2(13, -3), Color(sunlight, a), 2.5, true)
	for i in range(2):
		var start := top + Vector2(3 + i * 7, 0)
		var breeze := (2.0 * sin(_clock * 4.2 + i * 1.7) + 16.0 * kick) * (0.75 - i * 0.18)
		var paper := PackedVector2Array([start + Vector2(-4, 0), start + Vector2(4, 0),
			start + Vector2(2 + breeze, 15 + i * 5), start + Vector2(-3 + breeze, 17 + i * 5)])
		draw_colored_polygon(paper, Color(fold if stacks == 1 and i == 1 else sunlight.lerp(PAPER, kick), a * (1.0 - i * 0.18)))
		draw_line(paper[0].lerp(paper[3], 0.21), paper[1].lerp(paper[2], 0.42), Color(fold.darkened(0.32), a * 0.80), 1.0, true)
		if kick > 0.003:
			var shine := start + Vector2(breeze, 5)
			draw_line(shine, shine + Vector2(16 * kick, -28 * kick), Color(PAPER, a * kick * 0.91), 2.3, true)


func _leather_guard(at: Vector2, kick: float, a: float) -> void:
	draw_set_transform(at, _turn)
	var fasten := 9.0 * kick
	var edge := Color("#ca7665").lerp(PAPER, kick * 0.54)
	for side: float in [-1.0, 1.0]:
		var shell := PackedVector2Array([Vector2(side * 8, -19), Vector2(side * 22, -15),
			Vector2(side * 30, -2), Vector2(side * (27 - fasten), 12),
			Vector2(side * (15 - 0.64 * fasten), 29), Vector2(side * 5, 29 - 4 * kick),
			Vector2(side * 8, 12), Vector2(side * 11, -1)])
		draw_colored_polygon(shell, Color("#512e38", a * (0.80 + kick * 0.15)))
		shell.append(shell[0])
		draw_polyline(shell, Color(edge, a * 0.77), 1.55 + kick, true)
		_stitches(Vector2(side * 13, -13), Vector2(side * (23 - fasten), 10), 5, Color(edge, 0.82 * a))
	if kick > 0.01:
		var thread := PackedVector2Array([Vector2(-22, 17), Vector2(-5, 26), Vector2(14, 25), Vector2(26, 16)])
		draw_polyline(thread, Color(PAPER, a * kick * kick), 2.2, true)


func _film_spool(at: Vector2, cropped: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.12)
	var center := Vector2(0, -6)
	var velvet := Color("#7e639c")
	var brush := PAPER.lerp(velvet, 0.35)
	draw_line(Vector2(-14, -12), Vector2(13, -11), Color(DARK, a), 6.3, true)
	draw_circle(center, 12.8, Color(DARK, a), true, -1.0, true)
	draw_arc(center, 10.7, 0.0, TAU, 29, Color(brush, a), 2.35, true)
	for slot in range(4):
		var pin := center + Vector2.from_angle(slot * TAU / 4.0 + kick * 2.1) * 5.8
		draw_circle(pin, 2.0, Color(velvet.lightened(0.34), a), true, -1.0, true)
	var length := (21.0 if cropped else 34.0) + (12.0 if cropped else 21.0) * kick
	var tail := PackedVector2Array([center + Vector2(8, 2), center + Vector2(15, 10),
		center + Vector2(16 + length * 0.42, 11 - 4 * kick), center + Vector2(length, 8 - 12 * kick)])
	draw_polyline(tail, Color(DARK, a), 7.2, true)
	draw_polyline(tail, Color(brush.lerp(PAPER, kick), a), 2.5, true)


func _pen_brace(at: Vector2, remaining: int, kick: float, a: float) -> void:
	draw_set_transform(at + Vector2(3, -4), _turn - 0.47)
	var plate := PackedVector2Array([Vector2(-20, -5), Vector2(-17, -8), Vector2(19, -6),
		Vector2(21, 2), Vector2(14, 6), Vector2(-19, 4)])
	draw_colored_polygon(plate, Color(DARK, a))
	plate.append(plate[0])
	draw_polyline(plate, Color(BRASS, a), 1.45, true)
	for i in range(3):
		var tint := SEAGLASS if i < remaining else DENIM.darkened(0.59)
		var peg := Vector2(-9 + i * 9, -2)
		draw_line(peg + Vector2(-1, 3), peg + Vector2(1, -3), Color(tint.lerp(PAPER, kick), a), 2.5, true)
	if kick > 0.01:
		var glint := Vector2(21, -7)
		draw_line(glint, glint + Vector2(29, -14) * kick, Color(PAPER, a * kick), 3.6, true)
		draw_line(glint, glint + Vector2(15, 13) * kick, Color(SEAGLASS, a * kick), 2.2, true)


func _salvage_stones(at: Vector2, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + 0.13)
	var clasp := PackedVector2Array([Vector2(-17, -14), Vector2(0, -17), Vector2(15, -13), Vector2(11, 0), Vector2(-14, 2)])
	draw_colored_polygon(clasp, Color(DARK, a))
	draw_line(clasp[0], clasp[2], Color(DENIM, a), 2.2, true)
	for i in range(4):
		var j := Vector2(-12 + i * 8.0, -4 + absf(1.5 - i) * 4.4)
		j += Vector2((i - 1.5) * 21 * kick, -18 * kick)
		var stone := PackedVector2Array([j + Vector2(-5, -4), j + Vector2(1, -8), j + Vector2(8, -3),
			j + Vector2(3, 7), j + Vector2(-3, 5)])
		draw_colored_polygon(stone, Color(DENIM.lerp(SEAGLASS, i * 0.27).lerp(PAPER, kick), a * 0.94))
		draw_line(stone[1], stone[3], Color(PAPER, a * (0.51 + kick * 0.43)), 1.2, true)


func _score_meter(at: Vector2, doubled: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.17)
	var center := Vector2(3, -7)
	draw_line(Vector2(-21, -7), Vector2(23, -5), Color(DARK.lightened(0.31), a), 6.8, true)
	var frame := PackedVector2Array([Vector2(-18, -11), Vector2(-12, -20), Vector2(13, -19), Vector2(20, -11),
		Vector2(18, 10), Vector2(-17, 10)])
	draw_colored_polygon(frame, Color(DARK, a))
	frame.append(frame[0])
	draw_polyline(frame, Color(DENIM.lightened(0.27), a), 2.3, true)
	draw_arc(center, 11.0, -PI, -0.03, 18, Color(PAPER.lerp(BRASS, 0.26), a * 0.87), 2.35, true)
	var angle := (-0.62 if doubled else -1.57) + 0.26 * sin(kick * TAU * 2.0) * kick
	draw_line(center, center + Vector2.from_angle(angle) * 11.0, Color(CORAL.lerp(PAPER, kick * 0.63), a), 2.5, true)
	for i in range(2):
		draw_rect(Rect2(Vector2(-10 + i * 11, 2), Vector2(7, 4)), Color(BRASS if doubled or i == 0 else PURPLE, a))


func _stud_wrap(at: Vector2, charge: int, total: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + 0.85)
	var band := PackedVector2Array([Vector2(-19, -4), Vector2(-10, -9), Vector2(17, -9),
		Vector2(21, -1), Vector2(14, 7), Vector2(-15, 8), Vector2(-19, -4)])
	draw_colored_polygon(band, Color(PURPLE, a * 0.97))
	draw_polyline(band, Color(BRASS, a * 0.90), 1.25, true)
	var shown := clampi(total, 1, 5)
	var remaining := clampi(ceili(float(charge * shown) / maxf(1.0, float(total))), 0, shown)
	for i in range(shown):
		var center := Vector2((i - (shown - 1) * 0.5) * 6.0, -1.6 - 1.8 * kick)
		var tint := CORAL.lerp(PAPER, minf(1.0, kick + i * 0.11)) if i < remaining else DARK
		draw_circle(center, 2.9, Color(DARK, a), true, -1.0, true)
		draw_circle(center, 2.2, Color(tint, a), true, -1.0, true)


func _receipt_pocket(at: Vector2, ready: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.20)
	var paper := PackedVector2Array([Vector2(-9, 0), Vector2(-10, -13), Vector2(8, -13),
		Vector2(10, -9), Vector2(11, 3)])
	for i in range(paper.size()):
		paper[i] += Vector2(2.4, -8.0) * kick
	draw_colored_polygon(paper, Color(PAPER.lerp(DENIM, 0.53 if not ready else 0.05), a))
	for i in range(2):
		var y := -9.0 + i * 3.7 - 8.0 * kick
		draw_line(Vector2(-6, y), Vector2(5 - i * 2, y), Color(PURPLE, a * 0.72), 1.15, true)
	var pocket := PackedVector2Array([Vector2(-14, -4), Vector2(13, -5), Vector2(12, 9),
		Vector2(5, 13), Vector2(-9, 10), Vector2(-14, -4)])
	draw_colored_polygon(pocket, Color(DARK.lightened(0.19), a))
	draw_polyline(pocket, Color(PINK, a * 0.80), 1.65, true)
	_stitches(Vector2(-10, 0), Vector2(10, -1), 5, Color(PAPER, a * 0.72))


func _heel_clip(at: Vector2, side: float, ready: bool, kick: float, a: float) -> void:
	draw_set_transform(at + Vector2(-side * 4.0, -4.0), _turn + side * 0.11)
	var pad := PackedVector2Array([Vector2(-11, 0), Vector2(-6, -5), Vector2(10, -7),
		Vector2(13, -4), Vector2(7, 1), Vector2(-11, 0)])
	var hue := PINK if side > 0 else SEAGLASS
	draw_colored_polygon(pad, Color(DARK, a))
	draw_polyline(pad, Color(hue, a * (0.66 if ready else 0.43) + a * kick * 0.22), 1.55, true)
	for i in range(3):
		var start := Vector2(-3 + i * 4, -1) - Vector2(0, kick * 9.0)
		draw_line(start, start + Vector2(3, -3), Color(hue.lerp(PAPER, kick), a * (0.89 if ready else 0.45)), 1.15, true)


func _button_strip(at: Vector2, step: int, ready: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.27)
	var panel := PackedVector2Array([Vector2(-18, -9), Vector2(18, -9), Vector2(22, -4),
		Vector2(20, 7), Vector2(-17, 8), Vector2(-20, 3), Vector2(-18, -9)])
	draw_colored_polygon(panel, Color(DARK, a))
	draw_polyline(panel, Color(DENIM, a), 1.35, true)
	for i in range(3):
		var center := Vector2((i - 1) * 12.0 + 0.8, -1.0 + (1.9 * kick if i == 2 else 0.0))
		var hue := PINK if i == 1 else SEAGLASS
		var brightness := 1.0 if (ready and i < step) else 0.38
		hue = hue.lerp(PAPER, kick * 0.8)
		draw_rect(Rect2(center - Vector2(4.6, 4.3), Vector2(9.2, 8.6)), Color(hue, a * brightness))
		var letter := PackedVector2Array([center + Vector2(-2.8, -2.6), center + Vector2(2.3, -2.4),
			center + Vector2(-2.2, 2.1), center + Vector2(2.7, 2.2)])
		if i == 1:
			draw_line(letter[0], letter[3], Color(DARK, a * 0.82), 1.25, true)
			draw_line(letter[1], letter[2], Color(DARK, a * 0.82), 1.25, true)
		else:
			draw_polyline(letter, Color(DARK, a * 0.82), 1.25, true)


func _pen_keeper(at: Vector2, ready: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + 0.20)
	var link := PackedVector2Array([Vector2(5, -8), Vector2(-1, -6), Vector2(-13, 9),
		Vector2(-8, 13), Vector2(2, 3), Vector2(8, -4), Vector2(5, -8)])
	draw_colored_polygon(link, Color(DARK, a * 0.9))
	draw_polyline(link, Color(DENIM, a * (0.91 if ready else 0.6)), 2.1, true)
	var release := Vector2(5, -4) + Vector2(-7.0, -16.0) * kick
	draw_line(release, release - Vector2(13, -4), Color(SEAGLASS, a * (0.90 if ready else 0.48)), 2.4, true)
	draw_arc(release - Vector2(2, 0), 3.8, 0.0, TAU, 12, Color(PAPER, a * 0.79), 1.25, true)


func _member_pin(at: Vector2, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.16)
	var tag := PackedVector2Array([Vector2(-6, -7), Vector2(6, -6), Vector2(5, 3),
		Vector2(8, 16 + 4 * kick), Vector2(0, 13), Vector2(-7, 17 + 4 * kick), Vector2(-6, -7)])
	draw_colored_polygon(tag, Color(PINK.darkened(0.24), a))
	draw_polyline(tag, Color(BRASS, a), 1.3, true)
	draw_circle(Vector2(0, -4), 5.0, Color(PAPER, a), true, -1.0, true)
	draw_circle(Vector2(0, -4), 1.9, Color(PINK, a), true, -1.0, true)


func _pleat_stitch(at: Vector2, left: int, total: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn)
	var edge := PackedVector2Array([Vector2(-23, -6), Vector2(-12, -9), Vector2(2, -3), Vector2(18, 5)])
	draw_polyline(edge, Color(DARK, a * 0.91), 5.8, true)
	var count := clampi(total, 1, 12)
	var limit := clampi(ceili(float(left * count) / maxf(1.0, float(total))), 0, count)
	for i in range(count):
		var t := float(i) / maxf(1.0, count - 1.0)
		var point := edge[0].lerp(edge[-1], t) - Vector2(0, 5.0 * sin(t * PI))
		var hue := CORAL.lerp(PAPER, t * 0.72) if i < limit else PURPLE.lightened(0.17)
		var thread := Color(hue.lerp(PAPER, (1.0 - t) * kick), a)
		draw_line(point + Vector2(-2, 2), point + Vector2(1, -2.2), thread, 1.7, true)


func _aim_lens(at: Vector2, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.21)
	var clip := PackedVector2Array([Vector2(-14, 3), Vector2(-7, -6), Vector2(12, -6),
		Vector2(15, 3), Vector2(8, 8), Vector2(-14, 3)])
	draw_colored_polygon(clip, Color(DARK, 0.96 * a))
	draw_polyline(clip, Color(SEAGLASS, a * 0.84), 1.45, true)
	var at_lens := Vector2(7, 0)
	draw_arc(at_lens, 5.2, 0.0, TAU, 23, Color(PAPER, a * 0.91), 1.3, true)
	draw_circle(at_lens + Vector2(1, -1), 3.0, Color(SEAGLASS.lerp(PAPER, kick), a), true, -1.0, true)
	var rays := PackedVector2Array([at_lens + Vector2(8, -2.0), at_lens + Vector2(18 + 13 * kick, -10.0),
		at_lens + Vector2(15 + 15 * kick, 7.0)])
	draw_colored_polygon(rays, Color(SEAGLASS, a * kick * 0.58))


func _mod_holder(at: Vector2, slots: int, open: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + (0.10 if open else -0.31))
	var shown := clampi(slots, 1, 3)
	var width := 25.0 if open else 16.0
	var tall := 17.0 if open else 10.0
	draw_rect(Rect2(-width, -tall * 0.45, width * 2.0, tall), Color(DARK, a * 0.98))
	draw_rect(Rect2(-width, -tall * 0.45, width * 2.0, tall), Color(BRASS, a * 0.94), false, 1.35)
	for i in range(shown):
		var center := Vector2(((i + 0.5) / shown * 2.0 - 1.0) * width, -tall * 0.26)
		center.y -= 7.0 * kick * (1.0 - i * 0.22)
		var shade: Color = [PINK, DENIM, SEAGLASS][i]
		var k := tall * 0.52
		var label := Rect2(center - Vector2(k, k) * 0.54, Vector2(k, k))
		draw_rect(label.grow(0.85), Color(DARK, a))
		draw_rect(label, Color(shade.lerp(PAPER, kick * 0.44), a))
		draw_line(center - Vector2(k * 0.29, k * 0.2), center + Vector2(k * 0.17, k * 0.22), Color(PAPER, a * 0.87), 1.2, true)


func _cost_tools(at: Vector2, ready: bool, kick: float, a: float) -> void:
	draw_set_transform(at, _turn + 0.16)
	var frame := PackedVector2Array([Vector2(-13, -6), Vector2(10, -8), Vector2(14, -1),
		Vector2(13, 9), Vector2(-12, 11), Vector2(-13, -6)])
	draw_colored_polygon(frame, Color(PURPLE, a * 0.97))
	draw_polyline(frame, Color(BRASS, a * 0.85), 1.4, true)
	for i in range(3):
		var x := Vector2(-7 + 7 * i, -2)
		var heat := clampf(1.2 * kick - i * 0.15, 0.0, 1.0)
		var lamp := DENIM.lerp(PINK, 0.36 * i).lerp(PAPER, heat)
		draw_rect(Rect2(x - Vector2(2.2, 1.1 + heat), Vector2(4.4, 8.0)),
			Color(lamp if ready or heat > 0.22 else PURPLE.lightened(0.21), a))
	draw_line(Vector2(-7, 8), Vector2(10, 6), Color(BRASS, a), 1.12, true)


func _recovery_charm(at: Vector2, remaining: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.35 + kick * 0.28)
	draw_line(Vector2(0, -14), Vector2(1, -1), Color(BRASS, a), 2.15, true)
	var ring := Vector2(1, 7)
	draw_circle(ring, 9.5, Color(DARK, a), true, -1.0, true)
	draw_arc(ring, 9.1, 0.0, TAU, 28, Color(PINK.lerp(PAPER, kick), a), 2.0, true)
	for i in range(clampi(remaining, 1, 8)):
		var angle := -PI / 2.0 + TAU * (float(i) + 0.5) / 8.0
		var point := ring + Vector2.from_angle(angle) * 5.8
		draw_circle(point, 1.35, Color(PAPER, a * 0.93), true, -1.0, true)
	if kick > 0.03:
		var trail := (1.0 - kick) * Vector2(16, -24)
		draw_arc(ring + trail, 7.0 + 11.0 * (1.0 - kick), -2.3, 1.04, 24, Color(PINK, a * kick), 1.8, true)


func _vibration_coil(at: Vector2, bpm: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.54)
	var stored := clampf(float(bpm) / 140.0, 0.0, 1.0)
	var span := 11.0 + stored * 10.0
	var links := PackedVector2Array()
	for i in range(12):
		var u := i / 11.0
		var wobble := (1.6 + 2.4 * kick) * sin(_clock * (21.0 + bpm * 0.07) + u * PI * 2.4)
		links.append(Vector2(lerpf(-span, span, u), (-2.6 if i % 2 == 0 else 2.6) + wobble * sin(PI * u)))
	draw_polyline(links, Color(DARK, a * 0.95), 4.8, true)
	draw_polyline(links, Color(DENIM.lerp(PINK, 0.33 + 0.35 * kick), a), 2.0, true)
	for side: float in [-1.0, 1.0]:
		draw_rect(Rect2(Vector2(side * span - 2, -5), Vector2(4.0, 10.0)), Color(PAPER, a * 0.78))


func _dive_heel(at: Vector2, side: float, at_floor: bool, kick: float, a: float) -> void:
	draw_set_transform(at + Vector2(side * 5.0, -1.0), _turn * 0.62)
	var lip := 7.0 - kick * 3.2
	var contact := PackedVector2Array([Vector2(-12, 1), Vector2(-9, -lip), Vector2(13, -lip - 2),
		Vector2(16, -2), Vector2(10, 4), Vector2(-12, 1)])
	draw_colored_polygon(contact, Color(DARK, a))
	var ion := SEAGLASS.lerp(DENIM, 0.37 if at_floor else 0.67).lerp(PAPER, kick * 0.56)
	draw_polyline(contact, Color(ion, a * 0.93), 1.7, true)
	for i in range(3):
		var q := Vector2(-5 + i * 6, -lip + 2)
		draw_line(q, q + Vector2(3, 4), Color(ion, a * (0.86 if at_floor else 0.49)), 1.25, true)
	if kick > 0.015:
		var wake := Vector2(0, 4.2 + (1.0 - kick) * 12.0)
		var s := Vector2(9 + (1.0 - kick) * 8, 0)
		draw_line(wake - s, wake + s, Color(PAPER, kick * a * 0.87), 1.6, true)


func _zenith_crystals(at: Vector2, contracts: int, a: float) -> void:
	draw_set_transform(at, _turn - 0.34)
	var count := clampi(contracts, 1, 4)
	for i in range(count):
		var seat := Vector2((float(i) - (count - 1) * 0.5) * 7.5, -2.0 - i * 4.0)
		var length := 14.0 - 1.9 * i
		var path := PackedVector2Array([seat + Vector2(-3, -length), seat + Vector2(5, -length * 0.66),
			seat + Vector2(6, length * 0.32), seat + Vector2(-2, length * 0.71),
			seat + Vector2(-7, length * 0.16), seat + Vector2(-3, -length)])
		var quartz := Color("#6888d8").lerp(SEAGLASS, float(i) * 0.14)
		draw_colored_polygon(path, Color(quartz.darkened(0.26), a * 0.96))
		draw_polyline(path, Color(DARK, a), 2.3, true)
		draw_line(path[0], path[2] + Vector2(0, -0.8), Color(quartz.lightened(0.26), a), 1.65, true)
		draw_line(path[3], path[4], Color(PAPER, a * 0.77), 1.15, true)


func _clover_vine(at: Vector2, remaining: int, kick: float, a: float) -> void:
	draw_set_transform(at, _turn - 0.45)
	var stem := PackedVector2Array([Vector2(-8, 12), Vector2(-3, 6), Vector2(1, -5), Vector2(4, -13)])
	draw_polyline(stem, Color(DARK, a), 4.3, true)
	draw_polyline(stem, Color(Color("#809974"), a), 1.85, true)
	var count := clampi(remaining, 1, 4)
	for i in range(count):
		var p := stem[mini(i, stem.size() - 1)]
		var side := -1.0 if i % 2 == 0 else 1.0
		p += Vector2(1.5 * sin(_clock * 2.3 + i) * side, -1.5)
		var petal := PackedVector2Array([p, p + Vector2(side * 13, -5), p + Vector2(side * 12, -14),
			p + Vector2(side * 5, -11), p])
		draw_colored_polygon(petal, Color(Color("#bad693").lerp(PINK, i * 0.17), a))
		draw_polyline(petal, Color(Color("#4b6650"), a * 0.91), 1.2, true)
		draw_line(p, p.lerp(petal[2], 0.57), Color(PAPER, a * 0.9), 1.1, true)
	if kick > 0.035:
		var fall := Vector2(22 + 22.0 * (1.0 - kick), -10 + 56.0 * (1.0 - kick) * (1.0 - kick))
		draw_colored_polygon(PackedVector2Array([fall, fall + Vector2(10, 2), fall + Vector2(7, -5)]),
			Color(PINK.lerp(BRASS, 0.47), a * kick))


func _stitches(start: Vector2, end: Vector2, count: int, ink: Color) -> void:
	var span := end - start
	for i in range(count):
		var at := start + span * i / float(count)
		draw_line(at, at + span / count * 0.5, ink, 1.1, true)
