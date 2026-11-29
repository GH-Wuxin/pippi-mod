extends RefCounted

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_power_art.gd")

# The stylus is a single rigid prop. Coordinates are measured from the tail to the nib.
const PEN_LENGTH := 144.0
const PEN_HEIGHT := 12.6
const GRIP_FRACTION := 0.59
const TAKEOFF := 24.0
const TOUCHDOWN := 56.0
enum { REGION, SCALE, ORIGIN, HEAD, GRIP, ANGLE, FINGERS, FINGERS_AT }

var _body: Texture2D
var _drawing: Array
var _shift := Vector2.ZERO
var _angle := 0.0
var grip := Vector2.ZERO
var nib := Vector2.ZERO
var cap := Vector2.ZERO
var head := Vector2.ZERO

static func _index(frame: float) -> int:
    var tick := floori(frame + 0.0001)
    for i in range(Art.STARTS.size() - 1, 0, -1):
        if tick >= Art.STARTS[i]:
            return Art.DRAWINGS[i]
    return Art.DRAWINGS[0]

static func _lift(frame: float, wounded: bool) -> Vector2:
    var t := clampf((frame - TAKEOFF) / (TOUCHDOWN - TAKEOFF), 0.0, 1.0)
    var height := 16.5 if wounded else 25.0
    return Vector2(0, -4.0 * height * t * (1.0 - t))

static func tip_at(frame: float, wounded: bool) -> Vector2:
    var data: Array = Art.FRAMES[int(wounded)][_index(frame)]
    var handle: Vector2 = (data[GRIP] - data[ORIGIN]) * data[SCALE] + _lift(frame, wounded)
    return handle + Vector2.from_angle(deg_to_rad(data[ANGLE])) * (PEN_LENGTH * (1.0 - GRIP_FRACTION))

func seek(frame: float, wounded: bool) -> void:
    var state := int(wounded)
    _body = Art.BODIES[state]
    _drawing = Art.FRAMES[state][_index(frame)]
    _shift = _lift(frame, wounded)
    var scale_factor: float = _drawing[SCALE]
    var origin: Vector2 = _drawing[ORIGIN]
    grip = (_drawing[GRIP] - origin) * scale_factor + _shift
    head = (_drawing[HEAD] - origin) * scale_factor + _shift
    _angle = deg_to_rad(_drawing[ANGLE])
    var axis := Vector2.from_angle(_angle)
    cap = grip - axis * (PEN_LENGTH * GRIP_FRACTION)
    nib = grip + axis * (PEN_LENGTH * (1.0 - GRIP_FRACTION))

func draw_on(canvas: CanvasItem, carry_pen := true) -> void:
    var scale_factor: float = _drawing[SCALE]
    var origin: Vector2 = _drawing[ORIGIN]
    var region := Rect2(_drawing[REGION])
    var at := _shift - origin * scale_factor
    canvas.draw_texture_rect_region(_body, Rect2(at, region.size * scale_factor), region)
    if not carry_pen:
        return
    canvas.draw_set_transform(grip, _angle, Vector2.ONE)
    canvas.draw_texture_rect(Art.PEN,
        Rect2(-PEN_LENGTH * GRIP_FRACTION, -PEN_HEIGHT * 0.5, PEN_LENGTH, PEN_HEIGHT), false)
    canvas.draw_set_transform(Vector2.ZERO)
    # Only the fingers occlude the barrel, using pixels from this same drawing.
    var fingers := Rect2(_drawing[FINGERS])
    var fingers_at: Vector2 = at + _drawing[FINGERS_AT] * scale_factor
    canvas.draw_texture_rect_region(Art.FINGER_ART, Rect2(fingers_at, fingers.size * scale_factor), fingers)

func portrait_frame() -> Array:
    var region := Rect2(_drawing[REGION])
    var scale_factor: float = _drawing[SCALE]
    var center: Vector2 = region.position + _drawing[HEAD] + Vector2(-6, 1) / scale_factor
    var size := Vector2(94, 90) / scale_factor
    return [_body, Rect2(center - size * 0.5, size).intersection(region)]

