extends Node2D

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_art.gd")
const PowerFlipbook = preload("res://Pippi/scenes/creature_visuals/pippi_power_flipbook.gd")
const PoseMesh = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")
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
    var region: Rect2
    var drawing: Rect2
    var portrait: Rect2
    var marks := PackedVector2Array()
    var grip: Vector2
    var shaft: Vector2
    var mesh: PoseMesh

    func _init(sheet: Array, index: int) -> void:
        texture = sheet[0]
        var scale_factor: float = sheet[1][index]
        var record: Array = sheet[2][index]
        region = Rect2(record[0])
        var origin: Vector2 = record[1]
        drawing = Rect2(-origin * scale_factor, region.size * scale_factor)
        var landmarks: Array = record[2]
        for pixel: Vector2 in landmarks:
            marks.append((pixel - origin) * scale_factor)
        shaft = marks[NIB] - marks[CAP]
        grip = marks[CAP] + shaft * 0.56
        var portrait_size := Vector2(94.0, 90.0) / scale_factor
        var face_center: Vector2 = region.position + landmarks[HEAD] + Vector2(-6, 1) / scale_factor
        portrait = Rect2(face_center - portrait_size * 0.5, portrait_size).intersection(region)

    func surface() -> PoseMesh:
        if mesh == null:
            mesh = PoseMesh.new(texture, region, drawing, marks, marks[CAP], marks[NIB], 18.0)
        return mesh

static var _cache := {}
var _source: Cel
var _targets := PackedVector2Array()
var _grip_transform := Transform2D.IDENTITY
var _power := PowerFlipbook.new()
var _playing_power := false
var _carry_pen := true
var nib := Vector2.ZERO
var barrel_cap := Vector2.ZERO
var head_center := Vector2.ZERO

func _ready() -> void:
    texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR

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
    return nib_at(VARIANTS[variant], float(CONTACT_FRAME), wounded)

static func _segment(track: Array, frame: float) -> int:
    var index := 0
    while index < track.size()-2 and frame > track[index+1].x:
        index += 1
    return index

static func _fraction(a: Vector4, b: Vector4, frame: float, resting: bool) -> float:
    var t := clampf((frame-a.x)/(b.x-a.x), 0.0, 1.0)
    return lerpf(t, smoothstep(0.0, 1.0, t), 0.72 if resting else 0.35)

static func _sample(clip: StringName, frame: float, wounded: bool) -> Array:
    var track: Array = TRACKS[clip]
    var index := _segment(track, frame)
    var a: Vector4 = track[index]
    var b: Vector4 = track[index + 1]
    var resting := clip == &"idle"
    var t := _fraction(a, b, frame, resting)
    var left := _cel(int(a.y), clip, wounded)
    var right := _cel(int(b.y), clip, wounded)
    var source := left if t < 0.5 else right
    var offset := _offset(a, wounded).lerp(_offset(b, wounded), t)
    var head := left.marks[HEAD].lerp(right.marks[HEAD], t) + offset
    var waist := left.marks[BELT].lerp(right.marks[BELT], t) + offset
    var grip := left.grip.lerp(right.grip, t) + offset
    var angle := lerp_angle(left.shaft.angle(), right.shaft.angle(), t)
    if resting:
        var breath := sin(TAU * frame / (IDLE_FRAMES * 0.5))
        var tremble := 0.85 * sin(TAU * frame / 9.0) * pow(maxf(0.0, breath), 2.0) if wounded else 0.0
        head += Vector2(1.1 * breath + tremble, -1.8 * breath)
        waist += Vector2(-0.38 * breath, -0.55 * breath)
        grip += Vector2(0.95 * breath + tremble, -1.35 * breath)
        angle += 0.021 * breath
    var targets := PackedVector2Array([head, waist,
        left.marks[BACK_FOOT].lerp(right.marks[BACK_FOOT], t) + offset,
        left.marks[FRONT_FOOT].lerp(right.marks[FRONT_FOOT], t) + offset])
    return [source, targets, grip, angle]

# Effects sample this exact painted path even after the hand has begun to retract.
static func nib_at(clip: StringName, frame: float, wounded: bool) -> Vector2:
    if clip == &"power":
        return PowerFlipbook.tip_at(frame, wounded)
    var sample := _sample(clip, frame, wounded)
    var source: Cel = sample[0]
    return PoseMesh.grip_transform(source.grip, source.shaft, sample[2], sample[3]) * source.marks[NIB]

static func _bridge(transition: Array, wounded: bool) -> Array:
    if transition.is_empty():
        return []
    var pose: Array
    if transition[0] == &"power":
        pose = PowerFlipbook.pose_targets(transition[1], wounded)
    else:
        pose = _sample(transition[0], transition[1], wounded).slice(1)
    pose.append(transition[2])
    return pose

func display(frame: float, clip: StringName, wounded: bool, carry_pen := true, transition: Array = []) -> void:
    if clip == &"power" and frame > 86.0 and transition.is_empty():
        var rest := smoothstep(86.0, POWER_FRAMES, frame)
        if rest < 0.5:
            transition = [&"idle", 0.0, rest]
        else:
            transition = [&"power", frame, 1.0 - rest]
            clip = &"idle"
            frame = 0.0
    _playing_power = clip == &"power"
    _carry_pen = carry_pen
    var bridge := _bridge(transition, wounded)
    if _playing_power:
        _power.seek(frame, wounded, bridge)
        nib = _power.nib
        barrel_cap = _power.cap
        head_center = _power.head
        queue_redraw()
        return
    var sample := _sample(clip, frame, wounded)
    _source = sample[0]
    _targets = sample[1]
    var grip: Vector2 = sample[2]
    var angle: float = sample[3]
    if not bridge.is_empty():
        _targets = PoseMesh.blend_landmarks(_targets, bridge[0], bridge[3])
        grip = grip.lerp(bridge[1], bridge[3])
        angle = lerp_angle(angle, bridge[2], bridge[3])
    _grip_transform = PoseMesh.grip_transform(_source.grip, _source.shaft, grip, angle)
    head_center = _targets[HEAD]
    barrel_cap = _grip_transform * _source.marks[CAP]
    nib = _grip_transform * _source.marks[NIB]
    queue_redraw()

func portrait_frame() -> Array:
    if _playing_power:
        return _power.portrait_frame()
    return [_source.texture, _source.portrait]

func _draw() -> void:
    if _playing_power:
        _power.draw_on(self, _carry_pen)
    elif _source != null:
        _source.surface().draw_on(self, _targets, _grip_transform)

