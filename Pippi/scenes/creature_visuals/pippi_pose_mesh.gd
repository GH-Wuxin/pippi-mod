extends RefCounted

enum { HEAD, WAIST, BACK_SHOE, FRONT_SHOE }
const Costume = preload("res://Pippi/scenes/creature_visuals/pippi_costume_marks.gd")
const REAR_SHOE_X := -24.0

# Calibrated from the median fringe, dark hair, blouse and navy cloth in each sheet.
# Wounded drawings use their own resting palette. Values are 8-bit RGB corrections,
# then shadow, highlight, navy blue and a bounded edge contrast coefficient.
const PALETTE := {
	&"arc": [Vector3(-4, -2, -1), Vector4(-3, -1, 3, 0.26)],
	&"block": [Vector3(-1, -2, 2), Vector4(-1, 0, 3, 0.31)],
	&"cast": [Vector3(7, 2, 5), Vector4(-1, 5, 2, 0.29)],
	&"gesture_actions": [Vector3(-5, -2, 2), Vector4(-2, -1, 4, 0.19)],
	&"gesture_actions_wounded": [Vector3(3, -1, 6), Vector4(0, 1, 2, 0.16)],
	&"gesture_inputs": [Vector3(-7, -11, 0), Vector4(-11, -1, 5, 0.21)],
	&"gesture_inputs_wounded": [Vector3(-2, -8, 1), Vector4(-4, 1, 4, 0.12)],
	&"gesture_reactions": [Vector3(1, 0, 3), Vector4(-2, 3, 2, 0.29)],
	&"gesture_reactions_wounded": [Vector3(1, 0, 1), Vector4(0, 4, -2, 0.22)],
	&"gesture_settle": [Vector3(-7, -6, 2), Vector4(-10, -1, 5, 0.22)],
	&"grip": [Vector3(0, 0, 5), Vector4(-3, -1, 3, 0.20)],
	&"hop": [Vector3(0, -1, 0), Vector4(-1, -1, 2, 0.21)],
	&"hurt": [Vector3(0, 0, 0), Vector4(-1, 0, 1, 0.28)],
	&"idle": [Vector3(0, 0, 0), Vector4(0, 0, 0, 0.21)],
	&"power": [Vector3(0, -1, 0), Vector4(0, 0, 0, 0.20)],
	&"stylus_transitions": [Vector3(2, -7, 2), Vector4(-5, 2, 5, 0.26)],
	&"tap": [Vector3(-6, -6, -5), Vector4(-5, -3, 2, 0.22)],
	&"wounded_arc": [Vector3(6, 1, 3), Vector4(-2, 4, 3, 0.31)],
	&"wounded_block": [Vector3(7, 1, 3), Vector4(-1, 6, 3, 0.33)],
	&"wounded_cast": [Vector3(8, 1, 4), Vector4(1, 6, 0, 0.27)],
	&"wounded_grip": [Vector3(5, 0, 2), Vector4(-3, 1, 3, 0.18)],
	&"wounded_hop": [Vector3(6, -2, 5), Vector4(-1, 0, 2, 0.26)],
	&"wounded_hurt": [Vector3(9, 5, 4), Vector4(3, 6, 0, 0.28)],
	&"wounded_idle": [Vector3(0, 0, 0), Vector4(0, 0, 0, 0.16)],
	&"wounded_power": [Vector3(6, -1, -3), Vector4(1, 3, 0, 0.21)],
	&"wounded_tap": [Vector3(3, -1, 0), Vector4(-3, 4, 3, 0.28)],
}

var palette: Array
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
	palette = PALETTE.get(sheet, []) if art.resource_path.begins_with("res://Pippi/images/creature_visuals/pippi/stylus/") else []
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


func registration(heel: Vector2, head: Vector2, free_hands := false) -> Transform2D:
	if fixed_contacts and not free_hands:
		return Transform2D.IDENTITY
	var original_heel := marks[BACK_SHOE]
	var original_head := marks[HEAD]
	var source := original_head - original_heel
	var target := head - heel
	var angle := source.angle_to(target)
	# Register each cel to the continuous heel-to-head line. Both shoes, the pen,
	# costume and face share this transform. Large changes still use the drawn crouch.
	var fit := clampf(target.length() / maxf(1.0, source.length()), 0.957, 1.043)
	var at := Transform2D(clampf(angle, -0.16, 0.16), Vector2.ZERO).scaled_local(Vector2.ONE * fit)
	var pivot := original_heel.lerp(original_head, 0.72)
	at.origin = heel.lerp(head, 0.72) - at * pivot
	return at
