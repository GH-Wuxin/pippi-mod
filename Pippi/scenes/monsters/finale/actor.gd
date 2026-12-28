extends "res://Pippi/scenes/monsters/series_actor.gd"
signal stage_event(key:String,beat:int)

const Painter=preload("res://Pippi/scenes/monsters/finale/paint.gd")
const AuthoredDefeat=preload("res://Pippi/scenes/monsters/finale/defeats/authored_defeat.gd")
const PATH="res://Pippi/"
const TIMES={
    "drop":Vector2(.38,.31),"jack":Vector2(.43,.32),"hold":Vector2(.47,.39),
    "lift":Vector2(.56,.41),"loose":Vector2(.26,.24),"tail":Vector2(.36,.28),
    "early":Vector2(.27,.29),"late":Vector2(.69,.48),"tune":Vector2(.57,.38),
    "key":Vector2(.34,.28),"faster":Vector2(.38,.35),
    "stomp":Vector2(.47,.36),"cheer":Vector2(.46,.37),"shout":Vector2(.66,.49),
    "bow":Vector2(.41,.52),"rally":Vector2(.51,.39),
    "point":Vector2(.36,.34),"dance":Vector2(.48,.42),"pose":Vector2(.61,.52),
    "freeze":Vector2(.24,.51),"spin":Vector2(.52,.38),
    "don":Vector2(.47,.37),"rim":Vector2(.52,.40),"cut":Vector2(.58,.46),
    "gem":Vector2(.64,.44),"perfect":Vector2(.29,.58),"facet":Vector2(.70,.50),
    "pair":Vector2(.52,.43),"roll":Vector2(.55,.45),"balloon":Vector2(.63,.42),
    "crush":Vector2(.79,.55),"vent":Vector2(.35,.48),"bass":Vector2(.61,.46),"jab":Vector2(.33,.27)}
const AUX=["hold","tune","faster","bow","rally","freeze","spin","cut","perfect","balloon","vent"]
@export var species:="short"
# A scene can opt into threaded loading of its own rigs without putting
# those assets on every monster that shares this script.
@export var live_script:GDScript
@export var defeat_script:GDScript
var art=Painter.new()
var sheet:Texture2D
var bus:=""
var motion:="idle"
var intent:=""
var values:=PackedInt32Array()
var white:=false
var masked:=false
var ticket:=0
var landed:=false
var dead:=false
var clock:=0.0
var age:=0.0
var pace:=1.0
var since:=9.0
var hurt_age:=9.0
var death_age:=0.0
var cue_age:=9.0
var signal_kind:=""
var targets:=PackedVector2Array()
var echoes:Array=[]
var swing:=0.0
var swing_goal:=0.0
var gear:=0.0
var charge:=0.0
var y_phase:=0.0
var last_colour:=0
var authored_defeat:Node2D
var live_body:Node2D
var live_shadow:Node2D

func _connect_live_body():
    var group:= "fourkeys" if species.begins_with("guard") else "notes" if species in ["short","long"] else species
    if group not in ["fourkeys","notes","mage","ryuta","taiko","agent"]:return
    var script:=live_script
    if script==null:script=load(PATH+"scenes/monsters/finale/live_rebuild/"+group+"/adapter.gd") as GDScript
    if script==null or not script.can_instantiate():
        push_error("Pippi battle rig unavailable: "+species)
        return
    live_body=script.new() as Node2D
    live_body.name="LiveBattleRig"
    live_body.show_behind_parent=true
    if species!="taiko":
        live_shadow=Node2D.new()
        live_shadow.name="LiveBattleShadow"
        live_shadow.show_behind_parent=true
        live_shadow.draw.connect(_draw_live_shadow)
        add_child(live_shadow)
    add_child(live_body)
    live_body.call("setup",species)
    _sample_live_body()

func _draw_live_shadow():
    var width:=164.0 if species=="taiko" else 105.0 if species in ["mage","ryuta","agent"] else 68.0
    live_shadow.draw_set_transform(Vector2(0,1),0.0,Vector2(width,10.0))
    live_shadow.draw_circle(Vector2.ZERO,1.0,Color(0,0,0,.33),true,-1.0,true)
    live_shadow.draw_set_transform(Vector2.ZERO)

func _sample_live_body():
    if live_body==null or dead:return
    if live_body.has_method("set_battle_context"):
        live_body.call("set_battle_context",beat_no,beat_count,intent,values,masked)
    live_body.call("sample",clock+y_phase,motion,phase(),hurt_age,white)

func _ready():
    if species=="taiko":add_to_group("pippi_taikonator")
    texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    var key:="notes" if species in ["short","long","mage"] else "guard" if species.begins_with("guard") else species
    sheet=load(PATH+"images/monsters/finale/"+key+".png")
    y_phase=fmod(absf(global_position.x)*.013,TAU)
    authored_defeat=AuthoredDefeat.for_species(species,defeat_script)
    if authored_defeat!=null:
        add_child(authored_defeat)
    _connect_live_body()
func _exit_tree():art.n=null
func setup(audio_bus:String):bus=audio_bus
func val(index:int)->int:return values[index] if index<values.size() else 0
func status(move:String,data:PackedInt32Array,hard:bool,hidden:bool):
    intent=move
    values=data
    white=hard
    masked=hidden
    if species=="mage" and move!="":
        swing_goal=-1 if move.begins_with("EARLY") else 1 if move.begins_with("LATE_") or move=="LATE_MOVE" else 0
    queue_redraw()
func sound(key:String,db:=0.0,pitch:=1.0):
    if bus.is_empty() or not is_inside_tree():return
    var player:=AudioStreamPlayer.new()
    player.stream=load(PATH+"audio/monsters/finale/"+key+".wav")
    player.bus=bus
    player.pitch_scale=pitch
    player.volume_db=db
    get_tree().root.add_child(player)
    player.finished.connect(player.queue_free)
    player.play()
func cue(key:String):
    if dead:return
    signal_kind=key
    cue_age=0
    if not masked:stage_event.emit(key,0)
    sound(key,-5.0 if key in ["tick","rubber"] else -2.0,1+.038*mini(val(1),7) if key in ["tick","rubber","gem"] else 1.0)
func begin_move(key:String,points:PackedVector2Array,fast:bool)->int:
    if dead or not TIMES.has(key):return -1
    ticket+=1
    motion=key
    if beat_no>1 and key=="facet":spacing=.22
    targets=locked(points)
    pace=1.55 if fast else 1
    age=0
    landed=false
    z_index=3
    if beat_no==1:
        since=9
        if TIMES[key].x>.4:sound("wind",-10.0,1.21 if species in ["chirou","agent"] else .85)
    _sample_live_body()
    return ticket
func phase()->float:
    if motion=="idle":return 0
    var t:Vector2=TIMES[motion]
    return 1+clampf((age-t.x)/t.y,0,1) if landed else clampf(age/t.x,0,1)
func winding_up(id:int)->bool:return id==ticket and motion!="idle" and not landed and age<TIMES[motion].x
func recovering(id:int)->bool:return id==ticket and motion!="idle" and landed
func contact(id:int):
    if dead or landed or id!=ticket or motion=="idle":return
    landed=true
    age=TIMES[motion].x
    since=0
    _sample_live_body()
    # The next roll windup can begin in this same frame.
    stage_event.emit(motion,beat_no)
    var final_hit:=beat_no==beat_count
    var pitch:=1.0
    if beat_count>1:pitch=[1.0,1.05946,1.18921,1.33484,1.49831,1.5874,1.7818,2.0][mini(7,beat_no-1)] if motion=="gem" else .97+.021*((beat_no-1)%4)
    sound(motion,-1.2 if final_hit else -3.0,pitch)
    if final_hit and beat_count>=3:sound("accent",-5.0,.94 if species=="taiko" else 1.08)
    if motion not in AUX:
        for q in targets:echoes.append([art.destination(self,q),0.0,art.colour(self),final_hit])
func hurt():
    if dead:return
    if hurt_age>.085:sound("hurt",-9,1.23 if species in ["chirou","short"] else .94)
    hurt_age=0
func fall():
    if dead:return
    dead=true
    # An interrupted attack must release its foreground layer before any exit pose.
    z_index=0
    stage_event.emit("fall",0)
    if live_body!=null:live_body.hide()
    if live_shadow!=null:live_shadow.hide()
    ticket+=1
    motion="idle"
    landed=false
    death_age=0
    sound("exit_"+("guard" if species.begins_with("guard") else species),-1.5)
    if authored_defeat!=null:
        echoes.clear()
        authored_defeat.begin(clock+y_phase)
        queue_redraw()
var idle_age:=0.0
func _process(dt:float):
    if dead and authored_defeat!=null:
        death_age+=dt
        if authored_defeat.sample(death_age):set_process(false)
        return
    clock+=dt
    hurt_age+=dt
    cue_age+=dt
    since+=dt*pace
    swing=move_toward(swing,swing_goal,dt*5)
    gear=move_toward(gear,val(2) if species=="taiko" else val(4),dt*3)
    var armed:=val(0)>0 if species in ["long","ryuta","agent","chirou","taiko"] else false
    charge=move_toward(charge,1 if armed else 0,dt*5.7)
    for e in echoes:e[1]+=dt*pace
    while not echoes.is_empty() and echoes[0][1]>.33:echoes.pop_front()
    if dead:
        death_age+=dt
        modulate.a=1-smoothstep(.45,.82,death_age)
        if death_age>.89:set_process(false)
    elif motion!="idle":
        var t:Vector2=TIMES[motion]
        age=advance_beat(age,dt*pace,t.x,landed)
        if not landed:age=minf(age,t.x)
        elif age>=t.x+t.y:
            motion="idle"
            beat_no=1
            beat_count=1
            z_index=0
            pace=1
    if species=="taiko":
        # The finale timeline keeps advancing even when the pose is at rest.
        idle_age+=dt
        if not dead and motion=="idle" and hurt_age>.55 and since>.65 and echoes.is_empty() and cue_age>.5 and idle_age<1./30.:
            return
        idle_age=fmod(idle_age,1./30.)
    _sample_live_body()
    queue_redraw()
func _draw():
    if sheet and not (dead and authored_defeat!=null):
        art.overlays_only=live_body!=null and not dead
        art.render(self)
        art.n=null
