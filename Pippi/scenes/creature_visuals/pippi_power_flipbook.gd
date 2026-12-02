extends RefCounted

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_power_art.gd")
const PoseFrame = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")

# The stylus is a single rigid prop. Coordinates are measured from the tail to the nib.
const PEN_LENGTH := 144.0
const GRIP_FRACTION := 0.59
const TAKEOFF := 24.0
const TOUCHDOWN := 56.0
enum { REGION, SCALE, ORIGIN, HEAD, GRIP, ANGLE, FINGERS, FINGERS_AT }

var _body: Texture2D
var _drawing: Array
var _angle := 0.0
var _pose: PoseFrame
var _registration := Transform2D.IDENTITY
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

static func _landmarks(data: Array, shoe_pixels: Vector4) -> PackedVector2Array:
    var origin: Vector2 = data[ORIGIN]
    var pose_scale: float = data[SCALE]
    var forehead: Vector2 = (data[HEAD] - origin) * pose_scale
    var rear := (Vector2(shoe_pixels.x, shoe_pixels.y) - origin) * pose_scale
    var front := (Vector2(shoe_pixels.z, shoe_pixels.w) - origin) * pose_scale
    var shoe_y := maxf(rear.y, front.y)
    var waist := Vector2(forehead.x * 0.36, lerpf(forehead.y, shoe_y, 0.48))
    return PackedVector2Array([forehead, waist, rear, front])


static func _sample(frame: float, wounded: bool) -> Array:
    var start := _segment(frame)
    var end := mini(start + 1, Art.STARTS.size() - 1)
    var blend := smoothstep(0.0, 1.0, clampf((frame - Art.STARTS[start]) /
        float(maxi(Art.STARTS[end] - Art.STARTS[start], 1)), 0.0, 1.0))
    var a: Array = Art.FRAMES[int(wounded)][Art.DRAWINGS[start]]
    var b: Array = Art.FRAMES[int(wounded)][Art.DRAWINGS[end]]
    return [Art.DRAWINGS[start if blend < 0.5 else end], a, b, blend,
        Art.DRAWINGS[start], Art.DRAWINGS[end], int(wounded)]


static func tip_at(frame: float, wounded: bool) -> Vector2:
    var sample := _sample(frame, wounded)
    var state := int(wounded)
    var index: int = sample[0]
    var drawing: Array = Art.FRAMES[state][index]
    var points := _positions(sample, _lift(frame, wounded))
    var registration := _surface_for(state, index).registration(points[PoseFrame.BACK_SHOE], points[PoseFrame.HEAD])
    var grip_at := _original_grip(drawing)
    var axis := Vector2.from_angle(deg_to_rad(drawing[ANGLE]))
    return registration * (grip_at + axis * (PEN_LENGTH * (1.0 - GRIP_FRACTION)))

static func _positions(sample: Array, lift: Vector2) -> PackedVector2Array:
    var soles: Array = Art.SOLES[sample[6]]
    var points := PoseFrame.blend_landmarks(_landmarks(sample[1], soles[sample[4]]), _landmarks(sample[2], soles[sample[5]]), sample[3])
    for i in range(points.size()):
        points[i] += lift
    return points


static func pose_targets(frame: float, wounded: bool) -> PackedVector2Array:
    return _positions(_sample(frame, wounded), _lift(frame, wounded))

static func _surface_for(state: int, index: int) -> PoseFrame:
    if not _surfaces[state].has(index):
        var drawing: Array = Art.FRAMES[state][index]
        var origin: Vector2 = drawing[ORIGIN]
        var size: float = drawing[SCALE]
        var region := Rect2(drawing[REGION])
        _surfaces[state][index] = PoseFrame.new(Art.BODIES[state], region,
            Rect2(-origin * size, region.size * size), _landmarks(drawing, Art.SOLES[state][index]))
    return _surfaces[state][index]

static func _motion_layer(state: int, index: int, weight: float) -> Array:
    var drawing: Array = Art.FRAMES[state][index]
    var original := _original_grip(drawing)
    var axis := Vector2.from_angle(deg_to_rad(drawing[ANGLE]))
    return [_surface_for(state, index), original, axis, weight, _portrait_rect(drawing), drawing]

static func motion_sample(frame: float, wounded: bool, captured: bool) -> Array:
    var sample := _sample(frame, wounded)
    var state := int(wounded)
    var layers: Array[Array] = []
    if captured or sample[4] == sample[5]:
        layers.append(_motion_layer(state, sample[0], 1.0))
    else:
        var mix: float = sample[3]
        if mix < 1.0:
            layers.append(_motion_layer(state, sample[4], 1.0 - mix))
        if mix > 0.0:
            layers.append(_motion_layer(state, sample[5], mix))
    return [_positions(sample, _lift(frame, wounded)), layers]


func seek(frame: float, wounded: bool, bridge: Array = []) -> void:
    var state := int(wounded)
    var sample := _sample(frame, wounded)
    var index: int = sample[0]
    _body = Art.BODIES[state]
    _drawing = Art.FRAMES[state][index]
    var targets := _positions(sample, _lift(frame, wounded))
    if not bridge.is_empty():
        targets = PoseFrame.blend_landmarks(targets, bridge[0], bridge[1])
    _pose = _surface_for(state, index)
    _registration = _pose.registration(targets[PoseFrame.BACK_SHOE], targets[PoseFrame.HEAD])
    grip = _registration * _original_grip(_drawing)
    _angle = deg_to_rad(_drawing[ANGLE]) + _registration.get_rotation()
    head = _registration * _pose.marks[PoseFrame.HEAD]
    var axis := Vector2.from_angle(_angle)
    cap = grip - axis * (PEN_LENGTH * GRIP_FRACTION)
    nib = grip + axis * (PEN_LENGTH * (1.0 - GRIP_FRACTION))

func draw_on(canvas: CanvasItem, carry_pen := true) -> void:
    _pose.draw_painting(canvas, _registration)
    if not carry_pen:
        return
    draw_pen(canvas, grip, _angle, Color.WHITE)
    draw_fingers(canvas, _drawing, _registration, Color.WHITE)

static func _original_grip(drawing: Array) -> Vector2:
    return (drawing[GRIP] - drawing[ORIGIN]) * drawing[SCALE]

static func draw_pen(canvas: CanvasItem, at: Vector2, angle: float, ink: Color) -> void:
    var height := PEN_LENGTH / Art.PEN.get_size().aspect()
    canvas.draw_set_transform(at, angle, Vector2.ONE)
    canvas.draw_texture_rect(Art.PEN,
        Rect2(-PEN_LENGTH * GRIP_FRACTION, -height * 0.5, PEN_LENGTH, height), false, ink)
    canvas.draw_set_transform(Vector2.ZERO)

static func draw_fingers(canvas: CanvasItem, drawing: Array, hand: Transform2D, ink: Color) -> void:
    var scale_factor: float = drawing[SCALE]
    var fingers := Rect2(drawing[FINGERS])
    var fingers_at: Vector2 = (drawing[FINGERS_AT] - drawing[ORIGIN]) * scale_factor
    canvas.draw_set_transform_matrix(hand)
    canvas.draw_texture_rect_region(Art.FINGER_ART, Rect2(fingers_at, fingers.size * scale_factor), fingers, ink)
    canvas.draw_set_transform(Vector2.ZERO)

func portrait_frame() -> Array:
    return [_body, _portrait_rect(_drawing)]

static func _portrait_rect(drawing: Array) -> Rect2:
    var region := Rect2(drawing[REGION])
    var scale_factor: float = drawing[SCALE]
    var center: Vector2 = region.position + drawing[HEAD] + Vector2(-6, 1) / scale_factor
    var size := Vector2(94, 90) / scale_factor
    return Rect2(center - size * 0.5, size).intersection(region)

