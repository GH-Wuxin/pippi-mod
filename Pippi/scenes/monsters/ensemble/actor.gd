extends "res://Pippi/scenes/monsters/series_actor.gd"

@export var species := "serpent"
const ART := {
    "serpent":preload("res://Pippi/scenes/monsters/ensemble/slider.gd"),
    "tick":preload("res://Pippi/scenes/monsters/ensemble/slider.gd"),
    "stack":preload("res://Pippi/scenes/monsters/ensemble/stack.gd"),
    "mouse":preload("res://Pippi/scenes/monsters/ensemble/band.gd"),
    "bird":preload("res://Pippi/scenes/monsters/ensemble/band.gd"),
    "monkey":preload("res://Pippi/scenes/monsters/ensemble/band.gd"),
    "clam":preload("res://Pippi/scenes/monsters/ensemble/band.gd"),
    "clover":preload("res://Pippi/scenes/monsters/ensemble/clover.gd"),
}
const COLORS := {"serpent":"37d6bf","tick":"ffe390","stack":"d387ff","mouse":"ff9c52",
    "bird":"62efda","monkey":"ff7c8d","clam":"ffd24f","clover":"a2ef68"}
const RADII := {"serpent":103,"tick":50,"stack":86,"mouse":67,"bird":58,"monkey":72,"clam":88,"clover":84}
# Wind-up and recovery in seconds. Each actual damage segment drives one contact.
const TIMES := {
    "slide":Vector2(.42,.39),"reverse":Vector2(.47,.37),"bite":Vector2(.28,.25),"snap":Vector2(.24,.25),
    "polish":Vector2(.43,.50),"shine":Vector2(.34,.28),"bounce":Vector2(.32,.34),
    "jump":Vector2(.16,.16),"base":Vector2(.44,.41),"restack":Vector2(.44,.46),
    "keep":Vector2(.29,.22),"cover":Vector2(.20,.23),"stamp":Vector2(.44,.35),
    "whistle":Vector2(.40,.66),"peck":Vector2(.30,.27),
    "clap":Vector2(.33,.32),"overhead":Vector2(.29,.17),"down":Vector2(.19,.22),"encore":Vector2(.19,.24),
    "open":Vector2(.42,.38),"crash":Vector2(.48,.46),
    "leap":Vector2(.36,.36),"hop":Vector2(.24,.21),"hop_back":Vector2(.24,.22),
    "wind":Vector2(.42,.47),"finale":Vector2(.52,.35),"finale_back":Vector2(.29,.32),"wither":Vector2(.15,.78)
}
var texture: Texture2D
var art
var tint := Color.WHITE
var radius := 70
var seed_phase := 0.0
var bus := ""
var motion := "idle"
var ticket := 0
var clock := 0.0
var age := 0.0
var pace := 1.0
var landed := false
var dead := false
var death_age := 0.0
var hit_age := 9.0
var echo_age := 9.0
var echo := ""
var echo_anchor := Vector2.ZERO
var targets := PackedVector2Array()
var echo_targets := PackedVector2Array()
var count := -1
var intent := ""
var masked_intent := false
var opened := 0.0
var reverse := 0.0
var orb := 0.0
var orb_start := 0.0
var lost := 0
var lost_age := 9.0
var thrown := 0
var launches := 0
var stack_height := 0.0
var spent := false

func _ready() -> void:
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    texture=load("res://Pippi/images/monsters/ensemble/"+species+".png")
    art=ART[species].new()
    tint=Color(COLORS[species])
    radius=RADII[species]
    seed_phase=fmod(global_position.x*.021,TAU)

func _exit_tree() -> void:
    # The drawing helper holds the node only during a draw.
    if art: art.n=null

func setup(audio_bus: String) -> void:
    bus=audio_bus

func sync(amount: int, move: String, masked: bool) -> void:
    if dead: return
    if species=="clover" and count>0 and amount<count:
        lost=count
        lost_age=0
        play("leaf",-12.0,1.0+.06*(4-amount))
    if species=="stack":
        if amount>count or amount==0: launches=0
        if count<0: stack_height=float(amount)
    count=amount
    intent=move
    masked_intent=masked

func play(key: String,db: float,pitch:=1.0) -> void:
    if bus.is_empty() or not is_inside_tree(): return
    var p:=AudioStreamPlayer.new()
    p.stream=load("res://Pippi/audio/monsters/ensemble/"+key+".wav")
    p.bus=bus
    p.volume_db=db
    p.pitch_scale=pitch
    add_child(p)
    p.finished.connect(p.queue_free)
    p.play()

func begin_move(kind: String,points: PackedVector2Array,fast: bool) -> int:
    if dead or not TIMES.has(kind): return -1
    ticket+=1
    motion=kind
    orb_start=orb
    targets=locked(points)
    age=0
    pace=1.54 if fast else 1.0
    landed=false
    if kind=="polish": z_index=3
    if kind in ["slide","bite","polish","stamp","whistle","overhead","open","wind","finale"]:
        play("rustle",-15.0,1.18 if species in ["tick","bird"] else .86)
    return ticket

func phase() -> float:
    if not TIMES.has(motion): return 0.0
    var times: Vector2=TIMES[motion]
    return minf(1.0,age/times.x) if not landed else 1.0+clampf((age-times.x)/times.y,0,1)

func winding_up(id: int) -> bool:
    return id==ticket and not dead and TIMES.has(motion) and not landed and age<TIMES[motion].x

func contact(id: int) -> void:
    if id!=ticket or dead or landed or not TIMES.has(motion): return
    landed=true
    age=TIMES[motion].x
    echo=motion
    echo_age=0
    echo_targets=targets
    echo_anchor=art.anchor
    var key: String="polish" if motion=="shine" else motion
    var gain: float={"crash":-5.5,"whistle":-9.0,"cover":-9.5,"jump":-6.0,"finale":-2.5,"finale_back":-2.5,"base":-3.5}.get(key,-4.8)
    var pitch:=1.0
    if motion=="jump":
        thrown=maxi(1,count-launches)
        launches+=1
        pitch=.96+.042*(launches-1)
    if motion=="bounce": pitch=1.0+.038*sin(seed_phase)
    if motion=="wither": spent=true
    play(key,gain,pitch)

func recovering(id: int) -> bool:
    return id==ticket and not dead and landed and TIMES.has(motion) and age<TIMES[motion].x+TIMES[motion].y

func hurt() -> void:
    if dead:return
    art.impulse(species,hit_age)
    hit_age=0.0

func shed(removed: int) -> void:
    if dead: return
    lost=removed
    stack_height=float(removed-1)
    lost_age=0
    if hit_age>0: hurt()
    play("shed",-8.0,.88+.049*lost)

func fall() -> void:
    if dead: return
    dead=true
    z_index=0
    ticket+=1
    death_age=0

func _process(dt: float) -> void:
    if dead:
        var before:=death_age
        death_age+=dt
        # Each sound follows a visible contact, not a common explosion flash.
        var contact_at:float={"serpent":.30,"tick":.285,"stack":.352,"mouse":.37,"bird":.257,"monkey":.361,"clam":.439,"clover":.559}.get(species,.34)
        if before<contact_at and death_age>=contact_at:
            var sound: String={"mouse":"fall_fur","bird":"fall_fur","monkey":"fall_fur","clam":"fall_brass","clover":"wither"}.get(species,"fall_shell")
            play(sound,-5.2,1.24 if species=="tick" else (.90 if species=="serpent" else 1.0))
        self_modulate=Color(1,1,1,1.0-smoothstep(.69,.85,death_age))
        if death_age>=.86: set_process(false)
    else:
        clock+=dt
        hit_age+=dt
        lost_age+=dt
        echo_age+=dt*pace
        age=advance_beat(age,dt*pace,TIMES.get(motion,Vector2.ONE).x,landed)
        if TIMES.has(motion):
            var times: Vector2=TIMES[motion]
            if not landed:
                age=minf(age,times.x)
            elif age>=times.x+times.y and not spent:
                motion="idle"
                pace=1.0
                z_index=0
        var u:=phase()
        if species=="serpent":
            var flip:=intent=="BITE_MOVE" or (motion=="reverse" and landed)
            reverse=move_toward(reverse,1.0 if flip else 0.0,dt*pace*4.7)
            if motion=="slide": orb=orb_start*(1-smoothstep(.0,.29,u))+pow(clampf((u-.29)/.71,0,1),1.82)
            elif motion in ["bite","snap"]: orb=move_toward(orb,0.0,dt*pace*2.8)
            elif intent=="SLIDE_MOVE": orb=move_toward(orb,0.0,dt*4)
        if species=="clam":
            var want:=intent=="CRASH_MOVE"
            if motion=="open": want=true
            if motion=="crash": want=not landed
            opened=move_toward(opened,1.0 if want else 0.0,dt*pace*(2.8 if want else 12.0))
        if species=="stack":
            stack_height=move_toward(stack_height,maxf(0,count-launches),dt*pace*14.0)
        if spent: self_modulate=Color(1,1,1,1.0-smoothstep(1.49,1.96,u))
    queue_redraw()

var support_target: Node2D

func _draw() -> void:
    if species=="tick" and intent=="POLISH_MOVE" and not dead and not masked_intent and is_instance_valid(support_target) and support_target.is_inside_tree():
        var a:=Vector2(0,-84)
        var b:=to_local(support_target.to_global(Vector2(0,-134)))
        var arc:=PackedVector2Array()
        for i in 21:
            var f:=i/20.0
            arc.append(a.lerp(b,f)-Vector2(0,sin(PI*f)*43.0))
        draw_polyline(arc,Color(.13,.08,.06,.74),6,true)
        draw_polyline(arc,Color(1,.85,.32,.91),2.6,true)
        var k:=fposmod(clock*1.4,1.0)
        draw_circle(a.lerp(b,k)-Vector2(0,sin(PI*k)*43.0),4.2,Color.WHITE)
    if art and texture:
        art.draw_frame(self)
        art.n=null
