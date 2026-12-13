@tool
extends Skeleton2D
## Pure animation: consume the game's move id, phase and hit ordinal.
## Lengths are actor pixels. Keep the repo combat callbacks unmodified.
const ARM1 := 52.0
const ARM2 := 46.0
const LEG1 := 57.0
const LEG2 := 54.0
const NAMES := ["D","F","J","K"]
const IDLE_PERIOD:=5.25
const IDLE_CLIPS:=["idle_d","idle_f","idle_j","idle_k"]
const POSE_PROPS:=["pelvis","lean","neck","cap","face","wl","wr","al","ar","gl","gr","heel_l","heel_r","eyes"]
const PLANTED := [Vector2(-88,0),Vector2(91,0)]
@export_range(0,3,1) var lane:int=2
@export_enum("手调骨骼", "播放控制器轨道", "预览动作") var editor_mode:int=1
@export var clip_in_editor:String="idle"
@export_range(0.,2.,.005) var phase_in_editor:float=0.
@export var show_gizmo:bool=false
var bones:Dictionary={}
var arts:Array[Sprite2D]=[]
var cap_for:int=-1
var play_name:String=""
var controls:Node
var ap:AnimationPlayer
var anchors:=PackedVector2Array()
var lever_results:Array=[]
var last_identity:Array=[]
var initialized:=false

func _ready()->void:
    initialize()
    if not Engine.is_editor_hint():sample("idle",0.0,1,lane)

func initialize()->void:
    if initialized:return
    _scan(self)
    arts.sort_custom(func(a:Sprite2D,b:Sprite2D)->bool:return a.z_index<b.z_index)
    controls=get_node("Controls")
    ap=get_node("AnimationPlayer")
    initialized=true

func _scan(n:Node)->void:
    if n is Bone2D:bones[n.name]=n
    if n is Sprite2D:arts.append(n)
    for a in n.get_children():_scan(a)

func _process(_dt:float)->void:
    if Engine.is_editor_hint() and editor_mode==2:
        sample(clip_in_editor,phase_in_editor,1,lane)
    elif Engine.is_editor_hint() and editor_mode==1:apply_controls()
    elif Engine.is_editor_hint() and show_gizmo:queue_redraw()

func pos(id:String)->Vector2:
    var n:Bone2D=bones[id]
    return to_local(n.global_position)

func _orient(id:String,deg:float)->void:
    var n:Bone2D=bones[id]
    n.global_rotation=global_rotation+deg_to_rad(deg)

static func orient_down(v:Vector2)->float:return rad_to_deg(atan2(-v.x,v.y))

static func solve2(origin:Vector2,target:Vector2,len1:float,len2:float,flank:float)->Array:
    var dv:=target-origin
    var dist:=clampf(dv.length(),absf(len1-len2)+.01,len1+len2-.02)
    var u:=dv.normalized() if dv.length()>.0001 else Vector2.DOWN
    var along:=(dist*dist+len1*len1-len2*len2)/(2.0*dist)
    var away:=sqrt(maxf(0.0,len1*len1-along*along))
    var elbow:=origin+u*along+flank*Vector2(-u.y,u.x)*away
    return [elbow,origin+u*dist]

func original_clip(move:String,u:float,beat:int,idx:int)->String:
    var clip:=move
    if move=="key" and idx%2==1:clip="key_b"
    if move=="jack" and beat>1:
        if u<1:clip="jack_lr" if beat%2==0 else "jack_rl"
        else:clip="jack_b" if beat%2==0 else "jack"
    return clip if ap.has_animation(clip) else "idle"

func seek_clip(clip:String,sec:float)->void:
    if play_name!=clip:
        ap.play(clip)
        ap.pause()
        play_name=clip
    ap.seek(sec,true)

func sample(move:String,u:float,beat:int,idx:int)->void:
    initialize()
    lane=clampi(idx,0,3)
    var clip:=original_clip(move,u,beat,lane)
    seek_clip(clip,clampf(u,0.0,2.0))
    apply_controls()
    last_identity=[move,u,beat,idx,clip]

## Use from a clocked scene; the stateless sample() still reproduces original motion.
## The blend and its derivative start at zero. Original clips own the contact.
func sample_clocked(move:String,u:float,beat:int,idx:int,clock:float)->void:
    initialize()
    lane=clampi(idx,0,3)
    var t:=fposmod(clock,IDLE_PERIOD)
    var idle_name:String=IDLE_CLIPS[lane]
    if move=="idle":
        seek_clip(idle_name,t)
        _balance(clock, 1.0)
        apply_controls()
        last_identity=[move,u,beat,idx,idle_name]
        return
    var clip:=original_clip(move,u,beat,lane)
    var phase:=clampf(u,0.,2.)
    var idle_fraction:=1.-smoothstep(0.,.38,phase) if beat==1 and phase<.38 else smoothstep(1.71,2.,phase)
    seek_clip(clip,phase)
    if idle_fraction>0.:
        var action:Array=[]
        for field in POSE_PROPS:action.append(controls.get(field))
        seek_clip(idle_name,t)
        for i in POSE_PROPS.size():
            var key:String=POSE_PROPS[i]
            var v:Variant=action[i]
            if v is Vector2:controls.set(key,v.lerp(controls.get(key),idle_fraction))
            else:controls.set(key,lerpf(float(v),float(controls.get(key)),idle_fraction))
    _balance(clock, idle_fraction)
    _suspension(move, phase, beat)
    apply_controls()
    last_identity=[move,u,beat,idx,clip,idle_fraction]

# Each key has its own escapement. The head coasts through the pauses in
# the authored glances, the wrists follow the body, and the toes stay pinned.
func _balance(clock: float, weight: float) -> void:
    if weight <= 0.0: return
    var t: float = clock * [3.7, 2.86, 3.14, 4.28][lane]
    var rock := sin(t * .53 + lane) * weight
    var lift := sin(t) * weight
    var carry := sin(t - .65) * weight
    var scan := sin(t * .85 - 1.0) * weight
    controls.pelvis += Vector2(3.6 * rock, 3.4 * lift)
    controls.lean += 1.9 * rock
    controls.neck += 4.7 * carry + 1.3 * sin(2*t - .75) * weight
    controls.cap += 3.0 * scan - 1.4 * rock
    controls.face -= 1.7 * sin(t - .98) * weight
    controls.wl += Vector2(1.9 * rock, 4.6 * carry - 2.7 * scan)
    controls.wr += Vector2(1.2 * rock, 3.8 * carry + 3.1 * scan)
    controls.al += 3.0 * scan
    controls.ar -= 2.8 * scan
    controls.gl = clampf(controls.gl + .08 * carry, 0, 1)
    controls.gr = clampf(controls.gr - .09 * scan, 0, 1)

func _suspension(move: String, phase: float, beat: int) -> void:
    var left := beat % 2 == 1 if move == "jack" else lane % 2 == 0
    var handed := -1.0 if left else 1.0
    var up := -1.0 if move in ["lift","faster"] else 1.0
    var tension := smoothstep(.25, .76, phase) * (1.0 - smoothstep(.76, 1, phase))
    if beat > 1:
        tension *= .32
    controls.pelvis.y += up * tension * 4.6
    controls.lean += handed * tension * 2.0
    controls.neck += up * tension * 3.2
    controls.wl.y -= tension * (5.0 - handed * 2.5)
    controls.wr.y -= tension * (5.0 + handed * 2.5)
    if phase <= 1.0: return
    # A held key stays loaded. Single and release strokes ring out quickly.
    var s := phase - 1.0
    var spring := sin(s * 15.0) * exp(-4.6 * s) * (1.0 - smoothstep(.72, 1, s))
    var cap := sin(s * 12.5) * exp(-3.9 * s) * (1.0 - smoothstep(.72, 1, s))
    var settle := up * spring * (.45 if move == "hold" else 1.0)
    controls.neck -= 10 * settle
    controls.pelvis.y += 4.0 * settle
    controls.cap += 5.0 * handed * cap
    controls.face += 2.5 * cap
    controls.wl.y += settle * 5.0
    controls.wr.y += cap * up * 5.0
    controls.eyes -= .11 * spring


func apply_controls()->void:
    var c:Node=controls
    var p:Bone2D=bones["Pelvis"]
    p.position=c.pelvis
    var chest:Bone2D=bones["Chest"]
    chest.rotation=deg_to_rad(c.lean)
    var top:Bone2D=bones["NeckTop"]
    top.position.y=-c.neck
    var rod:Bone2D=bones["NeckRod"]
    rod.scale.y=(c.neck+12.)/65.
    for j in range(1,6):
        var spring:Bone2D=bones["Spring"+str(j)]
        spring.position.y=lerpf(-3.,-c.neck+3.,j/6.)
    var cap_node:Bone2D=bones["CapHinge"]
    cap_node.rotation=deg_to_rad(c.cap)
    # Separate visor hinges down slightly as the key rises.
    var visor:Bone2D=bones["Visor"]
    visor.position.y=-4.+c.face*.43
    visor.rotation=deg_to_rad(-c.cap*.23+c.face*.35)
    for eye in ["EyeL","EyeR"]:
        var n:Bone2D=bones[eye]
        n.scale.y=clampf(c.eyes,.66,1.20)
    if cap_for!=lane:
        var spr:Sprite2D=cap_node.get_child(0)
        var old_center:=spr.position
        spr.texture=load("res://Pippi/scenes/monsters/finale/defeats/guards/plates/cap_"+NAMES[lane]+".png")
        spr.position=old_center
        cap_for=lane
    anchors=PackedVector2Array()
    lever_results=[]
    for i in 2:
        var side:="L" if i==0 else "R"
        var side_sign:=-1.0 if i==0 else 1.0
        var foot_pin:Vector2=PLANTED[i]
        var ankle_bend:float=c.heel_l if i==0 else c.heel_r
        var foot_local:=Vector2(24.*side_sign,24.)
        # Toe sole does not slide when ankle rolls. Solve hip-knee-ankle backwards from it.
        var target:=foot_pin-foot_local.rotated(deg_to_rad(ankle_bend))
        var hip:=pos("Hip"+side)
        var leg:=solve2(hip,target,LEG1,LEG2,-side_sign)
        _orient("Thigh"+side,orient_down(leg[0]-hip))
        _orient("Shin"+side,orient_down(leg[1]-leg[0]))
        _orient("Ankle"+side,ankle_bend)
        _orient("Toe"+side,0.)
        anchors.append(pos("Toe"+side))
        lever_results.append(["leg_"+side,hip,leg[0],leg[1],target])
        var goal:Vector2=c.wl if i==0 else c.wr
        var shoulder:=pos("Shoulder"+side)
        var arm:=solve2(shoulder,goal,ARM1,ARM2,-side_sign)
        var upper:=orient_down(arm[0]-shoulder)
        var lower:=orient_down(arm[1]-arm[0])
        _orient("Shoulder"+side,upper*.48)
        _orient("UpperArm"+side,upper)
        _orient("Forearm"+side,lower)
        _orient("Wrist"+side,c.al if i==0 else c.ar)
        lever_results.append(["arm_"+side,shoulder,arm[0],arm[1],goal])
        var grip:float=c.gl if i==0 else c.gr
        var hand:Bone2D=bones["Hand"+side]
        hand.rotation=side_sign*grip*.1
        for j in 3:
            var n0:String=["Outer","Middle","Thumb"][j]
            var knuckle:Bone2D=bones[n0+"Base"+side]
            var tip:Bone2D=bones[n0+"Tip"+side]
            var spread:float=[-14.0,1.0,38.0][j]
            var kn:float=[24.0,34.0,54.0][j]
            var tp:float=[38.0,49.0,23.0][j]
            knuckle.rotation=deg_to_rad(lerpf(spread,kn,grip))*side_sign
            tip.rotation=deg_to_rad(lerpf(-4.,tp,grip))*side_sign
    if show_gizmo:queue_redraw()

func capture()->Dictionary:
    var pl:Array=[]
    for a:Sprite2D in arts:
        if not a.visible:continue
        var gt:=global_transform.affine_inverse()*a.global_transform
        pl.append([a.texture.resource_path.get_file().get_basename(),gt.x.x,gt.x.y,gt.y.x,gt.y.y,gt.origin.x,gt.origin.y,a.z_index])
    var joints:Array=[]
    for k in bones:
        var b:Bone2D=bones[k];var s:=pos(str(k))
        var v:=pos(str(b.get_parent().name)) if b.get_parent() is Bone2D else Vector2.ZERO
        var end0:=to_local(b.to_global(Vector2(0,b.get_length())))
        joints.append([str(k),v.x,v.y,s.x,s.y,end0.x,end0.y])
    var toes:Array=[]
    for a in anchors:toes.append([a.x,a.y])
    return {"plates":pl,"bones":joints,"feet":toes,"clip":last_identity}

func _draw()->void:
    if not show_gizmo or not initialized:return
    for k in bones:
        var b:Bone2D=bones[k]
        var p0:=pos(str(k))
        var p1:=to_local(b.to_global(Vector2(0,b.get_length())))
        draw_line(p0,p1,Color("91dadd"),1.2,true)
        draw_circle(p0,2.3,Color("fff1cd"))
