extends Node2D

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_art.gd")
const PowerFlipbook = preload("res://Pippi/scenes/creature_visuals/pippi_power_flipbook.gd")
const VARIANTS := [&"tap", &"arc", &"hop"]
const IDLE_FRAMES := 336
const ATTACK_FRAMES := 58
const CONTACT_FRAME := 18
const HURT_FRAMES := 52
const BLOCK_FRAMES := 66
const CAST_FRAMES := 78
const POWER_FRAMES := 96
const SLIDER_START := 17
const SLIDER_END := 49
const POWER_PEAK := 40
const GRID_X := 16
const GRID_Y := 22
enum { HEAD, BELT, BACK_FOOT, FRONT_FOOT, NIB, CAP }

# Frame, painted cel, movement of the whole figure in game units.
# 0..5 are breathing drawings, 6..7 the grip adjustment, 8..15 the chosen action.
const IDLE := [
    Vector4(0,0,0,0), Vector4(23,1,0,0), Vector4(44,2,0,0), Vector4(65,1,0,0),
    Vector4(77,0,0,0), Vector4(84,3,0,0), Vector4(89,0,0,0), Vector4(111,4,0,0),
    Vector4(139,5,0,0), Vector4(165,0,0,0), Vector4(187,1,0,0), Vector4(212,6,0,0),
    Vector4(235,7,0,0), Vector4(249,7,0,0), Vector4(270,6,0,0), Vector4(293,5,0,0),
    Vector4(315,4,0,0), Vector4(IDLE_FRAMES,0,0,0),
]
const ATTACKS := [
    [Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(7,9,-2,0), Vector4(12,10,-1,0),
     Vector4(18,11,5,0), Vector4(23,12,7,0), Vector4(31,13,3,0), Vector4(41,14,1,0),
     Vector4(50,15,0,0), Vector4(ATTACK_FRAMES,0,0,0)],
    [Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(7,9,-1,0), Vector4(11,10,-1,0),
     Vector4(15,11,1,0), Vector4(18,12,2,0), Vector4(27,13,2,0), Vector4(38,14,1,0),
     Vector4(49,15,0,0), Vector4(ATTACK_FRAMES,0,0,0)],
    [Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(7,9,0,0), Vector4(13,10,9,-32),
     Vector4(18,11,18,0), Vector4(23,12,19,0), Vector4(32,13,11,0), Vector4(43,14,3,0),
     Vector4(51,15,0,0), Vector4(ATTACK_FRAMES,0,0,0)],
]

const TRACKS := {
    &"idle": IDLE, &"tap": ATTACKS[0], &"arc": ATTACKS[1], &"hop": ATTACKS[2],
    &"hurt": [Vector4(0,0,0,0), Vector4(1,8,0,0), Vector4(3,9,-1,0), Vector4(6,10,-5,0),
        Vector4(10,11,-9,0), Vector4(15,12,-8,0), Vector4(24,13,-5,0), Vector4(35,14,-2,0),
        Vector4(44,15,0,0), Vector4(HURT_FRAMES,0,0,0)],
    &"block": [Vector4(0,0,0,0), Vector4(3,8,0,0), Vector4(7,9,0,0), Vector4(13,10,1,0),
        Vector4(19,11,2,0), Vector4(24,12,-1,0), Vector4(33,12,-1,0), Vector4(40,13,1,0),
        Vector4(51,14,0,0), Vector4(60,15,0,0), Vector4(BLOCK_FRAMES,0,0,0)],
    &"cast": [Vector4(0,0,0,0), Vector4(3,8,0,0), Vector4(9,9,0,0), Vector4(SLIDER_START,10,0,0),
        Vector4(27,11,1,0), Vector4(40,12,3,0), Vector4(SLIDER_END,13,2,0), Vector4(60,14,1,0),
        Vector4(70,15,0,0), Vector4(CAST_FRAMES,0,0,0)],
}

class Cel:
    var texture: Texture2D
    var portrait: Rect2
    var marks := PackedVector2Array()
    var points := PackedVector2Array()
    var uvs := PackedVector2Array()
    var body_weights := PackedVector4Array()
    var pen_weights := PackedFloat32Array()

    func _init(sheet: Array, index: int) -> void:
        texture = sheet[0]
        var scale_factor: float = sheet[1]
        var record: Array = sheet[2][index]
        var region := Rect2(record[0])
        var origin: Vector2 = record[1]
        var landmarks: Array = record[2]
        for pixel: Vector2 in landmarks:
            marks.append((pixel - origin) * scale_factor)
        var portrait_size := Vector2(94.0, 90.0) / scale_factor
        var face_center: Vector2 = region.position + landmarks[HEAD] + Vector2(-6, 1) / scale_factor
        portrait = Rect2(face_center - portrait_size * 0.5, portrait_size).intersection(region)
        for y in range(GRID_Y + 1):
            for x in range(GRID_X + 1):
                var pixel := region.size * Vector2(float(x) / GRID_X, float(y) / GRID_Y)
                var point := (pixel - origin) * scale_factor
                points.append(point)
                uvs.append((region.position + pixel) / texture.get_size())
                var weights := Vector4(influence(point, marks[HEAD], 53), influence(point, marks[BELT], 44),
                    influence(point, marks[BACK_FOOT], 35), influence(point, marks[FRONT_FOOT], 35))
                var closest := Geometry2D.get_closest_point_to_segment(point, marks[CAP], marks[NIB])
                var pen := 3.8 * exp(-point.distance_squared_to(closest) / 145.0)
                var total := weights.x + weights.y + weights.z + weights.w + pen
                body_weights.append(weights / total)
                pen_weights.append(pen / total)

    static func influence(point: Vector2, joint: Vector2, radius: float) -> float:
        return 1.0 / pow(1.0 + point.distance_squared_to(joint) / (radius * radius), 2.4)

static var _cache := {}
var _indices := PackedInt32Array()
var _vertices := PackedVector2Array()
var _source: Cel
var _power := PowerFlipbook.new()
var _playing_power := false
var nib := Vector2.ZERO
var barrel_cap := Vector2.ZERO
var head_center := Vector2.ZERO

func _ready() -> void:
    texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
    for y in range(GRID_Y):
        for x in range(GRID_X):
            var i := y * (GRID_X + 1) + x
            _indices.append_array(PackedInt32Array([i, i+1, i+GRID_X+2, i, i+GRID_X+2, i+GRID_X+1]))

static func _cel(code: int, clip: StringName, wounded: bool) -> Cel:
    var name: StringName = &"idle"
    var index := code
    if code >= 8:
        name = clip
        index -= 8
    elif code >= 6:
        name = &"grip"
        index -= 6
    if wounded:
        name = StringName("wounded_" + String(name))
    if not _cache.has(name):
        var frames: Array[Cel] = []
        var sheet: Array = Art.SHEETS[name]
        for n in range(sheet[2].size()):
            frames.append(Cel.new(sheet, n))
        _cache[name] = frames
    return _cache[name][index]

static func _offset(key: Vector4, wounded: bool) -> Vector2:
    return Vector2(key.z, key.w) * (Vector2(0.72, 0.67) if wounded else Vector2.ONE)

static func contact_point(variant: int, wounded: bool) -> Vector2:
    for key: Vector4 in ATTACKS[variant]:
        if int(key.x) == CONTACT_FRAME:
            return _cel(int(key.y), VARIANTS[variant], wounded).marks[NIB] + _offset(key, wounded)
    return Vector2.ZERO

static func _segment(track: Array, frame: float) -> int:
    var index := 0
    while index < track.size()-2 and frame > track[index+1].x:
        index += 1
    return index

static func _fraction(a: Vector4, b: Vector4, frame: float, resting: bool) -> float:
    var t := clampf((frame-a.x)/(b.x-a.x), 0.0, 1.0)
    return lerpf(t, smoothstep(0.0, 1.0, t), 0.72 if resting else 0.35)

static func _wrist_curve(clip: StringName, frame: float, wounded: bool) -> Vector2:
    if clip != &"cast" or frame <= SLIDER_START or frame >= SLIDER_END:
        return Vector2.ZERO
    var phase := TAU * (frame - SLIDER_START) / (SLIDER_END - SLIDER_START)
    return Vector2(12.0 if wounded else 15.0, 0.0) * sin(phase)

# Effects sample this exact painted path even after the hand has begun to retract.
static func nib_at(clip: StringName, frame: float, wounded: bool) -> Vector2:
    if clip == &"power":
        return PowerFlipbook.tip_at(frame, wounded)
    var track: Array = TRACKS[clip]
    var index := _segment(track, frame)
    var a: Vector4 = track[index]
    var b: Vector4 = track[index+1]
    var from := _cel(int(a.y), clip, wounded).marks[NIB] + _offset(a, wounded)
    var to := _cel(int(b.y), clip, wounded).marks[NIB] + _offset(b, wounded)
    return from.lerp(to, _fraction(a, b, frame, false)) + _wrist_curve(clip, frame, wounded)

func display(frame: float, clip: StringName, wounded: bool) -> void:
    _playing_power = clip == &"power"
    if _playing_power:
        _power.seek(frame, wounded)
        nib = _power.nib
        barrel_cap = _power.cap
        head_center = _power.head
        queue_redraw()
        return
    var resting := clip == &"idle"
    var track: Array = TRACKS[clip]
    var index := _segment(track, frame)
    var a: Vector4 = track[index]
    var b: Vector4 = track[index+1]
    var t := _fraction(a, b, frame, resting)
    var left := _cel(int(a.y), clip, wounded)
    var right := _cel(int(b.y), clip, wounded)
    _source = left if t < 0.5 else right
    var offset := _offset(a, wounded).lerp(_offset(b, wounded), t)
    var head := left.marks[HEAD].lerp(right.marks[HEAD], t) + offset
    var belt := left.marks[BELT].lerp(right.marks[BELT], t) + offset
    var rear := left.marks[BACK_FOOT].lerp(right.marks[BACK_FOOT], t) + offset
    var front := left.marks[FRONT_FOOT].lerp(right.marks[FRONT_FOOT], t) + offset
    nib = left.marks[NIB].lerp(right.marks[NIB], t) + offset + _wrist_curve(clip, frame, wounded)
    if resting:
        var breath := sin(TAU * frame / (IDLE_FRAMES * 0.5))
        var tremble := 0.0
        if wounded:
            tremble = 0.95 * sin(TAU * frame / 9.0) * pow(maxf(0.0, breath), 2.0)
        head += Vector2(1.3 * breath + tremble, 1.5 * breath)
        belt += Vector2(-0.55 * breath, 0.45 * breath)
        nib += Vector2(0.8 * breath + tremble, 1.2 * breath)
    var head_delta := head - _source.marks[HEAD]
    var belt_delta := belt - _source.marks[BELT]
    var rear_delta := rear - _source.marks[BACK_FOOT]
    var front_delta := front - _source.marks[FRONT_FOOT]
    # Carry the nib and the gripping hands along a rotation, keeping the pen straight.
    var angle_a := (left.marks[NIB] - left.marks[CAP]).angle()
    var angle_b := (right.marks[NIB] - right.marks[CAP]).angle()
    var pen_angle := lerp_angle(angle_a, angle_b, t) - (angle_a if _source == left else angle_b)
    var rotation_basis := Transform2D(pen_angle, Vector2.ZERO)
    var pen_translation := nib - rotation_basis * _source.marks[NIB]
    barrel_cap = rotation_basis * _source.marks[CAP] + pen_translation
    head_center = head
    _vertices.resize(_source.points.size())
    for i in range(_vertices.size()):
        var p := _source.points[i]
        var weights := _source.body_weights[i]
        var pen_delta := rotation_basis * p + pen_translation - p
        _vertices[i] = p + weights.x*head_delta + weights.y*belt_delta + weights.z*rear_delta + weights.w*front_delta + _source.pen_weights[i]*pen_delta
    queue_redraw()

func portrait_frame() -> Array:
    if _playing_power:
        return _power.portrait_frame()
    return [_source.texture, _source.portrait]

func _draw() -> void:
    if _playing_power:
        _power.draw_on(self)
    elif _source != null and not _indices.is_empty():
        RenderingServer.canvas_item_add_triangle_array(get_canvas_item(), _indices, _vertices,
            PackedColorArray([Color.WHITE]), _source.uvs, PackedInt32Array(), PackedFloat32Array(), _source.texture.get_rid())

