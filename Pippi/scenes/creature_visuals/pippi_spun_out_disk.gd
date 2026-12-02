extends Node2D

const CASE := Color("#211d34")
const EDGE := Color("#887298")
const LAMP := Color("#6fe9f9")
const CORE := Color("#d4ffff")

var _spin := 0.0
var _pulse := 0.0


func light(presence: float, pulse: float, delta: float) -> void:
	visible = presence > 0.003
	if not visible:
		return
	modulate.a = presence
	_pulse = pulse
	_spin = fposmod(_spin + delta * (0.49 + 10.5 * pulse), TAU)
	queue_redraw()


func _draw() -> void:
	var face := PackedVector2Array([Vector2(-33, -7), Vector2(29, -9), Vector2(47, 7),
		Vector2(43, 15), Vector2(-26, 20), Vector2(-43, 7)])
	draw_colored_polygon(face, CASE)
	face.append(face[0])
	draw_polyline(face, EDGE.darkened(0.35), 2.0, true)
	draw_line(Vector2(-24, 15), Vector2(37, 11), EDGE, 1.5, true)
	draw_line(Vector2(-34, 1), Vector2(-35, 5), LAMP.darkened(0.44), 2.0, true)
	draw_line(Vector2(34, 5), Vector2(37, 5), LAMP.lightened(0.19 + 0.45 * _pulse), 2.3, true)
	draw_set_transform(Vector2(0, -6), -0.07, Vector2(1.0, 0.57))
	draw_circle(Vector2.ZERO, 29.0, Color("#182032"), true, -1.0, true)
	draw_arc(Vector2.ZERO, 28.0, 0.0, TAU, 58, EDGE.lightened(0.20), 1.7, true)
	draw_arc(Vector2.ZERO, 24.0, 0.0, TAU, 58, Color(LAMP, 0.33 + 0.49 * _pulse), 1.4, true)
	for blade in range(5):
		var angle := _spin + TAU * blade / 5.0
		var path := PackedVector2Array()
		for i in range(14):
			var t := float(i) / 13.0
			path.append(Vector2.from_angle(angle + 1.43 * t) * (3.8 + 17.4 * t))
		draw_polyline(path, Color(LAMP.darkened(0.31), 0.69 + 0.25 * _pulse), 3.15, true)
		draw_polyline(path.slice(4, 12), Color(CORE, 0.49 + 0.42 * _pulse), 1.25, true)
	draw_circle(Vector2.ZERO, 3.1, CORE, true, -1.0, true)
	draw_set_transform(Vector2.ZERO)
