extends Node2D

const Brush := preload("res://Pippi/scenes/vfx/pippi_combat_fx_brush.gd")
const Moves := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")

enum Shape { STROKE, CRASH, SCRAPE, METAL, PRESS, PAPER }
enum Accent { FRACTURE = 1, METAL_FLECKS, SHIELD_CHIP, CARD_DRAW, FARM_TICKET,
	INK_STAMP, BOUNTY_PAID, UPGRADE_EMBER, ARTIFACT_CLASP, STRENGTH_DUST, COST_TURN }

const BONE := Color("#f9e1b9")
const SAND := Color("#b9a28a")
const SOOT := Color("#30272b")
const ROSE := Color("#ba797d")
const COPPER := Color("#d39b5e")
const SLATE := Color("#a4b1b1")
const ORANGE := Color("#e99157")
const IVORY := Color("#f9edda")
const CONTACT_TIME := 0.43
const RETIRE := 0.57

# Form, local paint, scale and angle of each contact. The bright center is brief;
# slower dust and chips carry the motion after the contact has already resolved.
const CONTACTS := {
	Moves.Style.TOUCH: [Shape.PRESS, COPPER, 1.12, 0.0],
	Moves.Style.OOPARTS: [Shape.METAL, COPPER, 1.24, 0.18],
	Moves.Style.HARD_ROCK: [Shape.CRASH, Color("#bd794c"), 1.42, -0.15],
	Moves.Style.SIDE_TO_SIDE: [Shape.STROKE, SLATE, 1.12, -0.51],
	Moves.Style.OVERAIM: [Shape.CRASH, Color("#ca845c"), 1.25, 0.02],
	Moves.Style.PEN_PRY: [Shape.STROKE, Color("#82a5b7"), 0.98, -1.03],
	Moves.Style.JUMP: [Shape.STROKE, Color("#dbb48e"), 1.31, 0.63],
	Moves.Style.FULL_SCREEN_JUMP: [Shape.SCRAPE, SLATE, 1.47, 0.0],
	Moves.Style.REPEAT_SLIDER: [Shape.SCRAPE, Color("#cbbb9e"), 0.83, 0.12],
	Moves.Style.RAPID: [Shape.CRASH, Color("#c79877"), 0.66, -0.28],
	Moves.Style.HIGH_AR: [Shape.STROKE, Color("#ce9d88"), 0.94, -0.13],
	Moves.Style.OPENER: [Shape.STROKE, Color("#dcbba0"), 0.69, 0.24],
	Moves.Style.ENDING_SPIKE: [Shape.CRASH, Color("#965f5c"), 1.37, 0.52],
	Moves.Style.FARM_PP: [Shape.PAPER, Color("#d49c78"), 0.85, -0.28],
	Moves.Style.COMBO_X2: [Shape.CRASH, Color("#b48685"), 1.15, -0.12],
	Moves.Style.FINGER_SWITCH: [Shape.STROKE, Color("#b5a5bb"), 0.82, -0.59],
	Moves.Style.FINGERLOCK: [Shape.CRASH, Color("#937484"), 0.82, 0.38],
	Moves.Style.AIM_LOCK: [Shape.STROKE, Color("#c0aa80"), 0.94, -0.04],
	Moves.Style.MAP_BOUNTY: [Shape.PAPER, Color("#b38361"), 0.96, -0.46],
	Moves.Style.DAIDAI_GENOME: [Shape.STROKE, ORANGE, 1.19, -0.71],
	Moves.Style.STRIKE: [Shape.CRASH, Color("#c79c82"), 0.90, -0.22],
	Moves.Style.COMBO: [Shape.STROKE, ROSE, 1.01, -0.45],
	Moves.Style.OVERAIM_BOUNCE: [Shape.METAL, SAND, 0.84, 0.29],
}

class Hit:
	var center: Vector2
	var floor: Vector2
	var time: float
	var beat: int

	func _init(at: Vector2, feet: Vector2, age: float, index: int) -> void:
		center = at
		floor = feet
		time = age
		beat = index

var strike_count := 0
var style := 0
var accent_kind := 0
var phase := 0
var _age := 0.0
var _finished := -1.0
var _landed := -1.0
var _first_beat := -1
var _caster_floor := Vector2.ZERO
var _centers: Array[Vector2] = []
var _feet: Array[Vector2] = []
var _strike_marks: Array[Hit] = []
var _accent_anchor := Vector2.ZERO
var _accent_size := 1.0
var _slash: Texture2D
var _dust: Texture2D
var _ground: Texture2D


func _ready() -> void:
	Brush.prepare(self)
	_slash = Brush.texture(Brush.SLASH)
	_dust = Brush.texture(Brush.DUST)
	_ground = Brush.texture(Brush.GROUND_DUST)


func begin(kind: int, actor_floor: Vector2, centers: Array[Vector2], feet: Array[Vector2], beat: int) -> void:
	style = kind
	phase = beat
	_caster_floor = actor_floor
	_centers = centers
	_feet = feet


func strike(point: Vector2, beat: int) -> void:
	strike_count += 1
	if _first_beat != beat:
		_landed = _age
		_first_beat = beat
	_strike_marks.append(Hit.new(point, _floor_for(point), _age, beat))


func finish() -> void:
	_finished = _age


func accent(kind: int, point: Vector2, size: float) -> void:
	accent_kind = kind
	_accent_anchor = point
	_accent_size = size
	_finished = 0.0


func _process(delta: float) -> void:
	_age += delta
	if _finished >= 0.0 and _age - _finished > RETIRE:
		queue_free()
		return
	while not _strike_marks.is_empty() and _age - _strike_marks[0].time > CONTACT_TIME:
		_strike_marks.pop_front()
	queue_redraw()


func _floor_for(point: Vector2) -> Vector2:
	var distance := 70.0 * 70.0
	var floor := point + Vector2(0, 63)
	for i in range(_centers.size()):
		var difference := _centers[i].distance_squared_to(point)
		if difference < distance:
			distance = difference
			floor = _feet[i]
	return floor


func _draw() -> void:
	if accent_kind > 0:
		_draw_accent(to_local(_accent_anchor), clampf(_age / RETIRE, 0.0, 1.0))
		return
	if style == Moves.Style.HIGH_AR and strike_count == 0 and not _centers.is_empty():
		_draw_focus(to_local(_centers[0]))
	if _landed >= 0.0 and style in [Moves.Style.JUMP, Moves.Style.FULL_SCREEN_JUMP, Moves.Style.OVERAIM,
		Moves.Style.HARD_ROCK, Moves.Style.ENDING_SPIKE, Moves.Style.SIDE_TO_SIDE]:
		var age := (_age - _landed) / 0.29
		var step := 108.0 if style in [Moves.Style.JUMP, Moves.Style.OVERAIM, Moves.Style.ENDING_SPIKE] else 63.0
		_footfall(to_local(_caster_floor) + Vector2(step, -9), 1.05, age, Color(SAND, 0.62))
	for hit in _strike_marks:
		_draw_contact(hit, clampf((_age - hit.time) / CONTACT_TIME, 0.0, 1.0))


func _draw_contact(hit: Hit, t: float) -> void:
	var spec: Array = CONTACTS[style]
	var shape: int = spec[0]
	var tint: Color = spec[1]
	var spread: float = spec[2]
	var angle: float = spec[3]
	var at := to_local(hit.center)
	var floor := to_local(hit.floor) - Vector2(0, 15)
	if (hit.beat % 2) == 1:
		angle *= -1.0
	if style == Moves.Style.COMBO_X2 and hit.beat > 0:
		shape = Shape.SCRAPE
		spread = 1.25
		tint = SLATE
	if style == Moves.Style.STRIKE:
		shape = [Shape.CRASH, Shape.STROKE, Shape.SCRAPE][phase % 3]
	if style == Moves.Style.RAPID and t < 0.48:
		at.y += -8.0 if hit.beat % 2 == 1 else 7.0
	match shape:
		Shape.STROKE:
			_cut(at, tint, angle, spread, t)
		Shape.CRASH:
			_crash(at, tint, angle, spread, t)
		Shape.SCRAPE:
			_scrape(at, floor, tint, hit.beat % 2 == 1, spread, t)
		Shape.METAL:
			_metal(at, tint, spread, t)
		Shape.PRESS:
			_press(at, floor, tint, spread, t)
		Shape.PAPER:
			_cut(at, tint, angle, spread, t)
			_paper(at + Vector2(53.0 * t, -36.0 * t), 22.0, -0.8 + 2.0 * t, Color(BONE, (1.0 - t) * 0.78))
	if style == Moves.Style.DAIDAI_GENOME:
		_flakes(at, ORANGE, spread, t, 11, angle)
	if style == Moves.Style.OVERAIM_BOUNCE and _centers.size() > 1:
		_bounce(to_local(_centers[0]), at, t)


func _draw_focus(at: Vector2) -> void:
	var t := smoothstep(0.09, 0.29, _age)
	var a := t * 0.86
	for side: float in [-1.0, 1.0]:
		var edge := at + Vector2(side * lerpf(79.0, 20.0, t), -24)
		draw_line(edge + Vector2(side * 22.0, -13), edge, Color(BONE, a), 2.9, true)


func _cut(at: Vector2, tint: Color, angle: float, size: float, t: float) -> void:
	var fast := ease(t, 0.49)
	var axis := Vector2.from_angle(angle)
	var core := 1.0 - smoothstep(0.25, 0.66, t)
	var wash := 1.0 - smoothstep(0.13, 1.0, t)
	var edge := at + axis * (105.0 * fast - 27.0) * size
	Brush.stamp(self, _ground, at - axis * (36.0 * fast), Vector2(204, 84) * size,
		Color(SOOT, wash * 0.70), angle)
	Brush.stamp(self, _slash, edge, Vector2(293, 105) * size,
		Color(tint, 0.96 * core), angle, 1 if t < 0.48 else 2)
	Brush.stamp(self, _slash, edge + axis * 13, Vector2(239, 59) * size,
		Color(IVORY, 0.96 * core), angle, 1 if t < 0.48 else 2)
	_flakes(at, tint, size, t, 8, angle)


func _crash(at: Vector2, tint: Color, angle: float, size: float, t: float) -> void:
	var flash := 1.0 - smoothstep(0.06, 0.42, t)
	var fade := 1.0 - smoothstep(0.15, 1.0, t)
	var puff := lerpf(0.53, 1.45, ease(t, 0.55))
	Brush.stamp(self, _dust, at + Vector2(9, -4), Vector2(148, 116) * size * puff, Color(SOOT, fade * 0.73), angle)
	Brush.stamp(self, _dust, at - Vector2(10, 2), Vector2(117, 80) * size * puff, Color(tint, fade * 0.78), -angle)
	_starburst(at, 77.0 * size * (0.60 + 0.54 * t), angle, Color(tint, flash * 0.97))
	_starburst(at, 56.0 * size * (0.65 + 0.36 * t), angle + 0.08, Color(BONE, flash * 0.94))
	_flakes(at, tint, size, t, 10, angle)


func _scrape(at: Vector2, floor: Vector2, tint: Color, reverse: bool, size: float, t: float) -> void:
	var sign_x := -1.0 if reverse else 1.0
	var angle := PI + 0.16 if reverse else -0.16
	var foot := floor + Vector2(sign_x * 88.0 * ease(t, 0.58), -10)
	_footfall(foot, 1.35 * size, t, Color(tint, 0.85))
	_cut(at + Vector2(-16.0 * sign_x, 17), tint, angle, size, t)


func _metal(at: Vector2, tint: Color, size: float, t: float) -> void:
	var fade := 1.0 - smoothstep(0.20, 1.0, t)
	var sweep := at + Vector2(95.0 * ease(t, 0.61) - 40.0, -16)
	Brush.stamp(self, _ground, sweep, Vector2(231, 94) * size,
		Color(tint.darkened(0.44), 0.73 * fade), 0.33)
	for i in range(6):
		var row := 1.0 if i >= 3 else 0.0
		var offset := Vector2((float(i % 3) - 1.0) * (32.0 + 61.0 * t), -40.0 + row * 54.0 + 40 * t * t)
		var length := (24.0 - 5.0 * float(i % 3)) * size * fade
		_shard(sweep + offset, Vector2.from_angle(-0.5 + i * 0.63 + 5 * t), length, Color(tint, fade * 0.96))
	_flakes(at, tint, size, t, 7, 0.13)


func _press(at: Vector2, floor: Vector2, tint: Color, size: float, t: float) -> void:
	var contact := 1.0 - smoothstep(0.10, 0.44, t)
	Brush.stamp(self, _slash, at - Vector2(0, 57.0 * contact), Vector2(217, 118) * size,
		Color(BONE, contact * 0.79), PI * 0.5, 1)
	_crash(at.lerp(floor, 0.41), tint, PI * 0.15, size, t)
	_footfall(floor, size * 1.22, t, Color(SAND, 0.91))


func _bounce(from: Vector2, at: Vector2, t: float) -> void:
	var start := from.lerp(at, 0.16)
	var progress := smoothstep(0.0, 0.34, t)
	var rock := start.lerp(at, progress) - Vector2(0, 62.0 * sin(PI * progress))
	_shard(rock, Vector2.from_angle(1.1 + 9.0 * t), 13.0, Color(COPPER, (1.0 - t) * 0.87))


func _footfall(at: Vector2, size: float, t: float, color: Color) -> void:
	if t >= 1.0 or t < 0.0:
		return
	var fade := (1.0 - smoothstep(0.1, 1.0, t)) * color.a
	var width := (95.0 + 122.0 * ease(t, 0.51)) * size
	Brush.stamp(self, _ground, at, Vector2(width, width * 0.33), Color(color, fade), 0.02)
	for side: float in [-1.0, 1.0]:
		var offset := Vector2(side * (28 + t * 38), -t * 20) * size
		Brush.stamp(self, _dust, at + offset, Vector2(48, 37) * (0.78 + t) * size,
			Color(color, fade * 0.54), side * 0.54)


func _flakes(at: Vector2, tint: Color, size: float, t: float, count: int, angle: float) -> void:
	var fade := 1.0 - smoothstep(0.19, 1.0, t)
	for i in range(count):
		var axis := Vector2.from_angle(angle + TAU * float(i) / count)
		var flight := (18.0 + ease(t, 0.52) * (62.0 + 34.0 * (i % 4))) * size
		var position := at + axis * flight + Vector2(0, 39.0 * t * t)
		_shard(position, axis.rotated(t * 2.5), (6.8 + float(i % 4) * 1.8) * fade * size,
			Color(tint.lerp(BONE, 0.48 + float(i % 2) * 0.24), fade))


func _starburst(at: Vector2, radius: float, angle: float, color: Color) -> void:
	if color.a < 0.01:
		return
	var points := PackedVector2Array()
	for i in range(12):
		var distance := radius * (0.67 + (i % 5) * 0.10) if i % 2 == 0 else radius * 0.23
		points.append(at + Vector2.from_angle(angle + float(i) * TAU / 12) * distance * Vector2(1.0, 0.76))
	draw_colored_polygon(points, color)


func _shard(at: Vector2, axis: Vector2, length: float, color: Color) -> void:
	if length < 0.42 or color.a < 0.01:
		return
	var cross := axis.orthogonal() * length * 0.61
	draw_colored_polygon(PackedVector2Array([
		at + axis * length, at + cross, at - axis * length * 0.55, at - cross * 0.76,
	]), color)


func _paper(at: Vector2, length: float, angle: float, color: Color) -> void:
	if length < 0.8 or color.a < 0.01:
		return
	draw_set_transform(at, angle)
	var half := length * 0.5
	draw_colored_polygon(PackedVector2Array([
		Vector2(-half, -0.28 * length), Vector2(half, -0.23 * length), Vector2(0.43 * length, 0.29 * length),
		Vector2(-0.37 * length, 0.32 * length), Vector2(-0.44 * length, 0.04 * length),
	]), color)
	draw_line(Vector2(-0.28 * length, 0), Vector2(0.27 * length, 0), Color(SOOT, color.a * 0.54), 2.0, true)
	draw_set_transform(Vector2.ZERO)


func _draw_accent(at: Vector2, t: float) -> void:
	var fade := 1.0 - smoothstep(0.19, 1.0, t)
	match accent_kind:
		Accent.FRACTURE:
			var start := at + Vector2(-28, -35)
			var split := PackedVector2Array([start, start + Vector2(23,12), start + Vector2(29,28),
				start + Vector2(59,36), start + Vector2(73,55)])
			draw_polyline(split, Color(SOOT, 0.83 * fade), 10.0, true)
			draw_polyline(split, Color(ROSE.lightened(0.21), fade * 0.78), 3.5, true)
		Accent.METAL_FLECKS:
			_metal(at + Vector2(0, 16), COPPER.darkened(0.17), 0.77, t)
		Accent.SHIELD_CHIP:
			_metal(at + Vector2(28, -7), SLATE, 0.74 * _accent_size, t)
		Accent.CARD_DRAW, Accent.FARM_TICKET:
			var part := Vector2(61, -11) + Vector2(t * 38, -38 * sin(PI * t))
			_paper(at + part, 44.0 if accent_kind == Accent.FARM_TICKET else 28.0, -0.62 + t * 1.7, Color(BONE, fade))
		Accent.INK_STAMP, Accent.BOUNTY_PAID:
			_paper(at + Vector2(61.0, -32.0 - 19.0 * t), 52.0, -0.19 + 0.22 * t, Color(COPPER, fade * 0.91))
			if accent_kind == Accent.BOUNTY_PAID:
				_flakes(at + Vector2(56, -20), BONE, 0.71, t, 7, -0.48)
		Accent.UPGRADE_EMBER:
			_flakes(at - Vector2(0, 16), ORANGE, 1.35, t, 14, -0.78)
			Brush.stamp(self, _dust, at - Vector2(0, 47.0 * t), Vector2(153, 126) * (0.6 + t),
				Color(ORANGE, 0.56 * fade), t)
		Accent.ARTIFACT_CLASP:
			for side: float in [-1.0, 1.0]:
				var hinge := at + Vector2(45.0 + side * lerpf(46.0, 9.0, ease(t, 0.39)), -14)
				_shard(hinge, Vector2.from_angle(-0.66 * side), 25.0 * fade, Color(COPPER, fade))
			_flakes(at + Vector2(44, -14), BONE, 0.46, t, 6, -0.54)
		Accent.STRENGTH_DUST:
			Brush.stamp(self, _dust, at + Vector2(15, 52.0 * t), Vector2(109, 87) * (0.65 + t),
				Color(ROSE.darkened(0.34), 0.78 * fade), t * 0.48)
			_flakes(at + Vector2(3, 35.0 * t), ROSE, 0.55, t, 8, 0.6)
		Accent.COST_TURN:
			_paper(at + Vector2(0, -9 * sin(PI * t)), 25.0 * absf(cos(PI * t)), -0.64 + t * 1.27,
				Color(IVORY, fade * 0.96))
