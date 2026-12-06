extends "res://Pippi/scenes/monsters/series_actor.gd"

# One ticket per native hit. Only the combat model can commit contact.
const Paint=preload("res://Pippi/scenes/monsters/hive_elites/paint.gd")
const TIMES={
    "catch":Vector2(.43,.26),"graze":Vector2(.275,.20),
    "swallow":Vector2(.415,.36),"pounce":Vector2(.51,.46),
    "toss":Vector2(.50,.57),"point":Vector2(.54,.36),
    "stream":Vector2(.62,.44),"finale":Vector2(.70,.51)}
# Only the first note has an approach and only the last returns home.
# Successive taps are 180 BPM sixteenths, rising to 225 BPM in Finale.
const STREAM_GAP:=5.0/60.0
const FINALE_GAP:=4.0/60.0
const ROOT="res://Pippi/"
@export var species:="plate"
var art=Paint.new()
var texture:Texture2D
var bus:=""
var plate:WeakRef
var clock:=0.0
var motion:="idle"
var step:=1
var hits:=1
var carry:=0.0
var contact_frame:=-1
var last_note:=0
var since_note:=0.0
var waited:=0.0
var ticket:=0
var landed:=false
var age:=0.0
var pace:=1.0
var targets:=PackedVector2Array()
var marker:=Vector2(0,-115)
var mouth:=Vector2(0,-126)
var progress:=0
var limit:=3
var white:=false
var ready_state:=false
var old_combo:=0
var lit_age:=9.0
var break_age:=9.0
var miss_age:=9.0
var toss_age:=9.0
var toss_origin:=Vector2.ZERO
var throwing:=false
var attached:=false
var toss_pace:=1.0
var hit_age:=9.0
var death_age:=0.0
var dead:=false
var echo:=""
var echo_age:=9.0
var echo_step:=1
var echo_targets:=PackedVector2Array()
var fed:=0.0

func _ready():
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    texture=load(ROOT+"images/monsters/hive_elites/"+("cursor" if species=="cursor" else "plate")+".png")

func setup(name_of_bus:String):bus=name_of_bus

func play(key:String,db:float,pitch:=1.0):
    if bus.is_empty() or not is_inside_tree():return
    var voice:=AudioStreamPlayer.new()
    voice.stream=load(ROOT+"audio/monsters/hive_elites/"+key+".wav")
    voice.bus=bus
    voice.volume_db=db
    voice.pitch_scale=pitch
    get_tree().root.add_child(voice)
    voice.finished.connect(voice.queue_free)
    voice.play()

func status(value:int,maximum:int,hard:bool):
    if dead:return
    limit=maximum
    white=hard
    if species=="cursor" and ready_state and progress!=value:
        old_combo=progress
        if value==0:
            break_age=0
            play("break",-3.3)
        else:
            lit_age=0
            play("light",-9.3,.96+.054*value)
    progress=value
    ready_state=true

func attach(other:Node2D,tossed:bool):
    if attached:return
    attached=true
    plate=weakref(other)
    z_index=5
    if tossed:
        toss_origin=to_local(other.to_global(other.get("toss_origin")))
        toss_pace=other.get("toss_pace")
        toss_age=other.get("toss_age")
        other.set("throwing",false)

func miss():
    miss_age=0
    play("miss",-6.3)

func begin_move(key:String,points:PackedVector2Array,fast:bool)->int:
    var base:=key.rstrip("0123456789")
    if dead or not TIMES.has(base):return -1
    var next_step:=maxi(1,key.substr(base.length()).to_int())
    var continuing:=species=="cursor" and motion==base and landed and next_step==step+1
    ticket+=1
    motion=base
    step=next_step
    if not continuing:
        hits=(2+progress if base=="finale" else (4 if white else 3) if base=="stream" else 1)
        carry=0
        last_note=0
        since_note=0
        targets=points if species=="cursor" else locked(points)
    elif targets.size()!=points.size():
        targets=points if species=="cursor" else locked(points)
    waited=since_note
    # Keep destinations fixed while the victim flinches. A frame crossing
    # a beat carries only its fractional remainder to the next interval.
    pace=1.55 if fast else 1.0
    age=carry if species=="cursor" and step>1 else 0.0
    carry=0
    landed=false
    z_index=3
    if base in ["catch","toss","pounce"]:play("scrape",-14,.89+.06*step)
    if species=="cursor" and step==1:play("seek",-12,1.04 if base=="stream" else .90)
    return ticket

func gap()->float:
    return FINALE_GAP if motion=="finale" else STREAM_GAP

func times()->Vector2:
    var t:Vector2=TIMES.get(motion,Vector2.ONE)
    if species=="cursor" and step>1:t.x=gap()
    return t

# One continuous visual clock, measured from the first actual hit. Never
# show an unconfirmed impact while a damage reaction is still resolving.
func cursor_time()->float:
    if last_note==0:return minf(0,age-times().x)
    var elapsed:=since_note
    if last_note<hits:elapsed=0.0 if landed else minf(since_note-waited,gap()*.98)
    return (last_note-1)*gap()+elapsed

# A reaction can pause damage or end the attack before the planned last hit.
# Stay at the last confirmed centre until combat asks for another note.
func end_run():
    if dead or motion not in ["stream","finale"] or last_note>=hits:return
    if last_note==0:
        motion="idle"
        z_index=0
        return
    step=last_note
    hits=last_note
    landed=true
    age=times().x
    since_note=0

func phase()->float:
    if motion=="idle":return 0
    var t:=times()
    return 1+clampf((age-t.x)/t.y,0,1) if landed else clampf(age/t.x,0,1)

func winding_up(id:int)->bool:return id==ticket and motion!="idle" and not landed and age<times().x
func recovering(id:int)->bool:
    if species=="cursor" and step<hits:return false
    return id==ticket and motion!="idle" and landed and age<times().x+times().y

func contact(id:int):
    if dead or id!=ticket or landed or motion=="idle":return
    landed=true
    age=times().x
    echo=motion
    echo_age=0
    echo_targets=targets
    echo_step=step
    if species=="cursor":
        last_note=step
        since_note=0
        contact_frame=Engine.get_process_frames()
    match motion:
        "toss":
            throwing=progress!=1
            toss_age=0
            toss_pace=pace
            toss_origin=mouth
            play("toss",-4.7)
        "swallow":play("gulp",-4.0)
        "pounce":play("pounce",-4.7,[.95,1.04,.91,1.10][mini(step-1,3)])
        "stream":play("stream",-4.5 if step in [1,hits] else -5.8,.97+.026*(step-1))
        "finale":play("finish",-3.2) if step>=hits-1 else play("finale",-4.6 if step==1 else -6.0,.97+.019*step)
        _:play(motion,-4.7)

# Keep the engine's individual values, colours, timing and cleanup. The six
# default number trajectories would otherwise overlap the fourth circle.
func spread_hit(effect:Node2D,blocked:bool):
    if species!="cursor":
        super.spread_hit(effect,blocked)
        return
    if dead or hits<2 or last_note<1:return
    var slot:=last_note-(hits+1)*.5
    var offset:=Vector2(slot*90,slot*slot*4-131)
    if blocked:
        # The native block tween reads its start position on entering the tree.
        effect.position+=offset-Vector2(0,50)
    effect.ready.connect(place_label.bind(effect,blocked,offset,last_note==hits),CONNECT_ONE_SHOT)

func place_label(effect:Node2D,blocked:bool,offset:Vector2,last:bool):
    var label:=effect.get_node_or_null("Label") as Control
    if not label:return
    var rise:=effect.create_tween().set_parallel()
    if blocked:
        label.scale*=.68
    else:
        effect.set_process(false)
        effect.position+=offset
        label.scale*=.52 if last else .46
        rise.tween_property(effect,"position:y",effect.position.y-57,.52).set_trans(Tween.TRANS_QUART).set_ease(Tween.EASE_OUT)
    rise.tween_property(label,"self_modulate:a",0,.33).set_delay(.61 if last else .48)

func hurt():
    if dead:return
    if hit_age>.07:play({"plate":"ceramic","cursor":"flicker","cherry":"pluck"}[species],-10.5)
    hit_age=0

func fall():
    if dead:return
    dead=true
    ticket+=1
    death_age=0
    motion="idle"
    echo_age=9
    z_index=4
    play({"plate":"shatter","cursor":"vanish","cherry":"pick"}[species],-4.2)

func _process(dt:float):
    clock+=dt
    hit_age+=dt
    lit_age+=dt
    break_age+=dt
    miss_age+=dt
    toss_age+=dt*toss_pace
    echo_age+=dt*pace
    fed=move_toward(fed,1.0 if progress==2 and species=="plate" else 0.0,dt*5.5*pace)
    if dead:
        death_age+=dt
        modulate.a=1-smoothstep(.62,.90,death_age)
        if death_age>.93:set_process(false)
    elif motion!="idle":
        var t:=times()
        if species=="cursor":age+=dt*pace
        else:age=advance_beat(age,dt*pace,t.x,landed)
        if species=="cursor" and last_note>0 and Engine.get_process_frames()!=contact_frame:
            since_note+=dt*pace
        if not landed:
            if species=="cursor" and age>=t.x-.000001:
                carry=clampf(age-t.x,0,minf(dt*pace,gap()))
                age=t.x
            else:age=minf(age,t.x)
        elif age>=t.x+t.y and not (species=="cursor" and step<hits):
            motion="idle"
            pace=1
            z_index=0
    queue_redraw()

func _draw():
    if texture:
        art.render(self)
        art.n=null
func _exit_tree():art.n=null
