extends Node2D

signal painted_contact(point: Vector2)

const Brush := preload("res://Pippi/scenes/vfx/pippi_combat_fx_brush.gd")
const Moves := preload("res://Pippi/scenes/creature_visuals/pippi_card_choreography.gd")
const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Painting := preload("res://Pippi/scenes/vfx/pippi_attack_painting.gd")
const Chart := preload("res://Pippi/scenes/vfx/pippi_chart_attacks.gd")

enum Accent { FRACTURE = 1, METAL_FLECKS, SHIELD_CHIP, CARD_DRAW, FARM_TICKET,
	BOUNTY_PAID, UPGRADE_EMBER, COST_TURN }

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


class Hit:
	var center: Vector2
	var floor: Vector2
	var source: Vector2
	var time: float
	var beat: int

	func _init(at: Vector2, feet: Vector2, start: Vector2, age: float, index: int) -> void:
		center = at
		floor = feet
		source = start
		time = age
		beat = index

var strike_count := 0
var style := 0
var accent_kind := 0
var phase := 0
var _age := 0.0
var _finished := -1.0
var _caster_floor := Vector2.ZERO
var _figure: Node2D
var _centers: Array[Vector2] = []
var _feet: Array[Vector2] = []
var _strike_marks: Array[Hit] = []
var _accent_anchor := Vector2.ZERO
var _accent_size := 1.0
var _dust: Texture2D
var _ground: Texture2D
var _pigment: Node2D


func _ready() -> void:
	Brush.prepare(self)
	_dust = Brush.texture(Brush.DUST)
	_ground = Brush.texture(Brush.GROUND_DUST)
	_pigment = Pigment.layer(self, _draw_pigment)


func begin(kind: int, actor_floor: Vector2, centers: Array[Vector2], feet: Array[Vector2], beat: int,
		figure: Node2D = null) -> void:
	style = kind
	phase = beat
	_caster_floor = actor_floor
	_figure = figure
	_centers = centers
	_feet = feet


func strike(point: Vector2, beat: int) -> void:
	strike_count += 1
	_strike_marks.append(Hit.new(point, _floor_for(point), _source_point(), _age, beat))
	painted_contact.emit(point)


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
	_pigment.queue_redraw()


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


func _draw_pigment(canvas: Node2D) -> void:
	if accent_kind > 0:
		return
	var from := to_local(_source_point())
	if strike_count == 0 and not _centers.is_empty() and _finished < 0.0:
		Painting.windup(canvas, style, from, to_local(_centers[0]), _age / 0.38)
	var last_beat := -100
	for hit in _strike_marks:
		var t := clampf((_age - hit.time) / CONTACT_TIME, 0.0, 1.0)
		var start := to_local(hit.source)
		if hit.beat != last_beat:
			_group_frame(canvas, start, hit, t)
			last_beat = hit.beat
		Painting.contact(canvas, style, to_local(hit.center), to_local(hit.floor) - Vector2(0, 15),
			start, hit.beat, phase, t)


func _group_frame(canvas: Node2D, from: Vector2, first: Hit, t: float) -> void:
	if (style not in [Moves.Style.FULL_SCREEN_JUMP, Moves.Style.REPEAT_SLIDER, Moves.Style.COMBO_X2] or
			(style == Moves.Style.COMBO_X2 and phase == 0)):
		return
	var left: Vector2 = first.center
	var right: Vector2 = first.center
	for hit in _strike_marks:
		if hit.beat == first.beat:
			if hit.center.x < left.x:
				left = hit.center
			if hit.center.x > right.x:
				right = hit.center
	match style:
		Moves.Style.FULL_SCREEN_JUMP:
			Chart.screen_sweep(canvas, from, to_local(left), to_local(right), first.beat, t)
		Moves.Style.REPEAT_SLIDER:
			Chart.slider_beat(canvas, to_local(left), to_local(right), first.beat, t)
		Moves.Style.COMBO_X2:
			Chart.combo_sweep(canvas, from, to_local(right), t)


func _source_point() -> Vector2:
	if style == Moves.Style.OVERAIM_BOUNCE and _centers.size() > 1:
		return _centers[0]
	if (style in [Moves.Style.JUMP, Moves.Style.FULL_SCREEN_JUMP, Moves.Style.AIM_LOCK, Moves.Style.COMBO_X2, Moves.Style.COMBO]
			and is_instance_valid(_figure)):
		var source: Vector2 = _figure.signature_source_point(style)
		if source.is_finite():
			return source
	return _caster_floor + Vector2(64, -104)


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




func _flakes(at: Vector2, tint: Color, size: float, t: float, count: int, angle: float) -> void:
	var fade := 1.0 - smoothstep(0.19, 1.0, t)
	for i in range(count):
		var axis := Vector2.from_angle(angle + TAU * float(i) / count)
		var flight := (18.0 + ease(t, 0.52) * (62.0 + 34.0 * (i % 4))) * size
		var position := at + axis * flight + Vector2(0, 39.0 * t * t)
		_shard(position, axis.rotated(t * 2.5), (6.8 + float(i % 4) * 1.8) * fade * size,
			Color(tint.lerp(BONE, 0.48 + float(i % 2) * 0.24), fade))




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
		Accent.BOUNTY_PAID:
			_paper(at + Vector2(61.0, -32.0 - 19.0 * t), 52.0, -0.19 + 0.22 * t, Color(COPPER, fade * 0.91))
			_flakes(at + Vector2(56, -20), BONE, 0.71, t, 7, -0.48)
		Accent.UPGRADE_EMBER:
			_flakes(at - Vector2(0, 16), ORANGE, 1.35, t, 14, -0.78)
			Brush.stamp(self, _dust, at - Vector2(0, 47.0 * t), Vector2(153, 126) * (0.6 + t),
				Color(ORANGE, 0.56 * fade), t)
		Accent.COST_TURN:
			_paper(at + Vector2(0, -9 * sin(PI * t)), 25.0 * absf(cos(PI * t)), -0.64 + t * 1.27,
				Color(IVORY, fade * 0.96))
