extends Node2D

const Brush := preload("res://Pippi/scenes/vfx/pippi_combat_fx_brush.gd")
const TIMES := [0.23, 0.44, 0.19, 0.23, 0.95, 0.33]
const PARCHMENT := Color("#e8d4b6")
const ROSE := Color("#b78387")
const MULBERRY := Color("#613841")
const CHARCOAL := Color("#312b2d")
const SAND := Color("#aa987d")
const HONEY := Color("#e7bd89")
const APPROACH_ROSE := Color("#ed819f")

enum Effect { BLACK, BLACK_END, FLASHLIGHT, STREAM, APPROACH, APPROACH_HIT }

@export var effect: Effect = Effect.BLACK
var charge := 0
var threshold := 2
var _age := 0.0
var _direction := 0.0
var _dust: Texture2D
var _slash: Texture2D


func _ready() -> void:
	Brush.prepare(self)
	_dust = Brush.texture(Brush.DUST)
	if effect in [Effect.STREAM, Effect.APPROACH_HIT]:
		_slash = Brush.texture(Brush.SLASH)
	_direction = float(get_instance_id() % 9) / 9.0


func _process(delta: float) -> void:
	_age += delta
	if _age >= TIMES[effect]:
		queue_free()
		return
	queue_redraw()


func _draw() -> void:
	var t := _age / float(TIMES[effect])
	match effect:
		Effect.BLACK, Effect.BLACK_END:
			_draw_shock(t, effect == Effect.BLACK_END)
		Effect.FLASHLIGHT:
			_draw_flash(t)
		Effect.STREAM:
			_draw_stream(t)
		Effect.APPROACH:
			_draw_approach()
		Effect.APPROACH_HIT:
			_draw_approach_hit(t)


func _draw_shock(t: float, ending: bool) -> void:
	var alpha := 1.0 - smoothstep(0.12, 1.0, t)
	var distance := (133.0 if ending else 77.0) * ease(t, 0.54)
	for i in range(9 if ending else 5):
		var heading := -2.99 + float(i) * (0.34 if ending else 0.63)
		var ray := Vector2.from_angle(heading + _direction * 0.30)
		var at := Vector2(0, 41) + ray * (16 + distance * (0.67 + float(i % 3) * 0.21))
		at.y += t * t * 35.0
		var size := (8.5 if ending else 5.7) * (0.66 + float(i % 3) * 0.20) * alpha
		_chip(at, ray, size, Color(SAND.lerp(CHARCOAL, 0.52 * (i % 2)), alpha))
		if i % 2 == 0:
			Brush.stamp(self, _dust, at - ray * 8.0, Vector2(43, 25) * (0.60 + t),
				Color(SAND, alpha * 0.45), heading)


func _draw_flash(t: float) -> void:
	var fade := 1.0 - smoothstep(0.12, 1.0, t)
	Brush.stamp(self, _dust, Vector2(0, -10.0 - 17.0 * t), Vector2(123, 111) * (0.8 + 0.22 * t),
		Color(HONEY, fade * 0.48), 0.6 - t)
	for i in range(5):
		var ray := Vector2.from_angle(-PI * (float(i) + 0.55) / 5.0)
		_chip(ray * (34.0 + 33.0 * t), ray, 4.3 * fade, Color(PARCHMENT, fade * 0.74))


func _draw_stream(t: float) -> void:
	var fade := 1.0 - smoothstep(0.24, 1.0, t)
	var tilt := lerpf(-0.82, 0.73, _direction)
	var axis := Vector2.from_angle(tilt)
	var advance := ease(t, 0.52)
	var stroke_at := axis * (advance * 62.0 - 21.0)
	var length := 246.0 + 39.0 * advance
	var frame := 1 if t < 0.60 else 2
	Brush.stamp(self, _dust, stroke_at * 0.40, Vector2(126, 89) * (0.68 + 0.44 * advance),
		Color(MULBERRY, fade * 0.61), tilt - advance)
	Brush.stamp(self, _slash, stroke_at, Vector2(length, 88), Color(ROSE, fade * 0.92), tilt, frame)
	Brush.stamp(self, _slash, stroke_at + axis * 8.0, Vector2(length * 0.83, 42), Color(PARCHMENT, fade), tilt, frame)
	for i in range(7):
		var ray := Vector2.from_angle(tilt + TAU * float(i) / 7.0)
		var at := ray * (14.0 + advance * (43.0 + float(i % 3) * 20.0))
		_chip(at, ray, (4.0 + float(i % 3) * 2.0) * fade, Color(PARCHMENT.lerp(ROSE, 0.44), fade * 0.77))


func _draw_approach() -> void:
	var t := smoothstep(0.02, 0.32, _age)
	var alpha := smoothstep(0.0, 0.062, _age) * (1.0 - smoothstep(0.65, 0.95, _age))
	var radius := lerpf(90.0 + float(charge) * 16.0, 27.0, t)
	var ink := APPROACH_ROSE if charge < threshold else HONEY
	draw_circle(Vector2.ZERO, 25.0, Color(MULBERRY, 0.16 * alpha), true, -1.0, true)
	draw_arc(Vector2.ZERO, 25.0, 0.0, TAU, 48, Color(PARCHMENT, 0.49 * alpha), 1.9, true)
	draw_arc(Vector2.ZERO, radius, 0.0, TAU, 72, Color(CHARCOAL, 0.79 * alpha), 5.2, true)
	draw_arc(Vector2.ZERO, radius, 0.0, TAU, 72, Color(ink, alpha * 0.89), 2.5 + 0.36 * charge, true)
	for i in range(charge):
		var angle := -PI * 0.5 + (float(i) - (float(charge) - 1.0) * 0.5) * 0.42
		var ray := Vector2.from_angle(angle)
		draw_line(ray * (radius + 2.0), ray * (radius + 10.0), Color(ink, 0.82 * alpha), 2.4, true)
	var at := Vector2(7, 6)
	draw_circle(at, 3.0 + 2.2 * t, Color(ink, alpha), true, -1.0, true)
	draw_circle(at, 1.9, Color(PARCHMENT, alpha * t), true, -1.0, true)


func _draw_approach_hit(t: float) -> void:
	var fade := 1.0 - smoothstep(0.05, 1.0, t)
	var axis := Vector2.from_angle(-0.20)
	var thrust := Vector2(55.0 * ease(t, 0.48), -9)
	Brush.stamp(self, _slash, thrust, Vector2(171, 61), Color(ROSE, fade * 0.85), -0.20, 1 if t < 0.5 else 2)
	Brush.stamp(self, _slash, thrust + axis * 2.0, Vector2(145, 31), Color(PARCHMENT, fade), -0.20, 1)
	Brush.stamp(self, _dust, Vector2(25.0 * t, -8), Vector2(106, 91) * t, Color(SAND, 0.62 * fade), 0.36)
	for i in range(6):
		var ray := axis.rotated(-1.25 + float(i) * 0.48)
		_chip(ray * (24.0 + 72.0 * ease(t, 0.58)), ray, 5.7 * fade, Color(PARCHMENT, 0.76 * fade))


func _chip(at: Vector2, axis: Vector2, size: float, tint: Color) -> void:
	if size < 0.25:
		return
	var edge := axis.orthogonal() * size * 0.42
	draw_colored_polygon(PackedVector2Array([
		at + axis * size, at + edge, at - axis * size * 0.57, at - edge * 0.68,
	]), tint)
