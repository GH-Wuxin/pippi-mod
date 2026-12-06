extends "res://Pippi/scenes/monsters/series_actor.gd"

# The model owns every move and tap. Only the pose and audio clock run here.
const Rig=preload("res://Pippi/scenes/monsters/ensemble/rattle_rig.gd")
const DUR={
    "opening":Vector2(.39,.34),"roll_red":Vector2(.194,.155),"roll_blue":Vector2(.185,.164),
    "thunder":Vector2(.69,.55),"muffle":Vector2(.69,.61),"unwind":Vector2(.31,.54)}
const SOUNDS=["red","blue","opening","roll_red","roll_blue","thunder","muffle","unwind","knot","strain","raise","swing","fall","scuff"]
var rig=Rig.new()
var audio={}
var bus:=""
var clock:=0.0
var motion:="idle"
var age:=0.0
var speed:=1.0
var ticket:=0
var landed:=false
var dead:=false
var death_age:=0.0
var hit_age:=8.0
var contact_age:=8.0
var contact_kind:=""
var targets:=PackedVector2Array()
var strikes:=PackedVector2Array()
var extra_hits:=0
var previewing:=false
var committed_knot:=false
var remaining:=0
var goal:=0
var next_side:=0
var tangled:=false
var conceal:=false
var knot:=0.0
var knot_age:=8.0
var releasing:=false
var show_lights:=Vector2.ONE
var side_age:=[9.0,9.0]
var tap_serial:=0
var lit_age:=9.0
var strike_no:=0
var tap_queue:Array[int]=[]
var delay:=0.0
var pending_tap:=-1

func _ready():
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    for key in SOUNDS:
        audio[key]=load("res://Pippi/audio/monsters/rattle/"+key+".wav")

func _exit_tree():
    rig.n=null

func setup(name_of_bus:String):
    bus=name_of_bus

func play(key:String,db:float,rate:=1.0):
    if bus.is_empty() or not is_inside_tree():return
    var p:=AudioStreamPlayer.new()
    p.stream=audio[key]
    p.volume_db=db
    p.pitch_scale=rate
    p.bus=bus
    add_child(p)
    p.finished.connect(p.queue_free)
    p.play()

func pattern(left:int,total:int,side:int,locked:bool,masked:bool,extras:=0,preview:=false):
    if dead:return
    previewing=preview
    extra_hits=extras
    if not preview:
        if locked and not committed_knot and not masked:play("knot",-4.1)
        if committed_knot and not locked and total==goal and left<total and not masked:play("strain",-6.0,1.25)
        committed_knot=locked
    if goal>0 and left<remaining:lit_age=-.087
    if locked and not tangled:
        knot_age=0.0
        releasing=false
    if not locked and tangled:
        releasing=true
        knot_age=0.0
    remaining=left
    goal=total
    next_side=side
    tangled=locked
    conceal=masked
    queue_redraw()

func tap(side:int,_locks:bool):
    if dead:return
    # Fast queues can contain several cards in one frame. Keep their order
    # without blocking card resolution or changing which card earned a stud.
    tap_queue.append(side-1)
    if delay<=0.0: start_tap()

func start_tap():
    var i:int=tap_queue.pop_front()
    tap_serial+=1
    side_age[i]=0.0
    delay=.095
    pending_tap=i

func begin_move(kind:String,points:PackedVector2Array,fast:bool)->int:
    if dead or not DUR.has(kind):return -1
    ticket+=1
    motion=kind
    targets=locked(points)
    age=0
    speed=1.54 if fast else 1.0
    landed=false
    if kind=="opening":play("swing",-8.0,1.1)
    if kind=="thunder":play("raise",-5.8,speed)
    if kind=="muffle":play("strain",-5.1,speed)
    if kind=="unwind":play("scuff",-7.2)
    if not kind.begins_with("roll"):strike_no=0
    return ticket

func phase()->float:
    if not DUR.has(motion):return 0.0
    var d:Vector2=DUR[motion]
    return 1.0+clampf((age-d.x)/d.y,0,1) if landed else clampf(age/d.x,0,1)

func winding_up(id:int)->bool:
    return id==ticket and not dead and DUR.has(motion) and not landed and age<DUR[motion].x

func contact(id:int):
    if id!=ticket or dead or landed or not DUR.has(motion):return
    age=DUR[motion].x
    landed=true
    contact_age=0.0
    contact_kind=motion
    strikes=targets
    var gain:float={"thunder":-2.1,"muffle":-6.6,"unwind":-7.0,"opening":-4.0}.get(motion,-4.8)
    play(motion,gain,1.0+.032*strike_no)
    if motion.begins_with("roll"):strike_no+=1

func recovering(id:int)->bool:
    return id==ticket and not dead and landed and DUR.has(motion) and age<DUR[motion].x+DUR[motion].y

func hurt():
    if not dead:hit_age=0

func fall():
    if dead:return
    dead=true
    death_age=0
    ticket+=1
    tap_queue.clear()

func _process(dt:float):
    if dead:
        var old:=death_age
        death_age+=dt
        if old<.42 and death_age>=.42:play("fall",-4.0)
        self_modulate=Color(1,1,1,1-smoothstep(.84,1.10,death_age))
        if death_age>=1.11:set_process(false)
    else:
        clock+=dt
        hit_age+=dt
        contact_age+=dt*speed
        lit_age+=dt
        delay=maxf(0,delay-dt)
        for i in 2:side_age[i]+=dt
        if pending_tap>=0 and side_age[pending_tap]>=.087:
            play("red" if pending_tap==0 else "blue",-6.3,1.0+.022*((tap_serial-1)%4))
            pending_tap=-1
        if delay<=0 and not tap_queue.is_empty():start_tap()
        age=advance_beat(age,dt*speed,DUR.get(motion,Vector2.ONE).x,landed)
        if DUR.has(motion):
            var d:Vector2=DUR[motion]
            if not landed:age=minf(age,d.x)
            elif age>=d.x+d.y:
                motion="idle"
                speed=1.0
        knot_age+=dt*speed
        if tangled:
            knot=smoothstep(.10,.53,knot_age)
        elif releasing:
            knot=1-smoothstep(0,.31,knot_age)
            if knot_age>=.52:releasing=false
        else:knot=0
        for i in 2:
            var wanted:bool=not conceal and goal>0 and (next_side==0 or next_side==i+1)
            show_lights[i]=move_toward(show_lights[i],1.0 if wanted else 0.0,dt*10)
    queue_redraw()

func _draw():
    rig.render(self)
    rig.n=null
