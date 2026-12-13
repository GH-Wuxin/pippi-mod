extends "res://Pippi/scenes/monsters/series_actor.gd"

@export var species:="cherry"
const Art=preload("res://Pippi/scenes/monsters/act2/paint.gd")
const TIMES={
 "run":Vector2(.44,.35),"dive":Vector2(.34,.26),"roll":Vector2(.46,.39),"drop":Vector2(.58,.42),
 "climb":Vector2(.53,.41),"rain":Vector2(.28,.19),"one":Vector2(.32,.21),"ripen":Vector2(.50,.40),
 "lift":Vector2(.57,.44),"accent":Vector2(.35,.24),"boom":Vector2(.50,.41),
 "grow":Vector2(.55,.42),"beat":Vector2(.185,.126),"press":Vector2(.36,.28),"tap":Vector2(.20,.16),
 "solo":Vector2(.31,.20),"release":Vector2(.45,.39),"rise":Vector2(.50,.39),"fade":Vector2(.60,.44),"dig":Vector2(.56,.46)}
const SHEET={"cherry":"fruit","orange":"fruit","roll_grub":"roll","key_x":"keys","key_z":"keys"}
const SOUND={"run":"dash","dive":"dash_hit","roll":"roll","drop":"drop","climb":"climb","rain":"fruit","one":"fruit",
 "ripen":"ripen","lift":"lift","accent":"accent","boom":"boom","grow":"grow","beat":"beat","release":"spring",
 "rise":"rise","fade":"dust","dig":"grave"}
const OUT={"cherry":"burst","orange":"burst","banana":"catch","giant":"drumfall","roll_grub":"scatter","ghost":"paper"}
var art=Art.new()
var texture:Texture2D
var bus:=""
var clock:=0.0
var motion:="idle"
var step:=1
var age:=0.0
var pace:=1.0
var ticket:=0
var landed:=false
var targets:=PackedVector2Array()
var heroes:=PackedVector2Array()
var echo_targets:=PackedVector2Array()
var echo:=""
var echo_age:=9.0
var hit_age:=9.0
var loss_age:=9.0
var spawn_age:=9.0
var death_age:=0.0
var dead:=false
var paired:=false
var alt:=false
var pending:=false
var white:=false
var intent:=""
var other:WeakRef
var marker:=Vector2(0,-98)
var count:=3
var segments:=3.0
var height:=0.0
var raised:=0.0
var solo:=0.0
var started:=false
var offset:=0.0
var last_hurt:=-1.0
var drop_origin:=Vector2.ZERO
var last_link:=Vector2.ZERO
var release_from:=0.0

func _ready():
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    texture=load("res://Pippi/images/monsters/act2/"+str(SHEET.get(species,species))+".png")
    offset={"cherry":.4,"orange":2.1,"banana":1.0,"giant":.3,"roll_grub":1.4,"key_x":2.8,"ghost":.75}.get(species,0.0)

func setup(audio_bus:String):bus=audio_bus

func state(side:bool,together:bool,updated:bool,amount:int,move:String,whitecar:bool,partner):
    if dead:return
    if started and paired and not together and clock>.20:
        loss_age=0
        drop_origin=marker
        if species=="giant":play("stick",-6)
        if species=="cherry":play("snap",-8)
    alt=side
    paired=together
    pending=updated
    count=maxi(3,amount)
    intent=move
    white=whitecar
    other=weakref(partner) if is_instance_valid(partner) else null
    if not started:
        segments=count
        started=true

func link_point()->Vector2:
    if other:
        var obj=other.get_ref()
        if is_instance_valid(obj) and obj.is_inside_tree() and not obj.dead:
            last_link=to_local(obj.to_global(obj.marker))
    return last_link

func play(key:String,db:float,pitch:=1.0):
    if bus.is_empty() or not is_inside_tree():return
    var v:=AudioStreamPlayer.new()
    v.stream=load("res://Pippi/audio/monsters/act2/"+key+".wav")
    v.bus=bus
    v.pitch_scale=pitch
    v.volume_db=db
    v.set_meta("hive_sound",key)
    get_tree().root.add_child(v)
    v.finished.connect(v.queue_free)
    v.play()

func begin_move(kind:String,points:PackedVector2Array,fast:bool)->int:
    if dead:return -1
    var base:=kind.rstrip("0123456789")
    if not TIMES.has(base):return -1
    step=maxi(1,kind.substr(base.length()).to_int())
    motion=base
    targets=locked(points)
    pace=1.55 if fast else 1.0
    age=0
    ticket+=1
    landed=false
    release_from=height
    z_index=3
    if base in ["run","roll","drop","dig","grow","lift","boom","rise","ripen","climb"]:
        play("breath" if species=="ghost" else "rustle",-12,.80 if species=="giant" else 1.0)
    if base in ["press","solo"]:play("up",-13,1.1 if alt else .85)
    if base in ["rain","one"]:play("toss",-13,.96+.04*step)
    return ticket

func phase()->float:
    if not TIMES.has(motion):return 0
    var t:Vector2=TIMES[motion]
    return 1+clampf((age-t.x)/t.y,0,1) if landed else clampf(age/t.x,0,1)

func winding_up(id:int)->bool:
    return ticket==id and not dead and not landed and TIMES.has(motion) and age<TIMES[motion].x

func contact(id:int):
    if ticket!=id or dead or landed or not TIMES.has(motion):return
    landed=true
    age=TIMES[motion].x
    echo=motion
    echo_targets=targets
    echo_age=0
    var k:String=SOUND.get(motion,"key_x" if alt else "key_z")
    var pitch:=1.0
    if motion in ["rain","dive","beat"]:pitch=.93+.047*(step-1)
    if motion=="accent":pitch=[1.0,.91,1.08][mini(2,step-1)]
    if motion=="release" and alt:pitch=1.23
    if motion=="tap":pitch=1.035 if alt else .97
    play(k,-4.1 if motion in ["accent","boom","dig","drop"] else -5.8,pitch)

func recovering(id:int)->bool:
    if ticket!=id or dead or not landed or not TIMES.has(motion):return false
    var t:Vector2=TIMES[motion]
    return age<t.x+t.y

func hurt():
    if dead:return
    art.impulse(species,hit_age)
    hit_age=0
    if clock-last_hurt>.07:
        last_hurt=clock
        var k:String={"giant":"hide","roll_grub":"hide","key_x":"up","key_z":"up","ghost":"page"}.get(species,"squish")
        play(k,-11,1.06 if alt else .95)

func fall():
    if dead:return
    dead=true
    ticket+=1
    death_age=0
    motion="idle"
    echo_age=9
    other=null
    z_index=4
    play(OUT.get(species,"keyfall"),-4.9,1.05 if alt else 1.0)

func republish():
    spawn_age=0
    play("update",-4.7)

func _process(dt:float):
    clock+=dt
    hit_age+=dt
    loss_age+=dt
    spawn_age+=dt
    echo_age+=dt*pace
    if dead:
        death_age+=dt
        modulate.a=1-smoothstep(.73,1.01,death_age)
        if death_age>=1.03:set_process(false)
    else:
        age=advance_beat(age,dt*pace,TIMES.get(motion,Vector2.ONE).x,landed)
        if TIMES.has(motion):
            var t:Vector2=TIMES[motion]
            if not landed:age=minf(age,t.x)
            elif age>=t.x+t.y:
                motion="idle"
                pace=1
                z_index=0
        segments=move_toward(segments,count,dt*pace*4.8)
        var u:=phase()
        if motion=="climb":height=smoothstep(.14,1.12,u)
        elif motion=="roll" or motion=="drop":height=release_from*(1-smoothstep(.12,.81,u))
        if motion=="lift":raised=smoothstep(.1,.96,u)
        elif motion=="accent" and landed:raised=move_toward(raised,0,dt*6*pace)
        solo=move_toward(solo,0.0 if paired else 1.0,dt*3)
    queue_redraw()

func _draw():
    if texture:
        art.draw_frame(self)
        art.n=null

func _exit_tree():art.n=null
