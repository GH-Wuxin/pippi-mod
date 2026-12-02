extends Node2D

const METAL := Color("#a8627b")
const EDGE := Color("#f2a8b8")
const FLASH := Color("#ffe1c0")

var _presence := 0.0
var _split := 0.0


func hold(presence: float, split: float) -> void:
	_presence = presence
	_split = split
	visible = presence > 0.004 or split > 0.004
	if visible:
		queue_redraw()


func _draw() -> void:
	var opened := 1.0 - _split
	var time := smoothstep(0.0, 0.83, opened)
	var travel := 29.0 * time if _split > 0.0 else 0.0
	var opacity := maxf(_presence, _split)
	draw_line(Vector2(-15, 1), Vector2(-17, -14), Color("#402c45", _presence), 3.0, true)
	draw_line(Vector2(15, 1), Vector2(17, -14), Color("#402c45", _presence), 3.0, true)
	for side: float in [-1.0, 1.0]:
		var segment := Vector2(side * (8.0 + travel), 1.0 + 17.0 * time * time)
		if _split <= 0.0:
			segment.y = 1.0
		draw_set_transform(segment, side * (-0.13 + 1.66 * time * _split), Vector2.ONE)
		var clip := PackedVector2Array([Vector2(-8, -7), Vector2(5, -7), Vector2(8, -2),
			Vector2(7, 6), Vector2(-7, 7), Vector2(-9, 2)])
		draw_colored_polygon(clip, Color(METAL, opacity * 0.96))
		clip.append(clip[0])
		draw_polyline(clip, Color(EDGE, opacity), 1.5, true)
		draw_line(Vector2(-4, -2), Vector2(4, 1), Color(FLASH, opacity * (0.63 + _split * 0.35)), 2.5, true)
	draw_set_transform(Vector2.ZERO)
	if _split > 0.004:
		draw_polyline(PackedVector2Array([Vector2(-3, -21), Vector2(2, -9),
			Vector2(-4, 0), Vector2(3, 9), Vector2(-1, 19)]), Color(FLASH, _split * _split), 2.8, true)
