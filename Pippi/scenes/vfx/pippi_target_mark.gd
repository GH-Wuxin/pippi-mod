extends Node2D

const SHADE := Color("#231d38")
const VIOLET := Color("#b49bdd")
const PAPER := Color("#f2dbab")
const WAX := Color("#b45756")
const GOLD := Color("#e3a764")
var _style := 0
var _amount := 0
var _start := 1
var _age := 0.0
var _release := -1.0
var _reaction := 0.0


func mount(kind: int, center: Vector2, floor: Vector2, amount: int) -> void:
	_style = kind
	_amount = amount
	_start = maxi(1, amount)
	if kind == 1:
		position = floor.lerp(center, 0.31) + Vector2(7, 0)
	elif kind == 3:
		position = center + Vector2(-29, -18)
	elif kind == 4:
		position = center + Vector2(33, 17)
	else:
		position = center + Vector2(34, -24)
	queue_redraw()


func remaining(amount: int) -> void:
	_amount = amount


func react() -> void:
	_reaction = 1.0


func release() -> void:
	_release = 0.0


func _process(delta: float) -> void:
	_age += delta
	_reaction = move_toward(_reaction, 0.0, delta * 3.8)
	if _release >= 0.0:
		_release += delta
		if _release >= 0.36:
			queue_free()
			return
	queue_redraw()


func _draw() -> void:
	var fade := (1.0 - smoothstep(0.02, 0.36, _release)) if _release >= 0.0 else 1.0
	var align := smoothstep(0.01, 0.23, _age)
	var alpha := fade * align
	if _style == 1:
		var split := smoothstep(0.0, 0.29, _release)
		for side: float in [-1.0, 1.0]:
			var open := 12.0 * (1.0 - align) + 15.0 * split
			var p := Vector2(side * (12.0 + open), -split * 9.0)
			var rim := PackedVector2Array([p + Vector2(side * 11, -20), p + Vector2(side * 4, -15),
				p + Vector2(-side * 6, -7), p + Vector2(-side * 6, 7), p + Vector2(side * 4, 15),
				p + Vector2(side * 12, 10)])
			draw_polyline(rim, Color(SHADE, 0.89 * alpha), 5.4, true)
			draw_polyline(rim, Color(VIOLET, 0.91 * alpha), 2.2, true)
		if _release < 0.0:
			draw_circle(Vector2(2, -11), 3.3, Color(PAPER, alpha), true, -1.0, true)
	elif _style == 2:
		var sway := sin(_age * 3.8) * (2.0 + (1.0 - align) * 7.0)
		var worn := 1.0 - clampf(float(_amount) / _start, 0.0, 1.0)
		var tail := Vector2(sway, -2.0 - 7.0 * worn - (1.0 - fade) * 22.0)
		var points := PackedVector2Array([Vector2(-11, -13), Vector2(12, -12),
			Vector2(14, 21) + tail, Vector2(-8, 18) + tail, Vector2(-11, -13)])
		draw_colored_polygon(points, Color(SHADE, alpha))
		draw_colored_polygon(points, Color(PAPER.lerp(GOLD, 0.41 * worn), 0.82 * alpha))
		draw_polyline(points, Color(GOLD, alpha), 1.7, true)
		draw_circle(Vector2.ZERO, 5.5, Color(WAX, alpha), true, -1.0, true)
		draw_arc(Vector2(0, -0.6), 3.6, -2.1, 1.8, 12, Color(PAPER, alpha * 0.91), 1.1, true)
	elif _style == 3:
		var ball := Vector2(-8, -10) * (1.0 - align) + Vector2(-24, 30) * (1.0 - fade)
		ball += Vector2(-17, -21) * _reaction * _reaction
		var leather := PAPER.lerp(PAPER.darkened(0.28), 1.0 - float(_amount) / _start)
		draw_circle(ball + Vector2(1, 2), 13, Color(SHADE, alpha), true, -1.0, true)
		draw_circle(ball, 10.6, Color(leather, alpha), true, -1.0, true)
		for side: float in [-1.0, 1.0]:
			var seam := ball + Vector2(9 * side, 0)
			var angle := (PI if side > 0.0 else 0.0) + (1.0 - _reaction) * TAU
			draw_arc(seam, 7.1, angle - 0.92, angle + 0.92, 12, Color(WAX, alpha), 1.25, true)
			for stitch in range(-1, 2):
				var thread := seam + Vector2.from_angle(angle + stitch * 0.46) * 7.1
				draw_line(thread + Vector2(-2, -1), thread + Vector2(2, 1), Color(WAX, alpha), 1.0, true)
		if _reaction > 0.015:
			draw_arc(ball, 16.0 + 10.0 * (1.0 - _reaction), -2.87, -0.15, 19,
				Color(GOLD, alpha * _reaction * 0.84), 2.1, true)
	elif _style == 4:
		var crest := WAX.lerp(Color("#e57d8f"), 0.33 + _reaction * 0.59)
		var bend := sin(_age * 4.7) * 1.6 + 13.0 * _reaction
		if _release >= 0.0:
			bend += 41.0 * smoothstep(0.0, 0.26, _release)
		var top := Vector2(0, -14)
		var mid := Vector2(bend * 0.28, 3)
		var end := Vector2(bend * 0.91, 17)
		var half_width := Vector2(7.2, 0)
		var strip := PackedVector2Array([top - half_width, top + half_width, mid + half_width,
			end + half_width, end - half_width, mid - half_width])
		draw_colored_polygon(strip, Color(crest, alpha * 0.97))
		for side: float in [-1.0, 1.0]:
			var tip := end + Vector2(half_width.x * side + bend * 0.09, 7.0)
			draw_colored_polygon(PackedVector2Array([end, end + side * half_width, tip]), Color(crest, alpha * 0.97))
			draw_polyline(PackedVector2Array([top + side * half_width, mid + side * half_width,
				end + side * half_width, tip, end]), Color(SHADE, alpha), 1.75, true)
		draw_line(Vector2(-6, -11), Vector2(5, -11), Color(PAPER, alpha * 0.89), 1.7, true)
		draw_line(mid + Vector2(-3, -1), end + Vector2(-3, -2), Color(PAPER, alpha * _reaction), 2.15, true)
