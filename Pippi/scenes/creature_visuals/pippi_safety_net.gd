extends Node2D

const DARK := Color("#192a52")
const BLUE := Color("#4989e4")
const BRAID := Color("#a0d4ff")

var _back := Node2D.new()
var _enabled := false
var _open := 0.0
var _caught := 1.0
var _head := Vector2.ZERO
var _floor := Vector2.ZERO


func _ready() -> void:
	_back.z_index = -2
	_back.draw.connect(_draw_back)
	add_child(_back)


func set_protection(enabled: bool) -> void:
	_enabled = enabled


func pull_taut() -> void:
	_caught = 0.0


func track(head: Vector2, floor_point: Vector2, delta: float) -> void:
	_head = head
	_floor = floor_point
	var prior := _open
	_open = move_toward(_open, 1.0 if _enabled else 0.0, delta * (6.2 if _enabled else 4.1))
	_caught = minf(1.0, _caught + delta)
	if _open > 0.0 or prior > 0.0:
		queue_redraw()
		_back.queue_redraw()


func _draw_back() -> void:
	_weave(_back, true)


func _draw() -> void:
	_weave(self, false)


func _weave(canvas: Node2D, back: bool) -> void:
	if _open <= 0.001:
		return
	var opening := smoothstep(0.0, 1.0, _open)
	var tension := sin(_caught * 19.6) * exp(-_caught * 6.0)
	var steady := 1.0 - smoothstep(0.08, 0.58, _caught)
	var top := _floor.lerp(_head + Vector2(0, -50), opening)
	var bottom := _floor + Vector2(0, -9)
	var alpha := opening * (0.53 if back else 0.78)
	var rope := BLUE.lerp(BRAID, steady * (0.32 if back else 0.57))
	for row in range(6):
		var height := (float(row) + 0.45) / 6.0
		if not back and height < 0.36:
			continue
		var line := PackedVector2Array()
		for i in range(17):
			var sweep := PI * float(i) / 16.0
			line.append(_point(top, bottom, height, sweep, back, tension))
		_braid(canvas, line, rope, alpha, 1.85 if back else 2.25)
	for rail in range(7):
		var sweep := PI * float(rail) / 6.0
		var line := PackedVector2Array()
		var start := 0.03 if back or rail in [0, 6] else 0.39
		for i in range(14):
			var height := lerpf(start, 0.96, float(i) / 13.0)
			var slant := sin(PI * height) * (0.095 if rail % 2 == 0 else -0.095)
			line.append(_point(top, bottom, height, clampf(sweep + slant, 0.0, PI), back, tension))
		_braid(canvas, line, rope, alpha, 1.55 if back else 2.05)
		if not back:
			for height: float in [0.41, 0.68, 0.86]:
				var knot := _point(top, bottom, height, sweep, false, tension)
				canvas.draw_circle(knot, 3.0, Color(DARK, alpha), true, -1.0, true)
				canvas.draw_circle(knot - Vector2(0, 0.55), 1.6, Color(BRAID, alpha * 0.92), true, -1.0, true)


func _point(top: Vector2, bottom: Vector2, height: float, angle: float, back: bool, tension: float) -> Vector2:
	var center := top.lerp(bottom, height)
	var radius := (40.0 + sin(PI * height) * 43.0 - 17.0 * height) * (1.0 + tension * 0.23)
	var slack := (15.0 + 3.0 * height + tension * 14.0) * (0.62 + 0.38 * sin(PI * height))
	return center + Vector2(radius * cos(angle), slack * sin(angle) * (-1.0 if back else 1.0))


func _braid(canvas: Node2D, line: PackedVector2Array, ink: Color, alpha: float, width: float) -> void:
	canvas.draw_polyline(line, Color(DARK, alpha * 0.92), width + 1.7, true)
	canvas.draw_polyline(line, Color(ink, alpha), width, true)
