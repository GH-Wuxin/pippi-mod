extends Node2D

const INK := Color("#413045")
const BINDING := Color("#5e7859")
const STRAP := Color("#d4bd84")
const SHEET := Color("#fff1bc")
var _kept := 0
var _presence := 0.0
var _open := 0.0


func hold(count: int) -> void:
	_kept = count


func resolve() -> void:
	_open = 0.49


func follow(at: Vector2, tilt: float, delta: float) -> void:
	position = at
	rotation = tilt
	_presence = move_toward(_presence, 1.0 if _kept > 0 else 0.0, delta * 8.3)
	_open = maxf(0.0, _open - delta)
	visible = _presence > 0.005 or _open > 0.0
	if visible:
		queue_redraw()


func _draw() -> void:
	var sweep := 1.0 - _open / 0.49
	var push := sin(sweep * PI) if _open > 0.0 else 0.0
	var a := maxf(_presence, 0.82 * push)
	var folder := PackedVector2Array([Vector2(-20, -11), Vector2(-11, -16), Vector2(16, -15),
		Vector2(22, -7), Vector2(18, 10), Vector2(-18, 15), Vector2(-20, -11)])
	draw_colored_polygon(folder, Color(INK, a))
	for i in range(clampi(_kept, 1, 3)):
		var top := Vector2(-11 - i * 0.9, -13 - i * 3.5 - push * (8 + i * 2))
		var page := PackedVector2Array([top, top + Vector2(24, -2), top + Vector2(25, 21), top + Vector2(2, 24)])
		draw_colored_polygon(page, Color(SHEET.lerp(STRAP, i * 0.19), a * 0.96))
		draw_line(top + Vector2(4, 4), top + Vector2(17, 3), Color(BINDING, a * 0.85), 1.55, true)
	var cover := PackedVector2Array([Vector2(-20, -4), Vector2(6, -9), Vector2(21, -6),
		Vector2(19, 12), Vector2(-18, 16), Vector2(-20, -4)])
	draw_colored_polygon(cover, Color(BINDING, a))
	draw_polyline(cover, Color(STRAP, 0.91 * a), 1.5, true)
	draw_line(Vector2(8, -7), Vector2(9, 6 + push * 3), Color(STRAP, a), 3.3, true)
	draw_circle(Vector2(9, 6 + push * 3), 2.5, Color(INK, a), true, -1.0, true)
	if push > 0.015:
		var ribbon := Vector2(13 + 25 * sweep, -19 - 34 * sweep)
		draw_arc(ribbon, 8.0 + 11.0 * sweep, -1.74, 1.89, 21, Color(SHEET, push * 0.83), 1.6, true)
