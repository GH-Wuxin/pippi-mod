extends Node2D

const IMPACTS := preload("res://Pippi/images/act4/performance/impacts.png")
const GEAR := preload("res://Pippi/images/act4/performance/instruments.png")
const INK := preload("res://Pippi/scenes/act4/ppy_strokes.gdshader")
enum Art { PINK, ROSE_HIT, BLUE, BLUE_HIT, ARC, SPIRAL, CUT, ERUPT, WIND, AMBER, ICE, RUBY,
	PINK_PLATE, ICE_PLATE, CRACK, DUST, PINK_KEY, BLUE_KEY, RED_KEY, BASE, NOTE, CURSE,
	TICKET, REWIND, HUB, GAUGE, GOLD_FLOW, GLINT, GLASS, RIPPLE, VENOM, COLUMN }
enum Way { WHOLE, LEFT, OUT, DOWN, IN, RIGHT, DIAGONAL }
enum Path { FLY, BURST, SHARD, ARC, CARD, WAVE, HOLD, PULL }
const X := [0, 312, 626, 939, 1254]
const Y := [0, 313, 629, 927, 1254]
const GEAR_X := [0, 310, 620, 936, 1254]
const GEAR_Y := [0, 311, 635, 926, 1254]

class Stroke:
	var art: int
	var path: int
	var way: int
	var from: Vector2
	var to: Vector2
	var bend := Vector2.ZERO
	var size: Vector2
	var start: float
	var life: float
	var tilt := 0.0
	var spin := 0.0
	var alpha := 1.0
	var mirror := false
	var seed_value: float


static var _material: ShaderMaterial
var _time := 0.0
var _serial := 0
var _live: Array[Stroke] = []


func _ready() -> void:
	if _material == null:
		_material = ShaderMaterial.new()
		_material.shader = INK
	material = _material
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	set_process(not _live.is_empty())


static func rect(art: int) -> Rect2:
	var x := GEAR_X if art >= 16 else X
	var y := GEAR_Y if art >= 16 else Y
	var u := art % 4
	var v := (art % 16) >> 2
	return Rect2(x[u] + 2, y[v] + 2, x[u + 1] - x[u] - 4, y[v + 1] - y[v] - 4)


static func stamp(canvas: Node2D, art: int, center: Vector2, size: Vector2, angle: float, alpha: float,
		flip := false, tint := Color.WHITE) -> void:
	if alpha <= 0.002 or size.x < 0.1 or size.y < 0.1:
		return
	canvas.draw_set_transform(center, angle, Vector2(-1 if flip else 1, 1))
	canvas.draw_texture_rect_region(GEAR if art >= 16 else IMPACTS, Rect2(-size * 0.5, size),
		rect(art), Color(tint, alpha), false, true)
	canvas.draw_set_transform(Vector2.ZERO)


func emit(art: int, path: int, way: int, origin: Vector2, end: Vector2, size: Vector2,
		life: float, tilt := 0.0, delay := 0.0, spin := 0.0, alpha := 1.0) -> Stroke:
	var s := Stroke.new()
	s.art = art
	s.path = path
	s.way = way
	s.from = origin
	s.to = end
	s.size = size
	s.start = _time + delay
	s.life = life
	s.tilt = tilt
	s.spin = spin
	s.alpha = alpha
	_serial += 1
	s.seed_value = fposmod(float(_serial) * 0.61803, 1.0)
	_live.append(s)
	set_process(true)
	queue_redraw()
	return s


func scatter(art: int, at: Vector2, count: int, spread: float, size: float, delay := 0.0, angle := -1.57) -> void:
	# Visual variation uses its own sequence. Never consume the run's random draws.
	for i in range(count):
		var p := fposmod(float(_serial + i) * 0.382, 1.0)
		var dir := Vector2.from_angle(angle + (float(i + 0.45) / count - 0.5) * 3.95)
		var end := at + dir * spread * (0.49 + 0.60 * p) + Vector2.DOWN * spread * 0.58
		var fleck := emit(art, Path.SHARD, Way.WHOLE, at, end, Vector2(0.79, 1) * size * (0.6 + 0.7 * p),
			0.31 + 0.21 * p, dir.angle(), delay + p * 0.033, -3.2 + p * 7.0)
		fleck.bend = Vector2(0, -spread * (0.28 + 0.26 * p))


func _process(delta: float) -> void:
	_time += delta
	for i in range(_live.size() - 1, -1, -1):
		if _time >= _live[i].start + _live[i].life:
			_live.remove_at(i)
	queue_redraw()
	if _live.is_empty():
		set_process(false)


func _draw() -> void:
	for s in _live:
		var t := (_time - s.start) / s.life
		if t < 0.0 or t >= 1.0:
			continue
		var out := 1.0 - pow(1.0 - t, 3.0)
		var p := t
		var size := s.size
		var a := smoothstep(0.0, 0.040, t) * (1.0 - smoothstep(0.56, 1.0, t))
		var angle := s.tilt + t * s.spin
		match s.path:
			Path.BURST:
				p = out
				size *= 0.42 + 0.76 * out
			Path.FLY:
				size.x *= 0.54 + 0.55 * sin(PI * t)
			Path.SHARD:
				size.x *= 0.25 + 0.75 * absf(cos(t * 5.0 + s.seed_value))
				size *= 1.0 - 0.52 * t
			Path.ARC:
				p = out
				angle = s.tilt + out * s.spin
				size *= 0.67 + 0.42 * out
			Path.CARD:
				p = t * t
				size.x *= 0.17 + 0.83 * absf(cos(t * 5.4))
				size *= 1.0 - 0.47 * p
			Path.WAVE:
				p = out
				size *= Vector2(0.32 + out * 0.86, 0.55 + out * 0.59)
			Path.PULL:
				p = t * t
				size *= 1.0 - 0.74 * p
				a = smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.85, 1.0, t))
		var at := s.from.lerp(s.to, p) + s.bend * (4.0 * p * (1.0 - p))
		draw_set_transform(at, angle, Vector2(-1 if s.mirror else 1, 1))
		var data := Color(t, s.way / 8.0, s.seed_value, s.alpha * a)
		draw_texture_rect_region(GEAR if s.art >= 16 else IMPACTS, Rect2(-size * 0.5, size), rect(s.art), data, false, true)
	draw_set_transform(Vector2.ZERO)
