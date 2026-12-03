extends Node2D

const Style := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd").Style
const INK := Color("#ef5445")
const DARK := Color("#3b131c")
const FLASH := Color("#ffe2b5")
const SELECT := Color("#6ef1e7")
const SELECT_SHADE := Color("#19343e")
const DURATION := 0.38

var _card: Control
var _surface: Control
var _time := 0.0
var _card_transform := Transform2D.IDENTITY
var _card_size := Vector2.ZERO
var _style := 0


func bind(card: Control, style: int) -> void:
	_card = card
	_style = style
	var portrait := card.get_node_or_null("%Portrait") as Control
	_surface = portrait if is_instance_valid(portrait) and portrait.visible else card


func _process(delta: float) -> void:
	_time += delta
	var effect := get_parent()
	if _time >= DURATION or not is_instance_valid(_card) or not is_instance_valid(_surface) or not _card.is_inside_tree() or \
		not (effect.is_ancestor_of(_card) or _card.is_ancestor_of(effect)):
		queue_free()
		return
	_card_transform = get_global_transform_with_canvas().affine_inverse() * _surface.get_global_transform_with_canvas()
	_card_size = _surface.size
	queue_redraw()


func _draw() -> void:
	if _card_size.x <= 0.0 or _card_size.y <= 0.0:
		return
	var alpha := smoothstep(0.0, 0.035, _time) * (1.0 - smoothstep(0.16, DURATION, _time))
	var advance := smoothstep(0.02, 0.15, _time)
	draw_set_transform_matrix(_card_transform)
	match _style:
		Style.DELETE_BEATMAP:
			_delete(alpha, advance)
		Style.BOX_SELECT:
			_select(alpha, advance)
		Style.MISS:
			_miss(alpha, advance)
	draw_set_transform(Vector2.ZERO)


func _delete(alpha: float, advance: float) -> void:
	var ember := 1.0 - smoothstep(0.028, 0.13, _time)
	var left := _card_size * Vector2(0.10, 0.14)
	var right := _card_size * Vector2(0.90, 0.65)
	var corner := _card_size * Vector2(0.085, 0.15)
	var stroke := maxf(1.8, _card_size.x * 0.026)
	var line_end := left.lerp(right, advance)
	draw_rect(Rect2(left.x, lerpf(left.y, right.y, advance), right.x - left.x, stroke * 3.2), Color(INK, 0.23 * alpha))
	draw_line(left, line_end, Color(DARK, alpha), stroke * 2.4, true)
	draw_line(left, line_end, Color(INK, 0.93 * alpha), stroke, true)
	var highlight := line_end - (right - left).normalized() * stroke * 3.1
	draw_line(highlight, line_end, Color(FLASH, alpha * (0.43 + 0.55 * ember)), stroke * 0.63, true)
	for side: float in [-1.0, 1.0]:
		var clamp_at := Vector2(_card_size.x * 0.5, 0) + Vector2(corner.x - _card_size.x * 0.5, corner.y) * Vector2(side, 1)
		draw_polyline(PackedVector2Array([
			clamp_at + Vector2(0, stroke * 4.4), clamp_at, clamp_at + Vector2(side * stroke * 4.0, 0),
		]), Color(INK, alpha * 0.77), stroke * 0.72, true)


func _select(alpha: float, advance: float) -> void:
	var top := _card_size * Vector2(0.082, 0.095)
	var extent := _card_size * Vector2(0.82, 0.58) * lerpf(0.14, 1.0, advance)
	draw_rect(Rect2(top, extent), Color(SELECT, alpha * 0.13))
	draw_rect(Rect2(top, extent), Color(SELECT_SHADE, alpha), false, 6.2, true)
	draw_rect(Rect2(top, extent), Color(SELECT, alpha), false, 3.1, true)
	var cursor := top + extent
	draw_colored_polygon(PackedVector2Array([cursor, cursor + Vector2(26, 12),
		cursor + Vector2(14, 16), cursor + Vector2(6, 30)]), Color(SELECT.lightened(0.39), alpha))


func _miss(alpha: float, advance: float) -> void:
	var center := _card_size * Vector2(0.48, 0.33)
	var radius := _card_size.x * lerpf(0.20, 0.13, advance)
	draw_circle(center, radius * 1.4, Color(DARK, 0.42 * alpha), true, -1.0, true)
	draw_arc(center, radius * 1.43, 0.0, TAU, 40, Color(INK, 0.64 * alpha), 3.2, true)
	for direction: float in [-1.0, 1.0]:
		var diagonal := Vector2(direction, 1.0) * radius * 0.73
		draw_line(center - diagonal, center + diagonal, Color(INK, alpha), radius * 0.62, true)
		draw_line(center - diagonal, center + diagonal, Color(FLASH, alpha * 0.94), radius * 0.40, true)
