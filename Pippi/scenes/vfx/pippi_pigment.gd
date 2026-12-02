extends RefCounted

const ATLAS := preload("res://Pippi/images/vfx/paper_ink_atlas.png")
const MATERIAL := preload("res://Pippi/scenes/vfx/pippi_pigment.gdshader")

enum Brush { CRESCENT, STREAK, IMPACT, MICA, SPLINTERS, DUST, RIBBON, HALO, INK }

const REGIONS := [
	Rect2(14, 48, 390, 356), Rect2(431, 143, 374, 153), Rect2(829, 13, 410, 377),
	Rect2(71, 418, 306, 418), Rect2(419, 420, 397, 397), Rect2(828, 525, 412, 213),
	Rect2(35, 844, 361, 389), Rect2(419, 836, 397, 399), Rect2(836, 930, 404, 237),
]
const IVORY := Color("#fff1cd")
const INK := Color("#36283f")
const TRAIL_SEGMENTS := 12
static var _trail_indices := _make_trail_indices()
static var _material: ShaderMaterial


static func layer(parent: Node2D, paint: Callable, depth: int = 0) -> Node2D:
	var canvas := Node2D.new()
	if _material == null:
		_material = ShaderMaterial.new()
		_material.shader = MATERIAL
	canvas.material = _material
	canvas.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	canvas.z_index = depth
	canvas.draw.connect(paint.bind(canvas))
	parent.add_child(canvas)
	return canvas


static func stamp(canvas: Node2D, brush: int, center: Vector2, dimensions: Vector2,
		ink: Color, angle: float = 0.0, flip: bool = false) -> void:
	if ink.a <= 0.003 or dimensions.x <= 1.0 or dimensions.y <= 1.0:
		return
	canvas.draw_set_transform(center, angle, Vector2(-1.0 if flip else 1.0, 1.0))
	canvas.draw_texture_rect_region(ATLAS, Rect2(-dimensions * 0.5, dimensions), REGIONS[brush], ink)
	canvas.draw_set_transform(Vector2.ZERO)


static func tapered_line(canvas: Node2D, start: Vector2, end: Vector2, width: float, tint: Color) -> void:
	if tint.a <= 0.003 or start.distance_squared_to(end) < 4.0:
		return
	var tangent := end - start
	var normal := tangent.normalized().orthogonal()
	canvas.draw_colored_polygon(PackedVector2Array([
		start, start + tangent * 0.28 + normal * width, end,
		start + tangent * 0.53 - normal * width * 0.57,
	]), tint)


static func trail(canvas: Node2D, from: Vector2, control: Vector2, to: Vector2,
		head: float, span: float, width: float, tint: Color) -> void:
	if tint.a <= 0.003:
		return
	var tip := clampf(head, 0.0, 1.0)
	var tail := clampf(head - span, 0.0, 1.0)
	if tip - tail < 0.01:
		return
	var points := PackedVector2Array()
	var edge := PackedVector2Array()
	var bend := from - 2.0 * control + to
	for i in range(TRAIL_SEGMENTS + 1):
		var along := float(i) / float(TRAIL_SEGMENTS)
		var u := lerpf(tail, tip, along)
		var at := curve_point(from, control, to, u)
		var tangent := (control - from).lerp(to - control, u)
		var normal := tangent.normalized().orthogonal()
		var breadth := width * (0.03 + 0.97 * pow(sin(along * PI), 0.77))
		# A tight curve can fold the inside lip over itself if it gets wider than the turn.
		var speed := tangent.length()
		var turn := absf(tangent.cross(bend))
		if turn > 0.001:
			breadth = minf(breadth, speed * speed * speed / turn)
		points.append(at + normal * breadth)
		points.append(at - normal * breadth * 0.46)
		edge.append(at + normal * breadth * 0.73)
	var colors := PackedColorArray()
	colors.resize(points.size())
	colors.fill(Color(INK, tint.a * 0.91))
	RenderingServer.canvas_item_add_triangle_array(canvas.get_canvas_item(), _trail_indices, points, colors)
	canvas.draw_polyline(edge, tint, 2.6, true)


static func curve_point(from: Vector2, control: Vector2, to: Vector2, t: float) -> Vector2:
	return from.lerp(control, t).lerp(control.lerp(to, t), t)


static func _make_trail_indices() -> PackedInt32Array:
	var indices := PackedInt32Array()
	for i in range(TRAIL_SEGMENTS):
		var first := i * 2
		indices.append_array(PackedInt32Array([first, first + 1, first + 2, first + 2, first + 1, first + 3]))
	return indices


static func facets(canvas: Node2D, at: Vector2, direction: float, distance: float, fade: float,
		tint: Color, count: int = 4) -> void:
	if fade <= 0.003:
		return
	for i in range(count):
		var angle := direction + (float(i) - float(count - 1) * 0.5) * 0.32
		var axis := Vector2.from_angle(angle)
		var reach := distance * (0.6 + 0.21 * (i % 3))
		var start := at + axis * reach
		var length := 11.0 + 5.0 * (i % 3)
		tapered_line(canvas, start, start + axis * length, 3.0 + float(i % 2), Color(tint, fade))
