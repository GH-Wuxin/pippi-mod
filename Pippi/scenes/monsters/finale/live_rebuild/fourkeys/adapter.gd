extends Node2D
## D/F/J/K use the reviewed r2 idle clips and the authored beat-specific moves.
## Combat remains authoritative: we sample its clock; nothing here advances an action.
const BODY: PackedScene = preload("res://Pippi/scenes/monsters/finale/defeats/guards/FourKeyRig.tscn")
const BODY_SCALE := 0.53 # matches the first frame of AuthoredDefeat for all four guards
const MOVE_IDS := [&"key", &"hold", &"jack", &"lift", &"faster"]
var lane: int = 0
var rig: Skeleton2D
var _beat: int = 1
var _ink: Node2D
var _mounts: Array[Array] = []

func setup(species: String) -> void:
    lane = clampi("dfjk".find(species.to_lower().right(1)), 0, 3)
    if is_inside_tree():
        _build()
        sample(0.0, "idle", 0.0, 9.0, false)

func _ready() -> void:
    _build()
    sample(0.0, "idle", 0.0, 9.0, false)

func _build() -> void:
    if rig != null:
        return
    rig = BODY.instantiate() as Skeleton2D
    rig.name = "LiveFourKeyRig"
    rig.lane = lane
    rig.scale = Vector2.ONE * BODY_SCALE
    add_child(rig)
    rig.set_process(false)
    _mount_ink()

func _mount_ink() -> void:
    # Preview surfaces span Z=5..36. Only the relative order inside this
    # actor matters. In combat the whole actor must sit at the one native
    # battle Z plane, below its own intent markers and other overlays.
    _ink = Node2D.new()
    _ink.name = "BattleInk"
    add_child(_ink)
    for sprite: Sprite2D in rig.find_children("*", "Sprite2D", true, false):
        _mounts.append([sprite.z_index, _mounts.size(), sprite, null])
    _mounts.sort_custom(func(a: Array, b: Array) -> bool:
        return a[0] < b[0] or (a[0] == b[0] and a[1] < b[1]))
    for mount in _mounts:
        var original: Sprite2D = mount[2]
        var paint := original.duplicate(0) as Sprite2D
        paint.z_index = 0
        paint.z_as_relative = true
        paint.show_behind_parent = false
        _ink.add_child(paint)
        mount[3] = paint
    # Leave the original tree intact and only hide its drawing; the rig
    # swaps the key texture via CapHinge's first child.
    rig.hide()

func _sync_ink() -> void:
    var inverse := _ink.global_transform.affine_inverse()
    for mount in _mounts:
        var original: Sprite2D = mount[2]
        var paint: Sprite2D = mount[3]
        paint.transform = inverse * original.global_transform
        paint.visible = original.visible
        if paint.texture != original.texture:
            paint.texture = original.texture

func set_battle_context(beat_no: int, _beat_count: int, _intent: String, _values: PackedInt32Array, _masked: bool) -> void:
    _beat = maxi(beat_no, 1)

func sample(clock: float, motion: String = "idle", progress: float = 0.0, hurt_age: float = 9.0, _hard: bool = false) -> void:
    if rig == null or not is_inside_tree():
        return
    var action := StringName(motion) if StringName(motion) in MOVE_IDS else &"idle"
    var u := clampf(progress, 0.0, 2.0)
    rig.sample_clocked(action, u, _beat, lane, clock)
    # A blow compresses the neck and kicks the torso away; toes remain IK planted.
    # Do not let recoil erase the authored attacking-hand contact.
    if hurt_age >= 0.0 and hurt_age < 0.24:
        var weight := pow(1.0 - hurt_age / 0.24, 2.0)
        if action != &"idle":
            weight *= smoothstep(0.0, 0.20, absf(u - 1.0))
        if weight > 0.0:
            var c: Node = rig.controls
            c.neck = maxf(8.0, c.neck - 15.0 * weight)
            c.lean += 4.0 * weight
            c.cap -= 7.0 * weight
            c.eyes = lerpf(c.eyes, 0.68, weight)
            c.wl += Vector2(7.0,-8.0) * weight
            c.wr += Vector2(3.0,-6.0) * weight
            rig.apply_controls()
    _sync_ink()
