extends "res://Pippi/scenes/monsters/series_actor.gd"

@export var blue := false
const Fx := preload("res://Pippi/scenes/monsters/drum_waves.gd")
const Motion := preload("res://Pippi/scenes/monsters/drum_motion.gd")
const Rig := preload("res://Pippi/scenes/monsters/drum_rig.gd")
const CLIPS := {
    "don_1": preload("res://Pippi/audio/monsters/drum_beasts/don_1.wav"),
    "don_2": preload("res://Pippi/audio/monsters/drum_beasts/don_2.wav"),
    "big": preload("res://Pippi/audio/monsters/drum_beasts/big_don.wav"),
    "gather": preload("res://Pippi/audio/monsters/drum_beasts/gather.wav"),
    "left": preload("res://Pippi/audio/monsters/drum_beasts/kat_left.wav"),
    "right": preload("res://Pippi/audio/monsters/drum_beasts/kat_right.wav"),
    "rim": preload("res://Pippi/audio/monsters/drum_beasts/rim.wav"),
    "brace": preload("res://Pippi/audio/monsters/drum_beasts/brace.wav"),
    "scuff": preload("res://Pippi/audio/monsters/drum_beasts/scuff.wav"),
    "hurt": preload("res://Pippi/audio/monsters/drum_beasts/hurt.wav"),
    "fall": preload("res://Pippi/audio/monsters/drum_beasts/fall.wav"),
}
# Times measured in the animation clock. Damage / Block / Strength owns the
# contact frame. A paused frame or an interrupted attack cannot queue a late hit.
const IMPACT := {"don":.36, "gather":.48, "big":.66, "brace":.35, "left":.17, "right":.17, "rim":.42}
const END := {"don":.69, "gather":.85, "big":1.16, "brace":.84, "left":.32, "right":.32, "rim":.81}
var bus := ""
var motion := "idle"
var ticket := 0
var age := 0.0
var clock := 0.0
var pace := 1.0
var landed := false
var charged := false
var alternate := false
var last_don := -10.0
var hit_age := 9.0
var targets := PackedVector2Array()
var echo := ""
var echo_age := 9.0
var echo_targets := PackedVector2Array()
var joints := Motion.new()
var rig := Rig.new()
var charge_amount := 0.0
var fade := 1.0

func _ready() -> void:
    texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    _sample()

func setup(audio_bus: String) -> void:
    bus = audio_bus
    queue_redraw()

func _play(key: String, gain: float, pitch := 1.0) -> void:
    if bus.is_empty() or not is_inside_tree():
        return
    var voice := AudioStreamPlayer.new()
    voice.stream = CLIPS[key]
    voice.bus = bus
    voice.volume_db = gain
    voice.pitch_scale = pitch
    add_child(voice)
    voice.finished.connect(voice.queue_free)
    voice.play()

func begin_move(kind: String, points: PackedVector2Array, fast: bool) -> int:
    if motion == "dead" or not IMPACT.has(kind):
        return -1
    ticket += 1
    motion = kind
    targets = locked(points)
    age = 0.0
    pace = 1.54 if fast else 1.0
    landed = false
    if kind == "gather":
        _play("gather", -7.0, pace)
    elif kind in ["don", "big", "brace", "rim"]:
        _play("scuff", -13.0, 1.23 if blue else .94)
    _sample()
    return ticket

func winding_up(id: int) -> bool:
    return id == ticket and IMPACT.has(motion) and not landed and age < float(IMPACT[motion])

func contact(id: int) -> void:
    if id != ticket or landed or not IMPACT.has(motion):
        return
    landed = true
    age = IMPACT[motion]
    echo = motion
    echo_age = 0.0
    echo_targets = targets
    match motion:
        "don":
            _play("don_2" if alternate else "don_1", -5.6 if clock - last_don < 1.6 else -4.0)
            alternate = not alternate
            last_don = clock
        "gather": charged = true
        "big":
            charged = false
            last_don = clock
            _play("big", -2.4)
        "brace": _play("brace", -6.0)
        "rim": _play("rim", -4.1)
        "left", "right": _play(motion, -5.2)
    _sample()

func recovering(id: int) -> bool:
    return id == ticket and landed and END.has(motion) and age < float(END[motion])

func hurt() -> void:
    if motion == "dead":
        return
    if hit_age > .085:
        _play("hurt", -11.0, 1.28 if blue else 1.0)
    hit_age = 0.0
    _sample()

func fall() -> void:
    if motion == "dead":
        return
    ticket += 1
    joints.start_fall()
    motion = "dead"
    age = 0.0
    pace = 1.0
    charged = false
    landed = false
    echo = ""
    _sample()

func _process(delta: float) -> void:
    clock += delta
    charge_amount = move_toward(charge_amount,1.0 if charged else 0.0,delta*pace*5.0)
    hit_age += delta
    echo_age = advance_beat(age,delta*pace,IMPACT.get(motion,1.0),landed)
    var old := age
    age = advance_beat(age,delta*pace,IMPACT.get(motion,1.0),landed)
    if IMPACT.has(motion):
        if not landed:
            age = minf(age, IMPACT[motion])
        elif age >= float(END[motion]):
            motion = "idle"
            pace = 1.0
    elif motion == "dead":
        if old < .32 and age >= .32:
            _play("fall", -4.0, 1.19 if blue else .93)
        if age > .86:
            set_process(false)
    _sample()

func _sample() -> void:
    var sample_age:=age
    if beat_no>1 and motion in ["left","right"] and not landed:
        sample_age=.17*stroke(age/.17,.46)
    joints.sample(blue,motion,sample_age,clock,hit_age,charge_amount)
    if beat_no>1 and motion in ["left","right"] and not landed:
        # The two ears trade places continuously, even if the next hit
        # starts on the same engine frame as the previous rim contact.
        var other=Motion.new()
        other.sample(blue,"right" if motion=="left" else "left",sample_age,clock,hit_age,charge_amount)
        var blend:=transfer(age/.17)
        joints.body=other.body.lerp(joints.body,blend)
        joints.tassel=lerpf(other.tassel,joints.tassel,blend)
        joints.face=other.face.lerp(joints.face,blend)
        for i in 2:
            joints.ears[i]=other.ears[i].lerp(joints.ears[i],blend)
            joints.length[i]=lerpf(other.length[i],joints.length[i],blend)
            joints.rim_contact[i]=lerpf(other.rim_contact[i],joints.rim_contact[i],blend)
    fade = joints.alpha
    self_modulate = Color(1,1,1,fade)
    queue_redraw()

func _draw() -> void:
    var foot := Vector2(joints.body.x,-joints.airborne)
    draw_set_transform(Vector2(foot.x,0),0,Vector2(1.0-joints.airborne*.002,.125))
    draw_circle(Vector2.ZERO,78,Color(0,0,0,.37))
    draw_set_transform(Vector2.ZERO)
    if charged: Fx.heat(self,clock,foot)
    if echo_age < .50: Fx.behind(self,echo,echo_age,echo_targets)
    rig.draw(self,blue,joints)
    if echo_age < .50: Fx.front(self,echo,echo_age,echo_targets,rig.tips)
    if not landed and IMPACT.has(motion):
        Fx.approach(self,motion,age,float(IMPACT[motion]),targets,foot)
    if motion == "dead" and age >= .32 and age < .58:
        Fx.dust(self,Vector2(30,-5),(age-.32)/.26,blue)
