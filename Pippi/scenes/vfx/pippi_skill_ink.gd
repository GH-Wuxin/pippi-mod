extends Node2D

const Paint = preload("res://Pippi/scenes/vfx/pippi_skill_sprites.gd")
const Art = Paint.Sprite
const CREAM := Color("#f0dac7")
const PINK := Color("#e08aaa")
const RED := Color("#bf5f78")
const BRASS := Color("#d5a39c")
const TEAL := Color("#89bec2")
const VIOLET := Color("#b7a4d2")
const SILVER := Color("#c4cce8")
const SHADOW := Color("#30283f")

func _ready() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR

func _paint(id: int, at: Vector2, size: Vector2, ink := Color.WHITE, angle := 0.0, flip := false) -> bool:
	var sheet := Paint.get_sheet(id)
	if sheet == null:
		return false
	if ink.a > 0.004 and size.x > 0.3 and size.y > 0.3:
		_paint_region(id, sheet, at, size, ink, angle, flip)
	return true

func _paint_region(id: int, sheet: Texture2D, at: Vector2, size: Vector2, ink: Color, angle: float, flip: bool) -> void:
	draw_set_transform(at, angle, Vector2(-1.0 if flip else 1.0, 1.0))
	draw_texture_rect_region(sheet, Rect2(-size * 0.5, size), Rect2(Paint.CELLS[id]), ink, false)
	draw_set_transform(Vector2.ZERO)

func _line(a: Vector2, b: Vector2, ink: Color, width := 2.0) -> void:
	if ink.a > 0.003:
		draw_line(a, b, ink, width, true)

func _stroke(path: PackedVector2Array, ink: Color, width := 2.0) -> void:
	if path.size() >= 2 and ink.a > 0.003:
		draw_polyline(path, ink, width, true)

func _disc(at: Vector2, radius: float, ink: Color) -> void:
	if radius > 0.1:
		draw_circle(at, radius, ink, true, -1.0, true)

func _arc(at: Vector2, radius: float, start: float, end: float, ink: Color, width := 2.0) -> void:
	if radius > 0.1 and absf(start - end) > 0.015:
		draw_arc(at, radius, start, end, clampi(ceili(radius * absf(end - start) / 7.0), 12, 96), ink, width, true)

func _rect(origin: Vector2, size: Vector2, ink: Color) -> void:
	draw_rect(Rect2(origin, size), ink)

func _poly(outline: PackedVector2Array, ink: Color) -> void:
	if outline.size() >= 3 and ink.a > 0.003:
		draw_colored_polygon(outline, ink)

func _diamond(at: Vector2, size: Vector2, ink: Color, angle := 0.0) -> void:
	if size.x < 0.25 or size.y < 0.25 or ink.a < 0.003:
		return
	_poly(PackedVector2Array([at + Vector2(0, -size.y).rotated(angle), at + Vector2(size.x, 0).rotated(angle),
		at + Vector2(0, size.y).rotated(angle), at + Vector2(-size.x, 0).rotated(angle)]), ink)

func _star(at: Vector2, radius: float, ink: Color, angle := 0.0) -> void:
	if radius < 0.25 or ink.a < 0.003:
		return
	var path := PackedVector2Array()
	for i in range(8):
		path.append(at + Vector2.from_angle(angle + PI * float(i) / 4.0) * (radius if i % 2 == 0 else radius * 0.24))
	_poly(path, ink)

func _glint(at: Vector2, trail: Vector2, width: float, ink: Color) -> void:
	if trail.length_squared() < 0.5 or ink.a < 0.005:
		return
	_line(at - trail, at, Color(ink, ink.a * 0.40), width + 3.0)
	_line(at - trail * 0.65, at, Color(CREAM, ink.a * 0.83), width)
	_star(at, width * 2.1, Color(CREAM, ink.a), trail.angle())

func _ribbon(path: PackedVector2Array, thickness: float, ink: Color, edge: Color) -> void:
	_stroke(path, Color(SHADOW, ink.a * 0.62), thickness + 2.5)
	_stroke(path, Color(ink, ink.a * 0.83), thickness * 0.81)
	_stroke(path, Color(edge, edge.a * 0.34), maxf(1.0, thickness * 0.19))
	for i in range(1, path.size(), 3):
		var start := path[i - 1]
		var span := path[mini(path.size() - 1, i + 2)] - start
		var grain := Color(edge, edge.a * (0.59 if i % 2 == 0 else 0.43))
		_paint(Art.BRUSH, start + span * 0.5, Vector2(span.length() + 10.0, thickness * 1.32), grain, span.angle())

func _path_point(path: PackedVector2Array, progress: float) -> Vector2:
	var step := clampf(progress, 0.0, 1.0) * (path.size() - 1)
	var index := mini(floori(step), path.size() - 2)
	return path[index].lerp(path[index + 1], step - index)

func _partial_path(path: PackedVector2Array, progress: float) -> PackedVector2Array:
	var step := clampf(progress, 0.0, 1.0) * (path.size() - 1)
	var index := mini(floori(step), path.size() - 2)
	var partial := path.slice(0, index + 1)
	if step > index:
		partial.append(path[index].lerp(path[index + 1], step - index))
	return partial

func _plate(at: Vector2, size: Vector2, face: Color, edge: Color, angle := 0.0) -> void:
	var r := size * 0.5
	var corner := minf(5.5, minf(r.x, r.y) * 0.66)
	var path := PackedVector2Array([
		Vector2(-r.x + corner, -r.y), Vector2(r.x - corner * 0.69, -r.y), Vector2(r.x, -r.y + corner),
		Vector2(r.x, r.y - corner), Vector2(r.x - corner, r.y), Vector2(-r.x + corner, r.y),
		Vector2(-r.x, r.y - corner * 0.81), Vector2(-r.x, -r.y + corner),
	])
	for i in range(path.size()):
		path[i] = at + path[i].rotated(angle)
	_poly(path, face)
	path.append(path[0])
	_stroke(path, Color(edge, edge.a * 0.79), 1.6)
	_line(path[0] + Vector2(1, 2), path[1] + Vector2(-2, 2), Color(edge, edge.a * 0.43), 1.1)
	_line(path[4] + Vector2(0, 1), path[5] + Vector2(0, 1), Color(SHADOW, face.a * 0.55), 1.4)

func _page(at: Vector2, tilt: float, ink: Color, width := 27.0, height := 39.0) -> void:
	var pigment := Color.WHITE.lerp(ink, 0.57)
	var size := Vector2(width, height)
	var shadow_at := at + Vector2(2.5, 4.5)
	if _paint(Art.PAGE, shadow_at, size, Color(SHADOW, ink.a * 0.51), tilt):
		_paint(Art.PAGE, at, size, Color(pigment, ink.a), tilt)
		var edge := at + Vector2(width * 0.36, -height * 0.41).rotated(tilt)
		_line(edge - Vector2(width * 0.45, 0).rotated(tilt), edge, Color(CREAM, ink.a * 0.60), 1.3)
		return
	_plate(at + Vector2(2, 4), Vector2(width, height), Color(SHADOW, ink.a * 0.62), Color(SHADOW, ink.a), tilt)
	_plate(at, Vector2(width, height), Color("#60434d", ink.a).lerp(ink, 0.43), Color(CREAM, ink.a), tilt)
	_diamond(at + Vector2(0, -3).rotated(tilt), Vector2(width * 0.21, height * 0.24), Color(CREAM, ink.a * 0.88), tilt)
	_line(at + Vector2(-width * 0.26, 11).rotated(tilt), at + Vector2(width * 0.26, 11).rotated(tilt), Color(CREAM, ink.a * 0.64), 1.8)

func _circle_path(at: Vector2, size: Vector2, phase := 0.0, pieces := 36) -> PackedVector2Array:
	var points := PackedVector2Array()
	for i in range(pieces + 1):
		points.append(at + Vector2.from_angle(phase + TAU * float(i) / pieces) * size)
	return points

func _dust(at: Vector2, t: float, ink: Color, wide := 50.0) -> void:
	if t < 0.0 or t >= 1.0:
		return
	var spread := wide * (0.70 + 0.62 * t)
	var fade := ink.a * sin(PI * t) * 0.47
	if _paint(Art.FLECKS, at - Vector2(0, 15.0 + 7.0 * t), Vector2(spread * 1.42, spread * 0.55), Color(ink, fade), -0.18):
		_paint(Art.FLECKS, at + Vector2(wide * 0.27 * t, -6.0), Vector2(spread, spread * 0.42), Color(ink, fade * 0.58), 0.15, true)
		return
	for i in range(9):
		var direction := -1.0 if i % 2 == 0 else 1.0
		var radius := (4.0 + float(i % 4) * 1.5) * (0.45 + t)
		var p := at + Vector2(direction * (4.0 + (0.22 + i * 0.080) * wide * t), -sin(t * 2.8) * (9.0 + (i % 3) * 7.0))
		_disc(p, radius, Color(ink, ink.a * (1.0 - t) * 0.38))

func _chips(at: Vector2, t: float, ink: Color, spread: float, amount: int) -> void:
	if t < 0.0 or t >= 1.0:
		return
	var fade := ink.a * sin(PI * t) * minf(0.68, float(amount) * 0.066)
	var scale := spread * (0.45 + 0.61 * t)
	var textured := _paint(Art.FLECKS, at + Vector2(0, -scale * 0.32 + 14.0 * t * t),
		Vector2(scale * 1.2, scale * 0.72), Color(ink, fade), -0.22 + t * 0.34)
	var count := mini(amount, 4) if textured else amount
	for i in range(count):
		var heading := -2.92 + 2.70 * float(i) / maxi(1, count - 1)
		var p := at + Vector2.from_angle(heading) * ((0.4 + float(i % 4) * 0.16) * spread * ease(t, 0.58))
		p.y += 18.0 * t * t
		var size := Vector2(2.6, 6.5) if textured else Vector2(4, 11)
		_diamond(p, size * (1.0 - t), Color(ink.lerp(CREAM, 0.36), fade), heading + PI * 0.5)
