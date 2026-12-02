extends Node2D

const INK := Color("#4e3b46")
const COPPER := Color("#c28956")
const GOLD := Color("#f4bf71")
const IVORY := Color("#fff1b4")
const SETTLE := 0.46

var _charges := 0
var _presence := 0.0
var _open := SETTLE
var _chip := SETTLE


func apply(charges: int, added: bool, spent: bool) -> void:
	_charges = charges
	if added:
		_open = 0.0
	if spent:
		_chip = 0.0


func follow(at: Vector2, tilt: float, delta: float, alive: bool) -> void:
	position = at
	rotation = tilt
	_presence = move_toward(_presence, 1.0 if _charges > 0 else 0.0, delta * 8.0)
	_open = minf(SETTLE, _open + delta)
	_chip = minf(SETTLE, _chip + delta)
	visible = alive and (_presence > 0.003 or _chip < SETTLE)
	if visible:
		queue_redraw()


func _draw() -> void:
	if _presence > 0.003:
		var fold := smoothstep(0.0, 0.20, _open)
		var size := lerpf(15.0, 10.5, fold)
		for step in range(clampi(_charges, 1, 3) - 1, -1, -1):
			var at := Vector2(-2.7 * step, 3.2 * step)
			var frame := _cut(at, size)
			draw_colored_polygon(frame, Color(INK, _presence))
			draw_polyline(frame, Color(GOLD, _presence * (0.94 - 0.17 * step)), 1.4, true)
			if step == 0:
				var inset := _cut(at, size * 0.66)
				draw_colored_polygon(inset, Color(GOLD.lerp(IVORY, 1.0 - fold), _presence))
				var shade := PackedVector2Array([inset[0], inset[1], inset[2], at + Vector2(0, 3)])
				draw_colored_polygon(shade, Color(COPPER, 0.8 * _presence))
	if _chip < SETTLE:
		var t := _chip / SETTLE
		var a := 1.0 - smoothstep(0.16, 1.0, t)
		for i in range(5):
			var angle := -0.79 + i * 0.43
			var out := Vector2.from_angle(angle) * (7.0 + (24.0 + 4 * i) * ease(t, 0.45))
			var at := out + Vector2(0, 10.0 * t * t)
			var path := _cut(at, (5.7 - i * 0.52) * a)
			draw_colored_polygon(path, Color(IVORY.lerp(COPPER, i * 0.17), a))


func _cut(at: Vector2, size: float) -> PackedVector2Array:
	return PackedVector2Array([
		at + Vector2(-0.12, -1.0) * size, at + Vector2(0.66, -0.42) * size,
		at + Vector2(0.57, 0.47) * size, at + Vector2(0.11, 1.0) * size,
		at + Vector2(-0.72, 0.33) * size, at + Vector2(-0.64, -0.53) * size,
		at + Vector2(-0.12, -1.0) * size,
	])
