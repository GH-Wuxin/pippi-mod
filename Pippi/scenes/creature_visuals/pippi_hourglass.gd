extends Node2D

const SHELL := preload("res://Pippi/images/vfx/power/half_time_hourglass.svg")
const SAND := Color("#e8bd7a")
const SHADOW := Color("#8d5e72")

var _filled := 0.0
var _contact := 0.0
var _clock := 0.0


func set_sand(fill: float, contact: float, clock: float) -> void:
	_filled = fill
	_contact = contact
	_clock = clock
	rotation = -0.085 + 0.35 * sin(PI * _contact) + 0.16 * _contact
	queue_redraw()


func _draw() -> void:
	draw_line(Vector2(0, -30), Vector2(-4, -48), Color("#ac866c"), 2.6, true)
	draw_line(Vector2(1, -31), Vector2(-3, -46), Color("#e8c39b"), 0.8, true)
	draw_texture_rect(SHELL, Rect2(-33, -43, 66, 86), false)
	var in_flight := sin(PI * _contact)
	var top := _filled * (1.0 - 0.75 * in_flight)
	if top >= 0.02:
		var surface := 8.0 + 5.5 * top
		draw_colored_polygon(PackedVector2Array([
			Vector2(-surface, -22), Vector2(-2, -24), Vector2(surface, -22.5),
			Vector2(5, -10), Vector2(1.3, -4.8), Vector2(-2.2, -5.9),
		]), Color(SAND, 0.81 * top))
		draw_line(Vector2(-surface + 1.3, -21), Vector2(surface * 0.9, -22.1), Color("#ffdf9a", 0.80 * top), 1.4, true)
	var bottom := clampf(0.18 * _filled + 0.90 * in_flight, 0.0, 1.0)
	if bottom >= 0.02:
		draw_colored_polygon(PackedVector2Array([
			Vector2(-12, 22), Vector2(-3, 19 - 10 * bottom), Vector2(2, 19 - 14 * bottom),
			Vector2(11, 22), Vector2(7, 24), Vector2(-10, 24),
		]), Color(SAND.lerp(SHADOW, 0.32), 0.91 * bottom))
	for i in range(3):
		var fall := fposmod(_clock * 4.1 + i * 0.33, 1.0)
		draw_circle(Vector2(-0.2 + float(i - 1) * 0.7, -2.0 + 20.5 * fall),
			1.2, Color("#fde0ab", in_flight * (1.0 - fall * 0.67)), true, -1.0, true)
