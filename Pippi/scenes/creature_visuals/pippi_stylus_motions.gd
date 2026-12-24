extends Node2D

const Art = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_art.gd")
const PowerFlipbook = preload("res://Pippi/scenes/creature_visuals/pippi_power_flipbook.gd")
const PoseFrame = preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")
const Gestures = preload("res://Pippi/scenes/creature_visuals/pippi_gesture_art.gd")
const GESTURE_ALPHA := preload("res://Pippi/scenes/creature_visuals/pippi_gesture_alpha.gdshader")
const Performer := preload("res://Pippi/scenes/creature_visuals/performer/actor.gd")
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
enum { LAYER_CEL, LAYER_GRIP, LAYER_AXIS, LAYER_WEIGHT, LAYER_PORTRAIT, LAYER_FINGERS, LAYER_PEN }

# Frame, painted cel, movement of the whole figure in game units.
# 0..5 breathe, 6..7 change grip, 8..15 play the action. 16..18 are the flinch, upswing and landing in-betweens.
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
    [Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(5,18,0,0), Vector4(8,9,-1,0), Vector4(11,10,-1,0),
     Vector4(13,17,0,0), Vector4(15,11,1,0), Vector4(18,12,2,0), Vector4(27,13,2,0), Vector4(38,14,1,0),
     Vector4(49,15,0,0), Vector4(ATTACK_FRAMES,0,0,0)],
    [Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(5,18,0,0), Vector4(8,9,0,0), Vector4(13,10,9,-32),
     Vector4(18,11,18,0), Vector4(23,12,19,0), Vector4(32,13,11,0), Vector4(38,18,6,0), Vector4(43,14,3,0),
     Vector4(51,15,0,0), Vector4(ATTACK_FRAMES,0,0,0)],
]

# At low health she keeps her weight higher through the windup.
const WOUNDED_ARC := [
    Vector4(0,0,0,0), Vector4(2,8,0,0), Vector4(5,18,0,0), Vector4(8,9,-1,0), Vector4(11,9,-1,0),
    Vector4(13,17,0,0), Vector4(15,11,1,0), Vector4(18,12,2,0), Vector4(27,13,2,0), Vector4(38,14,1,0),
    Vector4(49,15,0,0), Vector4(ATTACK_FRAMES,0,0,0),
]

const TRACKS := {
    &"idle": IDLE, &"tap": ATTACKS[0], &"arc": ATTACKS[1], &"hop": ATTACKS[2],
    &"hurt": [Vector4(0,0,0,0), Vector4(1,16,0,0), Vector4(2,8,0,0), Vector4(4,9,-1,0), Vector4(6,10,-5,0),
        Vector4(10,11,-9,0), Vector4(15,12,-8,0), Vector4(24,13,-5,0), Vector4(35,14,-2,0),
        Vector4(42,15,0,0), Vector4(47,16,0,0), Vector4(HURT_FRAMES,0,0,0)],
    # High diagonal guard. Only the leading foot opens, with the shaft clear of the face.
    &"guard": [Vector4(0,0,0,0), Vector4(5,8,0,0), Vector4(14,9,0,0), Vector4(28,9,0,0),
        Vector4(40,14,0,0), Vector4(54,15,0,0), Vector4(BLOCK_FRAMES,0,0,0)],
    # The heavier parry brings the pen across the chest, then steps back immediately.
    # Skip the deep closed-eye flinch on both the healthy and the wounded sheets.
    &"block": [Vector4(0,0,0,0), Vector4(4,8,0,0), Vector4(10,9,0,0), Vector4(17,11,0,0),
        Vector4(24,11,0,0), Vector4(32,13,0,0), Vector4(40,14,0,0), Vector4(51,15,0,0),
        Vector4(BLOCK_FRAMES,0,0,0)],
    &"cast": [Vector4(0,0,0,0), Vector4(3,8,0,0), Vector4(9,9,0,0), Vector4(SLIDER_START,10,0,0),
        Vector4(27,11,1,0), Vector4(33,13,2,0), Vector4(40,12,3,0), Vector4(SLIDER_END,13,2,0), Vector4(60,14,1,0),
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
    var _painting: PoseFrame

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

    func surface() -> PoseFrame:
        if _painting == null:
            _painting = PoseFrame.new(texture, region, drawing, marks)
        return _painting

static var _cache := {}
var _paint_material := ShaderMaterial.new()
var _last_ink: ShaderMaterial
var _last_cel: PoseFrame
var _body_ink: ShaderMaterial
var _source: Cel
var _registration := Transform2D.IDENTITY
var _power := PowerFlipbook.new()
var _playing_power := false
var _carry_pen := true
var free_hands := false
var _shown_pose: Array[Array] = [[&"idle", 0.0, 1.0, true, true]]
var _skill_layers: Array[Array] = []
var _skill_pen: Array = []
var _skill_cel: PoseFrame
var _skill_portrait: Array = []
var nib := Vector2.ZERO
var barrel_cap := Vector2.ZERO
var head_center := Vector2.ZERO
var hand_position := Vector2.ZERO
var performer: Performer

func use_performer() -> Performer:
    performer = Performer.new()
    performer.name = &"Pippi"
    add_child(performer)
    register_pose()
    return performer

func register_pose() -> void:
    if performer == null: return
    var p := performer.d
    nib = p.nib
    barrel_cap = p.tail
    head_center = p.head
    hand_position = performer.action_hand()
    if _body_ink == null: return
    var wrist := wrist_frame()
    var collar := collar_position()
    _body_ink.set_shader_parameter("wrist_frame", Vector4(wrist.origin.x, wrist.origin.y, wrist.x.x, wrist.x.y))
    _body_ink.set_shader_parameter("collar_frame", Vector3(collar.x, collar.y, 1.0))
    # Canvas-group vertices are expressed in canvas units. Supply all
    # three columns explicitly: a mat3 uniform expects a Basis, and losing
    # the translation would apply Hidden to the entire actor at screen X.
    var inv := global_transform.affine_inverse()
    _body_ink.set_shader_parameter("to_pippi", Basis(
        Vector3(inv.x.x, inv.x.y, 0), Vector3(inv.y.x, inv.y.y, 0),
        Vector3(inv.origin.x, inv.origin.y, 1)))

func _ready() -> void:
    texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
    _paint_material.shader = GESTURE_ALPHA
    material = _paint_material

static func _cel(code: int, clip: StringName, wounded: bool) -> Cel:
    var name: StringName = &"idle"
    var index := code
    if code >= 16:
        name = &"transition"
        index -= 16
    elif code >= 8:
        name = &"block" if clip == &"guard" else clip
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
    var track: Array = WOUNDED_ARC if wounded and clip == &"arc" else TRACKS[clip]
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
    if resting:
        var breath := sin(TAU * frame / (IDLE_FRAMES * 0.5))
        var tremble := 0.85 * sin(TAU * frame / 9.0) * pow(maxf(0.0, breath), 2.0) if wounded else 0.0
        head += Vector2(1.1 * breath + tremble, -1.8 * breath)
        waist += Vector2(-0.38 * breath, -0.55 * breath)
    var targets := PackedVector2Array([head, waist,
        left.marks[BACK_FOOT].lerp(right.marks[BACK_FOOT], t) + offset,
        left.marks[FRONT_FOOT].lerp(right.marks[FRONT_FOOT], t) + offset])
    return [source, targets, left, right, t]

# Effects sample this exact painted path even after the hand has begun to retract.
static func nib_at(clip: StringName, frame: float, wounded: bool) -> Vector2:
    if clip == &"power":
        return PowerFlipbook.tip_at(frame, wounded)
    if Gestures.has_clip(clip):
        return Gestures.layer(clip, wounded)[LAYER_GRIP]
    var sample := _sample(clip, frame, wounded)
    var source: Cel = sample[0]
    var targets: PackedVector2Array = sample[1]
    return source.surface().registration(targets[BACK_FOOT], targets[HEAD]) * source.marks[NIB]

static func _bridge(transition: Array, wounded: bool) -> Array:
    if transition.is_empty():
        return []
    var targets: PackedVector2Array
    if transition[0] == &"power":
        targets = PowerFlipbook.pose_targets(transition[1], wounded)
    elif Gestures.has_clip(transition[0]):
        targets = Gestures.layer(transition[0], wounded)[LAYER_CEL].marks
    else:
        targets = _sample(transition[0], transition[1], wounded)[1]
    return [targets, transition[2]]

func display(frame: float, clip: StringName, wounded: bool, carry_pen := true, transition: Array = []) -> void:
    if clip == &"power" and frame > 86.0 and transition.is_empty():
        var rest := smoothstep(86.0, POWER_FRAMES, frame)
        if rest < 0.5:
            transition = [&"idle", 0.0, rest]
        else:
            transition = [&"power", frame, 1.0 - rest]
            clip = &"idle"
            frame = 0.0
    _skill_layers.clear()
    _skill_pen.clear()
    _skill_cel = null
    _shown_pose = [[clip, frame, 1.0, carry_pen, true]]
    if not transition.is_empty():
        _shown_pose[0][2] = 1.0 - float(transition[2])
        _shown_pose.append([transition[0], transition[1], transition[2], carry_pen, true])
    _playing_power = clip == &"power"
    _carry_pen = carry_pen
    var bridge := _bridge(transition, wounded)
    if _playing_power:
        _power.seek(frame, wounded, bridge)
        nib = _power.nib
        barrel_cap = _power.cap
        head_center = _power.head
        hand_position = _power.grip
        queue_redraw()
        return
    if Gestures.has_clip(clip):
        var gesture := Gestures.layer(clip, wounded)
        var cel: PoseFrame = gesture[LAYER_CEL]
        var targets := cel.marks
        if not bridge.is_empty():
            targets = PoseFrame.blend_landmarks(targets, bridge[0], bridge[1])
        gesture.append(0.0)
        _display_cel(gesture, targets[BACK_FOOT], targets[HEAD])
        queue_redraw()
        return
    var sample := _sample(clip, frame, wounded)
    _source = sample[0]
    var targets: PackedVector2Array = sample[1]
    if not bridge.is_empty():
        targets = PoseFrame.blend_landmarks(targets, bridge[0], bridge[1])
    _registration = _source.surface().registration(targets[BACK_FOOT], targets[HEAD])
    head_center = _registration * _source.marks[HEAD]
    barrel_cap = _registration * _source.marks[CAP]
    nib = _registration * _source.marks[NIB]
    hand_position = _registration * _source.grip
    queue_redraw()

func shown_pose() -> Array[Array]:
    return _shown_pose


func set_body_ink(ink: ShaderMaterial) -> void:
    _body_ink = ink
    if performer != null:
        if ink != null: ink.set_shader_parameter("articulated", true)
        # Group only while a status is active. All 43 joints remain independently
        # drawable but the resulting silhouette receives a single layer of ink.
        RenderingServer.canvas_item_set_canvas_group_mode(get_canvas_item(),
            RenderingServer.CANVAS_GROUP_MODE_TRANSPARENT if ink != null else RenderingServer.CANVAS_GROUP_MODE_DISABLED,
            6.0, true, 4.0)
        # The group owns a generated rectangle. Clear it when leaving
        # group mode, before it can be drawn as a plain white quad.
        if ink == null:
            RenderingServer.canvas_item_clear(get_canvas_item())
        material = ink
        register_pose()
        return
    material = _body_ink if _body_ink != null else _paint_material
    queue_redraw()


func portrait_material() -> Material:
    return _paint_material


func _grade(ink: ShaderMaterial, cel: PoseFrame) -> void:
    ink.set_shader_parameter("gesture_matte", cel.clean_silhouette)
    ink.set_shader_parameter("fringe_bias", Vector3.ZERO if cel.palette.is_empty() else cel.palette[0])
    ink.set_shader_parameter("cel_tone", Vector4.ZERO if cel.palette.is_empty() else cel.palette[1])


func _refresh_material() -> void:
    var cel := costume_pose()
    if _last_cel == cel and _last_ink == _body_ink:
        return
    _last_cel = cel
    _last_ink = _body_ink
    _grade(_paint_material, cel)
    if _body_ink != null:
        _grade(_body_ink, cel)


func shoes() -> PackedVector2Array:
    if performer != null:
        var p := performer.d
        var soles := PackedVector2Array()
        for side in ["N", "F"]:
            var axis: Vector2 = p["toe"+side] - p["ankle"+side]
            var angle := axis.angle() - Vector2(20,18).angle()
            var edge := Vector2(20 if angle > 0 else -7, 18).rotated(angle)
            soles.append(p["ankle"+side] + edge)
        return soles
    if _skill_cel != null:
        return _skill_cel.shoes(_registration)
    if _playing_power:
        return _power._pose.shoes(_power._registration)
    return _source.surface().shoes(_registration)


func waist_position() -> Vector2:
    if performer != null: return performer.d.hips
    if _skill_cel != null:
        return _registration * _skill_cel.marks[BELT]
    if _playing_power:
        return _power._registration * _power._pose.marks[BELT]
    return _registration * _source.marks[BELT]

static func _cel_layer(cel: Cel, weight: float) -> Array:
    return [cel.surface(), cel.grip, cel.shaft, weight, cel.portrait, []]

static func _motion_sample(clip: StringName, frame: float, wounded: bool, captured: bool) -> Array:
    if clip == &"power":
        return PowerFlipbook.motion_sample(frame, wounded, captured)
    if Gestures.has_clip(clip):
        var gesture := Gestures.layer(clip, wounded)
        return [gesture[LAYER_CEL].marks, [gesture]]
    var sampled := _sample(clip, frame, wounded)
    var layers: Array[Array] = []
    if captured or sampled[2] == sampled[3]:
        layers.append(_cel_layer(sampled[0], 1.0))
    else:
        var weight: float = sampled[4]
        if weight < 1.0:
            layers.append(_cel_layer(sampled[2], 1.0 - weight))
        if weight > 0.0:
            layers.append(_cel_layer(sampled[3], weight))
    return [sampled[1], layers]

func display_skill(samples: Array[Array], wounded: bool, seat_weight := 0.0, seat_head := Vector2.ZERO) -> void:
    _skill_layers.clear()
    _skill_pen.clear()
    _playing_power = false
    _shown_pose = samples
    var total := 0.0
    var heel := Vector2.ZERO
    var head := Vector2.ZERO
    for sample in samples:
        if sample[0] == &"seat":
            continue
        var weight: float = sample[2]
        var drawing := _motion_sample(sample[0], sample[1], wounded, sample[4])
        var marks: PackedVector2Array = drawing[0]
        heel += marks[BACK_FOOT] * weight
        head += marks[HEAD] * weight
        total += weight
        for layer: Array in drawing[1]:
            _add_skill_layer(layer, weight, sample[3])
    if not _skill_layers.is_empty():
        heel /= total
        head /= total
        if seat_weight > 0.0:
            # Ease the standing cel down as the character sits.
            var change := clampf(seat_head.y - head.y, -18.0, 18.0) * smoothstep(0.05, 0.78, seat_weight)
            heel.y += change
            head.y += change
        _select_skill_cel(heel, head)
    queue_redraw()

func _add_skill_layer(layer: Array, sample_weight: float, carry_pen: bool) -> void:
    var weight := sample_weight * float(layer[LAYER_WEIGHT])
    if weight < 0.002:
        return
    var pen := weight if carry_pen and not layer[LAYER_FINGERS].is_empty() else 0.0
    for previous in _skill_layers:
        if previous[LAYER_CEL] == layer[LAYER_CEL]:
            previous[LAYER_WEIGHT] += weight
            previous[LAYER_PEN] += pen
            return
    layer[LAYER_WEIGHT] = weight
    layer.append(pen)
    _skill_layers.append(layer)

func _select_skill_cel(heel: Vector2, head: Vector2) -> void:
    var strongest: Array = _skill_layers[0]
    var previous: Array = []
    for candidate in _skill_layers:
        if float(candidate[LAYER_WEIGHT]) > float(strongest[LAYER_WEIGHT]):
            strongest = candidate
        if candidate[LAYER_CEL] == _skill_cel:
            previous = candidate
    # Keep the current drawing near the crossover to avoid flipping back and forth.
    if not previous.is_empty() and float(strongest[LAYER_WEIGHT]) - float(previous[LAYER_WEIGHT]) < 0.061:
        strongest = previous
    _display_cel(strongest, heel, head)


func _display_cel(layer: Array, heel: Vector2, head: Vector2) -> void:
    _skill_cel = layer[LAYER_CEL]
    _registration = _skill_cel.registration(heel, head, free_hands)
    head_center = _registration * _skill_cel.marks[HEAD]
    _position_skill_pen(layer, _registration)



func _position_skill_pen(layer: Array, registration: Transform2D) -> void:
    _skill_portrait = [_skill_cel.texture, layer[LAYER_PORTRAIT]]
    var grip_at: Vector2 = registration * layer[LAYER_GRIP]
    hand_position = grip_at
    var axis := registration.basis_xform(layer[LAYER_AXIS])
    var integrated: bool = layer[LAYER_FINGERS].is_empty()
    var shaft := axis if integrated else axis.normalized() * PowerFlipbook.PEN_LENGTH
    var fraction := 0.56 if integrated else PowerFlipbook.GRIP_FRACTION
    barrel_cap = grip_at - shaft * fraction
    nib = grip_at + shaft * (1.0 - fraction)
    if float(layer[LAYER_PEN]) > 0.004:
        _skill_pen = [grip_at, axis.angle(), layer[LAYER_FINGERS]]

func portrait_frame() -> Array:
    if _skill_cel != null:
        return _skill_portrait
    if _playing_power:
        return _power.portrait_frame()
    return [_source.texture, _source.portrait]

func costume_pose() -> PoseFrame:
    if _skill_cel != null:
        return _skill_cel
    if _playing_power:
        return _power._pose
    return _source.surface()


func costume_transform() -> Transform2D:
    return _power._registration if _playing_power and _skill_cel == null else _registration


func wrist_frame() -> Transform2D:
    if performer != null:
        var p := performer.d
        return Transform2D(Vector2(p.handN - p.elbowN).angle(), p.wristN)
    return costume_transform() * costume_pose().wrist


func collar_position() -> Vector2:
    if performer != null:
        return performer.d.neck + Vector2(4,11).rotated(performer.rig.bend)
    return costume_transform() * costume_pose().collar


func _draw() -> void:
    if performer != null: return
    if _source == null and not _playing_power and _skill_cel == null:
        return
    _refresh_material()
    if _body_ink != null:
        var wrist := wrist_frame()
        var collar := collar_position()
        _body_ink.set_shader_parameter("wrist_frame", Vector4(wrist.origin.x, wrist.origin.y, wrist.x.x, wrist.x.y))
        _body_ink.set_shader_parameter("collar_frame", Vector3(collar.x, collar.y, float(costume_pose().collar_exposed)))
    if _skill_cel != null:
        _skill_cel.draw_painting(self, _registration)
        if not _skill_pen.is_empty():
            PowerFlipbook.draw_pen(self, _skill_pen[0], _skill_pen[1], Color.WHITE)
            PowerFlipbook.draw_fingers(self, _skill_pen[2], _registration, Color.WHITE)
    elif _playing_power:
        _power.draw_on(self, _carry_pen)
    elif _source != null:
        _source.surface().draw_painting(self, _registration)
