extends Node2D

const Style := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd").Style
const DURATION := 0.43
const INK := Color("#4b2345")
const TAPE := Color("#ffbead")
const LIGHT := Color("#fff0bd")
const VIOLET := Color("#c8aff3")
const MINT := Color("#cdeca6")
var _portrait: Control
var _time := 0.0
var _style := 0
var _restored := false


func bind(card: Control, style: int, from_exhaust := false) -> void:
	var art := card.get_node_or_null("%Portrait") as Control
	_portrait = art if is_instance_valid(art) and art.visible else card
	_style = style
	_restored = from_exhaust


func _process(delta: float) -> void:
	_time += delta
	if _time >= DURATION or not is_instance_valid(_portrait):
		queue_free()
		return
	queue_redraw()


func _draw() -> void:
	if not is_instance_valid(_portrait):
		return
	var rebased := get_global_transform_with_canvas().affine_inverse() * _portrait.get_global_transform_with_canvas()
	var size := _portrait.size
	if size.x <= 0.0 or size.y <= 0.0:
		return
	var a := smoothstep(0.0, 0.055, _time) * (1.0 - smoothstep(0.22, DURATION, _time))
	var lift := smoothstep(0.0, 0.19, _time)
	draw_set_transform_matrix(rebased)
	match _style:
		Style.SONG_SELECT:
			_waveform(size, a, lift)
		Style.REPLAY:
			_rewind(size, a, lift)
		Style.EZ_POWER:
			_open_cover(size, a, lift)
		Style.COLLECTION:
			_file_tab(size, a, lift)
		Style.SKIP_INTRO:
			_skip(size, a, lift)
		Style.FURIOSO:
			_encore(size, a, lift)
		Style.COMMUNITY:
			_community_stamp(size, a, lift)


func _community_stamp(size: Vector2, a: float, lift: float) -> void:
	var mount := size * Vector2(0.81, 0.23)
	for side: float in [-1.0, 1.0]:
		var x := mount + Vector2(side * lerpf(21.0, 9.0, lift), -4.0)
		var petal := PackedVector2Array([x + Vector2(-10, -5), x + Vector2(0, -14), x + Vector2(10, -8),
			x + Vector2(10, 5), x + Vector2(0, 10), x + Vector2(-8, 3)])
		draw_colored_polygon(petal, Color(TAPE if side < 0 else VIOLET, a))
		petal.append(petal[0])
		draw_polyline(petal, Color(INK, a * 0.92), 3.2, true)
		var tail := x + Vector2(-5 * side, 23 + 9 * lift)
		draw_polyline(PackedVector2Array([x + Vector2(0, 5), x + Vector2(-6 * side, 16), tail]),
			Color(LIGHT, a), 3.7, true)


func _encore(size: Vector2, a: float, lift: float) -> void:
	var focus := size * Vector2(0.79, 0.20)
	var radius := lerpf(size.x * 0.20, size.x * 0.072, lift)
	draw_circle(focus, radius, Color(INK, a * 0.81), true, -1.0, true)
	draw_arc(focus, radius, -PI, PI, 42, Color(TAPE, a), 5.9, true)
	draw_arc(focus, radius - 2.1, -2.85, -1.43, 20, Color(LIGHT, a), 7.6, true)


func _waveform(size: Vector2, a: float, lift: float) -> void:
	var edge := size * Vector2(lerpf(0.86, 0.45, lift), 0.12)
	var width := size.x * 0.36
	var height := size.y * 0.12
	var points := PackedVector2Array([edge, edge + Vector2(width, -height * 0.14),
		edge + Vector2(width * 0.94, height), edge + Vector2(-width * 0.05, height * 0.89)])
	draw_colored_polygon(points, Color(INK, a * 0.84))
	draw_line(points[0], points[1], Color(TAPE, a), 3.5, true)
	var riffs := PackedFloat32Array([0.16, 0.34, 0.61, 0.25, 0.74, 0.42, 0.17])
	for i in range(riffs.size()):
		var center := edge + Vector2(width * (0.12 + i * 0.12), height * 0.45 - i * 0.3)
		var extent := Vector2(0, height * 0.39 * riffs[i])
		draw_line(center - extent, center + extent, Color(LIGHT, a * 0.90), 3.2, true)


func _rewind(size: Vector2, a: float, lift: float) -> void:
	var mark := size * Vector2(lerpf(0.90, 0.21, lift), 0.18)
	var width := size.x * 0.16
	var path := PackedVector2Array([mark + Vector2(width, -9), mark + Vector2(-width * 0.6, -9),
		mark + Vector2(-width * 0.6, 10), mark + Vector2(width * 0.12, 10)])
	draw_polyline(path, Color(INK, a), 8.5, true)
	draw_polyline(path, Color(VIOLET, a), 4.1, true)
	var arrow := path[1] - Vector2(9, 0)
	draw_colored_polygon(PackedVector2Array([arrow, arrow + Vector2(12, 10), arrow + Vector2(12, -9)]),
		Color(LIGHT.lerp(VIOLET, 0.53), a))


func _open_cover(size: Vector2, a: float, lift: float) -> void:
	var rim := size * Vector2(0.085, 0.12)
	for side: float in [-1.0, 1.0]:
		var center := size * Vector2(0.50, 0.22) + Vector2(side * (size.x * 0.32 + 21 * (1.0 - lift)), 0)
		var line := PackedVector2Array([center + Vector2(-side * rim.x, rim.y), center + Vector2(0, rim.y),
			center - Vector2(0, rim.y), center + Vector2(-side * rim.x, -rim.y)])
		draw_polyline(line, Color(INK, a * 0.90), 9.1 if _restored else 6.5, true)
		draw_polyline(line, Color(MINT, a), 4.5 if _restored else 3.25, true)
	if _restored:
		var high := size * Vector2(0.5, 0.25) + Vector2(0, 21.0 * (1.0 - lift))
		draw_line(high - Vector2(size.x * 0.34, 0), high + Vector2(size.x * 0.34, 0), Color(MINT, a * 0.73), 5.2, true)


func _file_tab(size: Vector2, a: float, lift: float) -> void:
	var pin := size * Vector2(0.78, lerpf(0.04, 0.19, lift))
	var width := size.x * 0.17
	var path := PackedVector2Array([pin + Vector2(-width, -10), pin + Vector2(width, -10),
		pin + Vector2(width * 0.83, 25), pin + Vector2(-width * 0.92, 21)])
	draw_colored_polygon(path, Color(INK.darkened(0.23), a * 0.94))
	draw_line(path[0], path[1], Color(MINT, a), 5.1, true)
	for i in range(2):
		var from := pin + Vector2(-width * 0.69, 3 + i * 8)
		draw_line(from, from + Vector2(width * (1.27 - i * 0.35), 0), Color(MINT.lerp(LIGHT, 0.15), a), 3.0, true)


func _skip(size: Vector2, a: float, lift: float) -> void:
	var mark := size * Vector2(lerpf(0.23, 0.75, lift), 0.17)
	draw_line(mark - Vector2(size.x * 0.21, 1), mark + Vector2(21, -2), Color(INK, a), 10.0, true)
	var pale := LIGHT.lerp(TAPE, 0.54)
	for i in range(2):
		var x := mark + Vector2(i * 15.0, 0)
		draw_colored_polygon(PackedVector2Array([x + Vector2(-6, -10), x + Vector2(7, -1), x + Vector2(-6, 8)]),
			Color(pale, a * (1.0 - i * 0.22)))
	draw_line(mark + Vector2(25, -12), mark + Vector2(25, 10), Color(pale, a), 4.4, true)
