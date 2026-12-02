extends Node2D

const FRAME := Color("#242130")
const EDGE := Color("#867d9c")
const FACE := Color("#302347")
const REFLECTION := Color("#565070")
const TOUCH := Color("#51d8c0")
const GLINT := Color("#ddfff1")

var _body: Node2D
var _raised := 0.0
var _tap_age := 1.0
var _tap_index := -1
var _total := 0
var _stowing := false
var _pad := Vector2.ZERO


func open(body: Node2D, total: int) -> void:
	_body = body
	_total = total
	_pad = body.call("tablet_pad", 0)


func tap(index: int) -> void:
	_tap_index = index
	_tap_age = 0.0


func stow() -> void:
	_stowing = true


func is_open() -> bool:
	return not _stowing


func _process(delta: float) -> void:
	_tap_age += delta
	if _stowing and _tap_age > 0.18:
		_raised = move_toward(_raised, 0.0, delta * 5.6)
		if _raised <= 0.0:
			queue_free()
			return
	else:
		_raised = move_toward(_raised, 1.0, delta * 8.0)
	var index := maxi(0, _tap_index)
	var home: Vector2 = _body.call("tablet_pad", index)
	var touching: int = _body.call("striking_key")
	var fingertip: Vector2 = _body.call("action_hand_position")
	if touching == index % 2 and _tap_age < 0.18:
		_pad = to_local(fingertip)
	else:
		_pad = _pad.lerp(home, 1.0 - exp(-delta * 28.0))
	queue_redraw()


func _draw() -> void:
	var alpha := smoothstep(0.0, 0.74, _raised)
	var press := smoothstep(0.0, 0.048, _tap_age) * (1.0 - smoothstep(0.10, 0.26, _tap_age))
	var pad := _pad + Vector2(0, 29.0 * (1.0 - _raised))
	var center := pad + Vector2(27.0, 2.0)
	var plate := PackedVector2Array([
		center + Vector2(-51, -22), center + Vector2(43, -38), center + Vector2(47, -33),
		center + Vector2(43, 17), center + Vector2(36, 22), center + Vector2(-44, 37),
		center + Vector2(-48, 34), center + Vector2(-55, -15),
	])
	draw_colored_polygon(plate, Color(FRAME, alpha))
	plate.append(plate[0])
	draw_polyline(plate, Color(EDGE, 0.84 * alpha), 1.7, true)
	var display := PackedVector2Array([
		center + Vector2(-46, -17), center + Vector2(39, -33), center + Vector2(36, 14), center + Vector2(-42, 30),
	])
	draw_colored_polygon(display, Color(FACE, alpha))
	draw_line(display[0], display[1], Color(REFLECTION, 0.92 * alpha), 1.3, true)
	draw_line(center + Vector2(17, -24), center + Vector2(32, -27), Color(EDGE, 0.44 * alpha), 1.3, true)
	draw_line(center + Vector2(24, -22), center + Vector2(35, -24), Color(EDGE, 0.23 * alpha), 1.1, true)
	_draw_pad(pad, 15.0, alpha, press)
	var next_position := center + Vector2(19, -15)
	_draw_pad(next_position, 10.0, alpha * (0.52 if _tap_index < _total - 1 else 0.20), 0.0)
	for i in range(_total):
		var progress := center + Vector2(-32.0 + i * 8.5, 23.0 - 1.55 * i)
		draw_line(progress, progress + Vector2(4.1, -0.9), Color(GLINT, alpha * (0.95 if i <= _tap_index else 0.24)), 1.8, true)


func _draw_pad(at: Vector2, radius: float, alpha: float, press: float) -> void:
	draw_set_transform(at, -0.47, Vector2(1.0, 0.76))
	draw_circle(Vector2.ZERO, radius - 2.0 * press, Color(TOUCH, alpha * (0.22 + 0.51 * press)), true, -1.0, true)
	draw_arc(Vector2.ZERO, radius, 0.0, TAU, 36, Color(TOUCH.lerp(GLINT, press), 0.86 * alpha), 1.25, true)
	draw_arc(Vector2.ZERO, radius + 8.0 * press, 0.15, 5.91, 36, Color(GLINT, alpha * press * 0.61), 1.6, true)
	draw_set_transform(Vector2.ZERO)
