extends RefCounted

enum { HEAD, WAIST, BACK_SHOE, FRONT_SHOE }
const REAR_SHOE_X := -24.0

var texture: Texture2D
var marks: PackedVector2Array
var clean_silhouette: bool
var fixed_contacts := false
var _region: Rect2
var _drawing: Rect2


func _init(art: Texture2D, region: Rect2, drawing: Rect2, landmarks: PackedVector2Array, clip_alpha := false) -> void:
	texture = art
	marks = landmarks
	_region = region
	_drawing = drawing
	clean_silhouette = clip_alpha


func draw_painting(canvas: CanvasItem, at: Transform2D) -> void:
	canvas.draw_set_transform_matrix(at)
	canvas.draw_texture_rect_region(texture, _drawing, _region)
	canvas.draw_set_transform(Vector2.ZERO)


static func blend_landmarks(first: PackedVector2Array, last: PackedVector2Array, blend: float) -> PackedVector2Array:
	var positions := PackedVector2Array()
	positions.resize(first.size())
	for i in range(first.size()):
		positions[i] = first[i].lerp(last[i], blend)
	return positions


static func stance_origin(shoes: PackedVector2Array, travel: Vector2, rotation: float) -> Vector2:
	var rear := shoes[0].rotated(rotation)
	var front := shoes[1].rotated(rotation)
	return Vector2(travel.x + REAR_SHOE_X - rear.x, travel.y - maxf(rear.y, front.y))


func shoes(at: Transform2D = Transform2D.IDENTITY) -> PackedVector2Array:
	return PackedVector2Array([at * marks[BACK_SHOE], at * marks[FRONT_SHOE]])


func registration(heel: Vector2, head: Vector2) -> Transform2D:
	if fixed_contacts:
		return Transform2D.IDENTITY
	var original_heel := marks[BACK_SHOE]
	var original_head := marks[HEAD]
	var angle := (original_head - original_heel).angle_to(head - heel)
	var at := Transform2D(clampf(angle, -0.104, 0.104), Vector2.ZERO)
	# A single translation and rotation carry every pixel, including the hands and feet.
	var pivot := original_heel.lerp(original_head, 0.72)
	at.origin = heel.lerp(head, 0.72) - at * pivot
	return at
