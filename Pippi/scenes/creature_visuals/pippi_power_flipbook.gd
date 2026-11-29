extends RefCounted

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_power_art.gd")
const PoseMesh = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")

# The stylus is a single rigid prop. Coordinates are measured from the tail to the nib.
const PEN_LENGTH := 144.0
const PEN_HEIGHT := 12.6
const GRIP_FRACTION := 0.59
const TAKEOFF := 24.0
const TOUCHDOWN := 56.0
enum { REGION, SCALE, ORIGIN, HEAD, GRIP, ANGLE, FINGERS, FINGERS_AT }

var _body: Texture2D
var _drawing: Array
var _angle := 0.0
var _pose: PoseMesh
var _targets := PackedVector2Array()
var _hand_transform := Transform2D.IDENTITY
static var _surfaces := [{}, {}]
var grip := Vector2.ZERO
var nib := Vector2.ZERO
var cap := Vector2.ZERO
var head := Vector2.ZERO

static func _segment(frame: float) -> int:
    for i in range(Art.STARTS.size() - 1, 0, -1):
        if frame >= Art.STARTS[i]:
            return i
    return 0

static func _lift(frame: float, wounded: bool) -> Vector2:
    var t := clampf((frame - TAKEOFF) / (TOUCHDOWN - TAKEOFF), 0.0, 1.0)
    var height := 16.5 if wounded else 25.0
    return Vector2(0, -4.0 * height * t * (1.0 - t))

static func _landmarks(data: Array) -> PackedVector2Array:
    var origin: Vector2 = data[ORIGIN]
    var pose_scale: float = data[SCALE]
    var forehead: Vector2 = (data[HEAD] - origin) * pose_scale
    var shoe_y: float = (data[REGION].size.y - 6 - origin.y) * pose_scale
    var waist := Vector2(forehead.x * 0.36, lerpf(forehead.y, shoe_y, 0.48))
    return PackedVector2Array([forehead, waist, Vector2(-22, shoe_y), Vector2(22, shoe_y)])


static func _sample(frame: float, wounded: bool) -> Array:
    var start := _segment(frame)
    var end := mini(start + 1, Art.STARTS.size() - 1)
    var blend := smoothstep(0.0, 1.0, clampf((frame - Art.STARTS[start]) /
        float(maxi(Art.STARTS[end] - Art.STARTS[start], 1)), 0.0, 1.0))
    var a: Array = Art.FRAMES[int(wounded)][Art.DRAWINGS[start]]
    var b: Array = Art.FRAMES[int(wounded)][Art.DRAWINGS[end]]
    var a_grip: Vector2 = (a[GRIP] - a[ORIGIN]) * a[SCALE]
    var b_grip: Vector2 = (b[GRIP] - b[ORIGIN]) * b[SCALE]
    return [Art.DRAWINGS[start if blend < 0.5 else end], a, b, blend,
        a_grip.lerp(b_grip, blend) + _lift(frame, wounded),
        lerp_angle(deg_to_rad(a[ANGLE]), deg_to_rad(b[ANGLE]), blend)]


static func tip_at(frame: float, wounded: bool) -> Vector2:
    var sample := _sample(frame, wounded)
    return sample[4] + Vector2.from_angle(sample[5]) * (PEN_LENGTH * (1.0 - GRIP_FRACTION))

static func _positions(sample: Array, lift: Vector2) -> PackedVector2Array:
    var points := PoseMesh.blend_landmarks(_landmarks(sample[1]), _landmarks(sample[2]), sample[3])
    for i in range(points.size()):
        points[i] += lift
    return points


static func pose_targets(frame: float, wounded: bool) -> Array:
    var sample := _sample(frame, wounded)
    return [_positions(sample, _lift(frame, wounded)), sample[4], sample[5]]


func seek(frame: float, wounded: bool, bridge: Array = []) -> void:
    var state := int(wounded)
    var sample := _sample(frame, wounded)
    var index: int = sample[0]
    _body = Art.BODIES[state]
    _drawing = Art.FRAMES[state][index]
    var scale_factor: float = _drawing[SCALE]
    var origin: Vector2 = _drawing[ORIGIN]
    var original_grip: Vector2 = (_drawing[GRIP] - origin) * scale_factor
    var original_axis := Vector2.from_angle(deg_to_rad(_drawing[ANGLE]))
    grip = sample[4]
    _angle = sample[5]
    _targets = _positions(sample, _lift(frame, wounded))
    if not bridge.is_empty():
        _targets = PoseMesh.blend_landmarks(_targets, bridge[0], bridge[3])
        grip = grip.lerp(bridge[1], bridge[3])
        _angle = lerp_angle(_angle, bridge[2], bridge[3])
    _hand_transform = PoseMesh.grip_transform(original_grip, original_axis, grip, _angle)
    head = _targets[PoseMesh.HEAD]
    if not _surfaces[state].has(index):
        var region := Rect2(_drawing[REGION])
        _surfaces[state][index] = PoseMesh.new(_body, region,
            Rect2(-origin * scale_factor, region.size * scale_factor), _landmarks(_drawing),
            original_grip - original_axis * 4.0, original_grip + original_axis * 8.0, 13.0)
    _pose = _surfaces[state][index]
    var axis := Vector2.from_angle(_angle)
    cap = grip - axis * (PEN_LENGTH * GRIP_FRACTION)
    nib = grip + axis * (PEN_LENGTH * (1.0 - GRIP_FRACTION))

func draw_on(canvas: CanvasItem, carry_pen := true) -> void:
    var scale_factor: float = _drawing[SCALE]
    var origin: Vector2 = _drawing[ORIGIN]
    _pose.draw_on(canvas, _targets, _hand_transform)
    if not carry_pen:
        return
    canvas.draw_set_transform(grip, _angle, Vector2.ONE)
    canvas.draw_texture_rect(Art.PEN,
        Rect2(-PEN_LENGTH * GRIP_FRACTION, -PEN_HEIGHT * 0.5, PEN_LENGTH, PEN_HEIGHT), false)
    # Only the fingers occlude the barrel, using pixels from this same drawing.
    var fingers := Rect2(_drawing[FINGERS])
    var fingers_at: Vector2 = (_drawing[FINGERS_AT] - origin) * scale_factor
    canvas.draw_set_transform_matrix(_hand_transform)
    canvas.draw_texture_rect_region(Art.FINGER_ART, Rect2(fingers_at, fingers.size * scale_factor), fingers)
    canvas.draw_set_transform(Vector2.ZERO)

func portrait_frame() -> Array:
    var region := Rect2(_drawing[REGION])
    var scale_factor: float = _drawing[SCALE]
    var center: Vector2 = region.position + _drawing[HEAD] + Vector2(-6, 1) / scale_factor
    var size := Vector2(94, 90) / scale_factor
    return [_body, Rect2(center - size * 0.5, size).intersection(region)]

