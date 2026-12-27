extends "res://Pippi/scenes/monsters/series_actor.gd"

# Local animation never selects an action. select_row receives the live action
# and a temporary aim flag. A cancelled aim never consumes the yellow cursor.
const Paint=preload("res://Pippi/scenes/monsters/main_menu/menu_paint.gd")
const Plate=preload("res://Pippi/scenes/monsters/stage_plate.gd")
const DISC_AREA:=Rect2(-180,-180,360,360)
var enamel:Plate
var stamp:=Paint.new()
var slabs:Plate
var tab_paint:=Paint.new()
var stamped_count:=-1

func draw_enamel(canvas:Node2D):
    stamp.n=canvas
    stamp.enamel(stamped_count)
    stamp.n=null

const TIMES={"hit1":Vector2(.53,.19),"hit2":Vector2(.32,.22),"hit3":Vector2(.28,.24),
    "exit_hit":Vector2(.72,.54),"edit":Vector2(.68,.44),"options":Vector2(.62,.48),"click":Vector2(.25,.28)}
# Let the encounter's threaded scene request resolve the audio before _ready.
const AUDIO := "res://Pippi/audio/monsters/main_menu/"
const SOUNDS := {
    "welcome":preload(AUDIO+"welcome.wav"),
    "seeya":preload(AUDIO+"seeya.wav"),
    "slide":preload(AUDIO+"slide.wav"),
    "hover":preload(AUDIO+"hover.wav"),
    "select":preload(AUDIO+"select.wav"),
    "close":preload(AUDIO+"close.wav"),
    "tick":preload(AUDIO+"tick.wav"),
    "clap":preload(AUDIO+"clap.wav"),
    "finish":preload(AUDIO+"finish.wav"),
    "on":preload(AUDIO+"on.wav"),
    "off":preload(AUDIO+"off.wav"),
    "tap":preload(AUDIO+"tap.wav"),
    "play":preload(AUDIO+"play.wav"),
    "edit":preload(AUDIO+"edit.wav"),
}
var art=Paint.new()
var bus:=""
var clock:=0.0
var beat:=0.0
var bpm:=120.0
var energy:=0.0
var last_peak:=0.0
var pulse_age:=1.0
var opening:=false
var waiting:=false
var intro:=0.0
var greeted:=false
var fast_intro:=false
var filled:=0
var row:=-1
var aiming:=false
var available:=false
var white:=false
var hovered:=-1.0
var lit:=[0.0,0.0,0.0,0.0]
var pointer:=0.0
var pointer_y:=-1.0
var click_age:=9.0
var click_row:=0
var hurt_age:=9.0
var dead:=false
var death_age:=0.0
var ticket:=0
var motion:="idle"
var age:=0.0
var speed:=1.0
var landed:=false
var targets:=PackedVector2Array()
var echo:=""
var echo_age:=9.0
var echo_targets:=PackedVector2Array()
var ordered:=false
var voice_started:=false
var cue_index:=-1
var cue_age:=9.0
var idle_paint_age:=0.0

func _ready():
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    enamel=Plate.new(DISC_AREA,draw_enamel)
    enamel.hide()
    add_child(enamel)

func setup(audio_bus:String):
    bus=audio_bus

func sound(k:String,db:float,pitch:=1.0):
    if bus.is_empty() or not is_inside_tree():return
    var v:=AudioStreamPlayer.new()
    v.stream=SOUNDS[k]
    v.volume_db=db
    v.pitch_scale=pitch
    v.bus=bus
    v.set_meta("menu_sound",k)
    # A lethal card may confirm a selection and remove its target in the
    # same frame. Keep one-shots alive until they finish on the same bus.
    get_tree().root.add_child(v)
    v.finished.connect(v.queue_free)
    v.play()

func enter_menu(delay:=0.0,fast:=false):
    if opening or dead:return
    waiting=false
    opening=true
    intro=-delay
    fast_intro=fast

func select_row(current:int,preview:bool,can_shift:bool,whitecar:bool,before_combat:=false,progress:=0):
    if dead:return
    # A live room draws several frames before BeforeCombatStart. Keep the
    # cookie closed there. A standalone bestiary pose stays fully open.
    waiting=before_combat and not opening
    if preview and not aiming and current>=0:sound("hover",-9.5)
    filled=progress
    row=current
    aiming=preview
    available=can_shift
    white=whitecar
    if pointer_y<0 and row>=0:pointer_y=row

func visible_row()->int:
    if dead:return 3
    if row<0:return -1
    return (row+1)%3 if aiming else row

func commit_row():
    if dead:return
    click_age=0
    click_row=row
    if row>=0:sound("select",-6.7)

func set_bpm(value:float):
    bpm=clampf(value if value>0 else 120.0,60.0,300.0)

func hurt():
    if not dead:hurt_age=0

func fall(instant:=false):
    if dead:return
    dead=true
    ticket+=1
    death_age=0
    aiming=false
    available=false
    motion="idle"
    echo_age=9
    if instant:goodbye()
    else:sound("hover",-6.0)

func goodbye():
    if voice_started:return
    voice_started=true
    sound("close",-5.4)
    sound("seeya",-2.1)

func begin_move(kind:String,points:PackedVector2Array,fast:bool)->int:
    if dead or not TIMES.has(kind):return -1
    ticket+=1
    motion=kind
    targets=locked(points)
    age=0
    speed=1.55 if fast else 1.0
    landed=false
    available=false
    if kind=="exit_hit" and beat_no==1:sound("slide",-5.5,.83)
    if kind=="hit1":sound("play",-10.2)
    if kind=="edit":sound("edit",-9.7)
    if kind=="options":sound("off",-10)
    if kind=="click":sound("hover",-11)
    return ticket

func phase()->float:
    if not TIMES.has(motion):return 0.0
    var t:Vector2=TIMES[motion]
    return 1.0+clampf((age-t.x)/t.y,0,1) if landed else clampf(age/t.x,0,1)

func winding_up(id:int)->bool:
    return id==ticket and not dead and TIMES.has(motion) and not landed and age<TIMES[motion].x

func contact(id:int):
    if id!=ticket or dead or landed or not TIMES.has(motion):return
    age=TIMES[motion].x
    landed=true
    echo_age=0
    echo=motion
    echo_targets=targets
    match motion:
        "exit_hit":
            sound("close",-5.2,.88)
            sound("finish",-2.0,1.03 if beat_no>1 else .85)
        "hit1":sound("tick",-3.6)
        "hit2":
            sound("tick",-4.1,1.055)
            sound("clap",-6.9)
        "hit3":
            sound("tick",-4.3,1.11)
            sound("finish",-6.5)
        "edit":sound("clap",-4.2,.90)
        "options":sound("on",-5.0)
        "click":sound("tap",-5.7,1.12)

func recovering(id:int)->bool:
    return id==ticket and not dead and landed and TIMES.has(motion) and age<TIMES[motion].x+TIMES[motion].y

func _process(dt:float):
    clock+=dt
    beat=fmod(beat+dt*bpm/60.0,1.0)
    # The character's beatmap audio and the menu share the SFX bus.
    # Follow audible transients on top of the steady player BPM pulse.
    pulse_age+=dt
    if not bus.is_empty():
        var idx:=AudioServer.get_bus_index(bus)
        if idx>=0:
            var peak:=db_to_linear(maxf(AudioServer.get_bus_peak_volume_left_db(idx,0),AudioServer.get_bus_peak_volume_right_db(idx,0)))
            if peak>.075 and peak>last_peak*1.55 and pulse_age>.16:pulse_age=0
            last_peak=peak
    energy=exp(-pulse_age*7.0)
    if opening:
        intro+=dt*(2.0 if fast_intro and greeted else 1.0)
        if intro>=0 and not greeted and not dead:
            greeted=true
            sound("welcome",-2.8)
        if intro>=.51 and not ordered and not dead:
            ordered=true
            sound("slide",-10.4)
    hurt_age+=dt
    click_age+=dt
    echo_age+=dt*speed
    if dead:
        var prev:=death_age
        death_age+=dt
        if prev<.42 and death_age>=.42:goodbye()
        if death_age>3.08:set_process(false)
    elif TIMES.has(motion):
        var t:Vector2=TIMES[motion]
        age=advance_beat(age,dt*speed,TIMES.get(motion,Vector2.ONE).x,landed)
        if not landed:age=minf(age,t.x)
        elif age>=t.x+t.y:
            motion="idle"
            speed=1
    var choice:=visible_row()
    for i in 4:lit[i]=move_toward(lit[i],1.0 if choice==i else 0.0,dt*7.2)
    var want:=((available and row>=0 and motion=="idle") or (dead and death_age<.58))
    pointer=move_toward(pointer,1.0 if want else 0.0,dt*9)
    if choice>=0:pointer_y=lerpf(pointer_y,float(choice),1-exp(-dt*22))
    # Bake the enamel at either end of the shutter travel. Its transform,
    # beat, click and hurt response are evaluated on the foreground canvas.
    if not dead and art.shutter in [0.,1.] and (stamp.shutter!=art.shutter or stamped_count!=filled):
        stamp.shutter=art.shutter
        stamped_count=filled
        enamel.refresh()
    # Use the opening delay to paint both stable switch states once.
    # The marked row, cursor, press and opening/closing animation stay live.
    if not dead and not waiting and art.shutter in [0.,1.] and (not opening or intro>=.15):
        if slabs==null:
            tab_paint.shutter=art.shutter
            slabs=Plate.new(Rect2(Vector2.ZERO,Paint.CELL*Vector2(2,4)),tab_paint.slab_sheet)
            slabs.hide()
            add_child(slabs)
        elif tab_paint.shutter!=art.shutter:
            tab_paint.shutter=art.shutter
            slabs.refresh()
    # Beat timing, hover, intent and contacts are evaluated at engine rate.
    # A settled disc only floats by three pixels. Retain its previous canvas
    # between samples, but repaint every transition and the start of a beat.
    idle_paint_age+=dt
    if motion=="idle" and not dead and intro>1.35 and click_age>.26 and hurt_age>.32 and echo_age>.65 and beat>.13 and pulse_age>.13:
        if absf(pointer-float(want))<.001 and absf(pointer_y-choice)<.01 and idle_paint_age<1./30.:
            return
    idle_paint_age=fmod(idle_paint_age,1./30.)
    queue_redraw()

func _exit_tree():
    art.n=null

func _draw():
    art.render(self)
    art.n=null
