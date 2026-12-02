extends Node2D

const INK := Color("#d6e7f3")
const SHADOW := Color("#544c6a")
const GOLD := Color("#f0d8a4")
var _presence := 0.0
var _impact := 0.0
var _clock := 0.0


func hold(presence: float, impact: float, clock: float) -> void:
	_presence = presence
	_impact = impact
	_clock = clock
	visible = presence > 0.004 or impact > 0.004
	if visible:
		queue_redraw()


func _draw() -> void:
	var spread := (1.0 - _impact) * 19.0
	var bend := 1.0 + 0.66 * _impact
	var rail := PackedVector2Array()
	var lower := PackedVector2Array()
	for i in range(17):
		var t := float(i) / 16.0
		var edge := Vector2(lerpf(-25.0, 27.0, t), sin(t * TAU + 0.4) * 6.0 * bend)
		rail.append(edge)
		lower.push_back(edge + Vector2(-1.0, 6.5))
	var fill := rail.duplicate()
	lower.reverse()
	fill.append_array(lower)
	draw_colored_polygon(fill, Color(INK, _presence * 0.20))
	draw_polyline(rail, Color(SHADOW, _presence * 0.84), 4.6, true)
	draw_polyline(rail, Color(INK, _presence * 0.82), 1.5, true)
	var travel := fposmod(_clock * 0.57, 2.0)
	var ball := rail[roundi((1.0 - absf(1.0 - travel)) * 16.0)]
	draw_circle(ball, 4.7, Color(GOLD, _presence * 0.83), true, -1.0, true)
	draw_arc(ball, 8.9, -0.43, 4.71, 22, Color(INK, _presence * 0.65), 1.2, true)
	if _impact < 0.005:
		return
	draw_polyline(PackedVector2Array([Vector2(2, -26), Vector2(-5, -14), Vector2(4, -5),
		Vector2(-2, 7), Vector2(3, 18)]), Color(GOLD, _impact * 0.94), 2.4, true)
	for i in range(5):
		var axis := Vector2.from_angle(-1.42 + i * 0.66)
		var start := axis * (10.0 + spread * (0.61 + 0.5 * (i % 2)))
		draw_line(start, start + axis * (8.3 + (i % 3) * 3.4),
			Color(INK, _impact * 0.85), 1.4, true)
