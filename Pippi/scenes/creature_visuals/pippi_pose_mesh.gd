extends RefCounted

enum { HEAD, WAIST, BACK_SHOE, FRONT_SHOE }
const Costume = preload("res://Pippi/scenes/creature_visuals/pippi_costume_marks.gd")
const REAR_SHOE_X := -24.0

var texture: Texture2D
var marks: PackedVector2Array
var collar: Vector2
var wrist: Transform2D
var collar_exposed: bool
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
	var sheet := art.resource_path.get_file().get_basename()
	var drawings: Dictionary = Costume.MARKS.get(sheet, {})
	var fittings: Array = drawings.get(Vector2i(region.position), [])
	if fittings.is_empty():
		# Other character skins may replace the atlas. Keep the pose drawable.
		collar = marks[HEAD].lerp(marks[WAIST], 0.46)
		wrist = Transform2D(-0.9, marks[WAIST] + Vector2(-24, -9))
		collar_exposed = true
		return
	collar = marks[HEAD] + Vector2(fittings[0])
	wrist = Transform2D(deg_to_rad(float(fittings[2])), marks[HEAD] + Vector2(fittings[1]))
	collar_exposed = fittings[3]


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
