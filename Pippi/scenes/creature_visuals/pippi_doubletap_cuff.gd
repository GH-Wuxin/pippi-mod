extends Node2D

const BASE := Color("#294651")
const COPPER := Color("#e8b989")
const MINT := Color("#99e5d6")
const PALE := Color("#f2ffcd")
const PLASTIC := Color("#567374")
const RELEASE_TIME := 0.39

var _lit := false
var _reserved := false
var _presence := 0.0
var _release := RELEASE_TIME


func hold(enabled: bool) -> void:
	_lit = enabled


func reserve() -> void:
	_reserved = true


func fire() -> void:
	_reserved = false
	_release = 0.0


func finish_series() -> void:
	_reserved = false


func follow(anchor: Vector2, angle: float, delta: float, alive: bool) -> void:
	position = anchor
	rotation = angle
	var show_switch := alive and (_lit or _reserved)
	_presence = move_toward(_presence, 1.0 if show_switch else 0.0, delta * (10.0 if show_switch else 12.0))
	_release = minf(RELEASE_TIME, _release + delta)
	visible = alive and (_presence > 0.003 or _release < RELEASE_TIME)
	if visible:
		queue_redraw()


func _draw() -> void:
	var a := _presence
	var body := PackedVector2Array([Vector2(-14, 2), Vector2(-11, -7), Vector2(13, -8),
		Vector2(17, -3), Vector2(12, 6), Vector2(-12, 7), Vector2(-14, 2)])
	draw_colored_polygon(body, Color(BASE, a))
	draw_polyline(body, Color(COPPER, a * 0.87), 1.6, true)
	for i in range(2):
		var at := Vector2(-6.5 + 13.0 * i, -2.5)
		var press := sin(PI * clampf(_release / 0.14, 0.0, 1.0)) if i == 1 else 0.0
		var height := lerpf(5.4, 2.3, press)
		var light := PLASTIC if _reserved and i == 0 and not _lit else MINT
		var key := Rect2(at + Vector2(-4.6, -height), Vector2(9.2, 8.3))
		draw_rect(key.grow(1.1), Color(BASE, a))
		draw_rect(key, Color(light, a))
		draw_line(key.position + Vector2(1.2, 1.5), key.position + Vector2(7.8, 1.5), Color(PALE, a * 0.84), 1.45, true)
	if _release < RELEASE_TIME:
		var t := _release / RELEASE_TIME
		var u := ease(t, 0.52)
		var flash := smoothstep(0.0, 0.07, t) * (1.0 - smoothstep(0.18, 1.0, t))
		var at := Vector2(5 + 29 * u, -12 - 17 * u)
		var span := 6.5 + 7.0 * u
		draw_arc(at, span, -1.23, 1.16, 26, Color(MINT, flash), 2.25, true)
		draw_arc(at, span * 0.63, -0.94, 1.03, 18, Color(PALE, flash * 0.91), 1.7, true)
		draw_line(at + Vector2(11, 0), at + Vector2(28 + 10 * u, -3), Color(MINT, flash * 0.48), 1.7, true)
