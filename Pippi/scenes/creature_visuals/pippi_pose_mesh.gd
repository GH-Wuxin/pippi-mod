extends RefCounted

enum { HEAD, WAIST, BACK_SHOE, FRONT_SHOE }

const COLUMNS := 22
const ROWS := 28
static var _ink := PackedColorArray([Color.WHITE])
static var _triangles := PackedInt32Array()

var texture: Texture2D
var marks: PackedVector2Array
var _points := PackedVector2Array()
var _uvs := PackedVector2Array()
var _weights := PackedVector4Array()


func _init(art: Texture2D, region: Rect2, drawing: Rect2, landmarks: PackedVector2Array,
		hand_a: Vector2, hand_b: Vector2, rigid_radius: float) -> void:
	texture = art
	marks = landmarks
	var texture_size := art.get_size()
	var left := marks[BACK_SHOE].x
	var right := marks[FRONT_SHOE].x
	var shoe_mid := (left + right) * 0.5
	var shoe_spread := maxf(absf(right - left) * 0.43, 8.0)
	var head := marks[HEAD]
	var waist := marks[WAIST]
	for y in range(ROWS + 1):
		for x in range(COLUMNS + 1):
			var uv := Vector2(float(x) / COLUMNS, float(y) / ROWS)
			var point := drawing.position + uv * drawing.size
			_points.append(point)
			_uvs.append((region.position + uv * region.size) / texture_size)
			var hand := 0.0
			if rigid_radius > 0.0:
				var closest := Geometry2D.get_closest_point_to_segment(point, hand_a, hand_b)
				hand = 1.0 - smoothstep(rigid_radius, rigid_radius + 23.0, point.distance_to(closest))
			var upper := (1.0 - hand) * (1.0 - smoothstep(head.y + 27.0, waist.y - 14.0, point.y))
			var shoes := (1.0 - hand - upper) * smoothstep(waist.y + 10.0, drawing.end.y - 29.0, point.y)
			var front := smoothstep(shoe_mid - shoe_spread, shoe_mid + shoe_spread, point.x)
			if left > right:
				front = 1.0 - front
			_weights.append(Vector4(upper, shoes * (1.0 - front), shoes * front, hand))
	_make_triangles()


static func _make_triangles() -> void:
	if not _triangles.is_empty():
		return
	var stride := COLUMNS + 1
	for y in range(ROWS):
		for x in range(COLUMNS):
			var a := y * stride + x
			var below := a + stride
			_triangles.append_array(PackedInt32Array([a, a + 1, below, a + 1, below + 1, below]))


func draw_on(canvas: CanvasItem, targets: PackedVector2Array, grip: Transform2D) -> void:
	var vertices := PackedVector2Array()
	vertices.resize(_points.size())
	var head_shift := targets[HEAD] - marks[HEAD]
	var waist_shift := targets[WAIST] - marks[WAIST]
	var back_shift := targets[BACK_SHOE] - marks[BACK_SHOE]
	var front_shift := targets[FRONT_SHOE] - marks[FRONT_SHOE]
	for i in range(_points.size()):
		var point := _points[i]
		var w := _weights[i]
		var body := 1.0 - w.x - w.y - w.z - w.w
		vertices[i] = (point + waist_shift) * body + (point + head_shift) * w.x + \
			(point + back_shift) * w.y + (point + front_shift) * w.z + (grip * point) * w.w
	RenderingServer.canvas_item_add_triangle_array(canvas.get_canvas_item(), _triangles,
		vertices, _ink, _uvs, PackedInt32Array(), PackedFloat32Array(), texture.get_rid())


static func blend_landmarks(first: PackedVector2Array, last: PackedVector2Array, blend: float) -> PackedVector2Array:
	var positions := PackedVector2Array()
	positions.resize(first.size())
	for i in range(first.size()):
		positions[i] = first[i].lerp(last[i], blend)
	return positions


# The grip rotates and translates as a unit. The two ends therefore stay on the same shaft.
static func grip_transform(original: Vector2, original_axis: Vector2, target: Vector2,
		target_angle: float) -> Transform2D:
	var xform := Transform2D(wrapf(target_angle - original_axis.angle(), -PI, PI), Vector2.ZERO)
	xform.origin = target - xform * original
	return xform
