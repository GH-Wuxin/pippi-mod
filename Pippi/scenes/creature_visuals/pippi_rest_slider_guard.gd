extends Node2D

const INK := Color("#d6e7f3")
const SHADOW := Color("#544c6a")
const GOLD := Color("#f0d8a4")
var _presence := 0.0
var _impact := 0.0
var _clock := 0.0
var _remaining := 0


func hold(presence: float, impact: float, clock: float, remaining: int) -> void:
	_presence = presence
	_impact = impact
	_clock = clock
	_remaining = remaining
	visible = presence > 0.004 or impact > 0.004
	if visible:
		queue_redraw()


func _draw() -> void:
	var progress := 1.0 - _impact
	var retreat := 18.0 * (1.0 - _presence) if _remaining <= 0 else 0.0
	var bend := 1.0 + 0.93 * _impact
	var rail := PackedVector2Array()
	var lower := PackedVector2Array()
	for i in range(17):
		var t := float(i) / 16.0
		var edge := Vector2(lerpf(-31.0, 32.0, t), sin(t * TAU + 0.4) * 7.0 * bend + retreat * t)
		rail.append(edge)
		lower.push_back(edge + Vector2(-1.0, 6.5))
	var fill := rail.duplicate()
	lower.reverse()
	fill.append_array(lower)
	draw_colored_polygon(fill, Color(INK, _presence * 0.20))
	draw_polyline(rail, Color(SHADOW, _presence * 0.84), 4.6, true)
	draw_polyline(rail, Color(INK, _presence * 0.82), 1.5, true)
	for i in range(mini(_remaining, 5)):
		var travel := fposmod(_clock * 0.67 + i * 0.29, 2.0)
		var ball := rail[roundi((1.0 - absf(1.0 - travel)) * 16.0)]
		draw_circle(ball, 4.1, Color(GOLD, _presence * 0.88), true, -1.0, true)
		draw_arc(ball, 7.9, -0.43, 4.71, 22, Color(INK, _presence * 0.69), 1.3, true)
	if _impact < 0.005:
		return
	var film := PackedVector2Array()
	var center := Vector2(17 + 25 * progress, -4 + 16 * progress * progress)
	for i in range(15):
		var u := float(i) / 14.0
		var angle := -1.5 + u * 2.97 - 0.88 * progress
		var point := center + Vector2.from_angle(angle) * Vector2(37 + 33 * progress, 28 + 12 * progress)
		film.append(point)
	draw_polyline(film, Color(SHADOW, _impact * 0.81), 8.2, true)
	draw_polyline(film, Color(INK, _impact * 0.94), 4.5, true)
	var released := center + Vector2(32 + 49 * progress, 5 + 41 * progress * progress)
	draw_line(released - Vector2(18, 6) * _impact, released, Color(GOLD, _impact), 3.3, true)
