extends Node2D
## Sample the lane's defeat in elapsed seconds, with the idle clock captured at the knockout.
const BODY=preload("res://Pippi/scenes/monsters/finale/defeats/guards/FourKeyRig.tscn")
const KEYS=["D","F","J","K"]
const FEET=[Vector2(-88,0),Vector2(91,0)]
const BASE_HINGE:=Vector2(0,-65)
const CAPZ=39
const COLORS=[Color("76cbd7"),Color("f19cb4"),Color("c4afe8"),Color("e2c088")]
var actor:Skeleton2D
@export_range(0,3,1) var lane:=0
var profile:Dictionary
var registry:Dictionary
var orig_art:Dictionary
var replace_slots:Dictionary={}
var cargo:Dictionary={}
var start_state:Dictionary
var start_clock:float=0.
var cargo_initial:Dictionary={}
var configured:=false
var active:Dictionary={}
var last_ground_error:=0.0
var last_bone_scale_error:=0.0
var cap_pose_at_dt:=Vector2.ZERO

func _ready()->void:
    actor=BODY.instantiate()
    add_child(actor)
    var f:Dictionary=JSON.parse_string(FileAccess.get_file_as_string("res://Pippi/scenes/monsters/finale/defeats/guards/death-beats.json"))
    profile=f[KEYS[lane]]
    registry=JSON.parse_string(FileAccess.get_file_as_string("res://Pippi/scenes/monsters/finale/defeats/guards/death-art.json"))
    orig_art=JSON.parse_string(FileAccess.get_file_as_string("res://Pippi/scenes/monsters/finale/defeats/guards/art.json"))
    for id in ["EyeL","EyeR","Visor","Chest","NeckRoot","WristL","WristR","ShinL","ShinR"]:
        var root0:Bone2D=actor.bones[id]
        replace_slots[id]=new_sprite(root0,35 if id.begins_with("Eye") else 34 if id=="Visor" else 25 if id=="NeckRoot" else 17 if id=="Chest" else 19 if id.begins_with("Wrist") else 9)
    for id in ["cap","palm","ring"]:
        cargo[id]=new_sprite(self,CAPZ if id=="cap" else 40)
    sample(-.001,0.)

func new_sprite(where:Node,z:int)->Sprite2D:
    var a:=Sprite2D.new()
    a.name="BreakArt"
    a.centered=false
    a.scale=Vector2.ONE/3.0
    a.z_as_relative=true
    a.z_index=z
    where.add_child(a)
    a.hide()
    return a

func take_pose()->Dictionary:
    var s:Dictionary={}
    for k in actor.POSE_PROPS:s[k]=actor.controls.get(k)
    return s

func load_clip_key(d:Dictionary,entry:Dictionary)->Dictionary:
    var out0=d.duplicate()
    for k in entry:
        if entry[k] is Array:out0[k]=Vector2(entry[k][0],entry[k][1])
        else:out0[k]=float(entry[k])
    return out0

func update_body(t:float)->void:
    var keys:Array=profile["poses"]
    var found:=false
    var A:=start_state
    var a0:=0.
    var pose0:=start_state
    for i in range(1,keys.size()):
        var b0:float=keys[i][0]
        var B:=load_clip_key(A,keys[i][1])
        if t<b0:
            var frac:=smoothstep(a0,b0,t)
            pose0={}
            for id in A:
                var v:Variant=A[id]
                pose0[id]=v.lerp(B[id],frac) if v is Vector2 else lerpf(float(v),float(B[id]),frac)
            found=true
            break
        a0=b0;A=B
    if not found:pose0=A
    for k in pose0:actor.controls.set(k,pose0[k])
    actor.apply_controls()

func prepare(idle_clock:float)->void:
    start_clock=idle_clock
    actor.sample_clocked("idle",0.,1,lane,idle_clock)
    start_state=take_pose()
    var cap_id:Bone2D=actor.bones["CapHinge"]
    var t:float=profile["break_at"]
    update_body(t)
    cargo_initial["cap"]=[to_local(cap_id.to_global(BASE_HINGE)),cap_id.rotation+actor.bones["Chest"].rotation]
    if profile.has("wrist"):
        var spec:Dictionary=profile["wrist"]
        var bone0:Bone2D=actor.bones["Hand"+str(spec["side"])]
        update_body(spec["start"])
        cargo_initial["palm"]=[to_local(bone0.to_global(Vector2(0,8))),bone0.global_rotation-global_rotation]
    if profile.has("ring"):
        update_body(profile["ring"]["start"])
        var n:Bone2D=actor.bones["NeckRoot"]
        cargo_initial["ring"]=[to_local(n.to_global(Vector2(0,-18))),n.global_rotation-global_rotation]
    configured=true

func set_tex(s:Sprite2D,key:String,base:=false)->Array:
    var r:Array=orig_art["textures"][key] if base else registry["regions"][key]
    var tex:=("res://Pippi/scenes/monsters/finale/defeats/guards/plates/" if base else "res://Pippi/scenes/monsters/finale/defeats/guards/death_parts/")+key+".png"
    if s.texture==null or s.texture.resource_path!=tex:s.texture=load(tex)
    return r

func set_replace(bn:String,tag:String):
    var s:Sprite2D=replace_slots[bn]
    var a:=set_tex(s,tag)
    s.position=Vector2(a[0],a[1]);s.rotation=0.
    s.show()

func hide_bone_art(bn:String)->void:
    for a in actor.bones[bn].get_children():
        if a is Sprite2D and a not in replace_slots.values():a.hide()

func hide_branch(root0:Node)->void:
    for b in root0.get_children():
        if b is Sprite2D and b not in replace_slots.values():b.hide()
        else:hide_branch(b)

func floor_support(tag:String,rot:float,base:bool)->float:
    var ymax:=-10000.
    if not base:
        for pp in registry["hulls"][tag]:
            ymax=maxf(ymax,Vector2(pp[0],pp[1]).rotated(rot).y)
    else:
        # Authored silhouette points of the original cap, relative to its free hinge center.
        for pp in [Vector2(-109,36), Vector2(-71,-63), Vector2(71,-75), Vector2(123,27),Vector2(57,60), Vector2(-65,59)]:
            ymax=maxf(ymax,pp.rotated(rot).y)
    return ymax

func hang_cargo(id:String,t:float,start:float,landing:float,xend:float,aend:float,height:float,slide:float)->void:
    var q:=clampf((t-start)/(landing-start),0.,1.)
    var body:Array=cargo_initial[id]
    var p0:Vector2=body[0]
    var a0:float=body[1]
    var af:=deg_to_rad(aend)
    var hspeed:=q*(2.05-1.05*q)
    var slide_u:=clampf((t-landing)/.30,0.,1.)
    var slide_x:=slide*(1.-pow(1.-slide_u,3.))
    var av:=lerpf(a0,af,hspeed)
    if q>=1.:
        var r:=clampf((t-landing)/.30,0.,1.)
        av=af+sin(r*PI*1.8)*deg_to_rad(13.0)*(1.-r)
    var is_cap:=id=="cap"
    var is_base:=is_cap and q<.23
    var tag:String="cap_"+KEYS[lane] if is_base else "cap_edge_"+KEYS[lane] if is_cap and q<.55 else "cap_underside_"+KEYS[lane] if is_cap else "palm_wreck" if id=="palm" else "coil_tip"
    var shape_end:String="cap_edge_"+KEYS[lane] if is_cap and profile.get("cap_rest","")=="edge" else "cap_underside_"+KEYS[lane] if is_cap else tag
    if q>=.91 and is_cap:tag=shape_end
    var end_y:=-floor_support(shape_end,af,false)
    var py:=lerpf(p0.y,end_y,q)-4.*height*q*(1.-q)
    var px:=lerpf(p0.x,xend,hspeed)+slide_x
    var floor0:=floor_support(tag,av,is_base)
    if q>=1.:
        var bounce:float=7.0 if id=="cap" and lane!=2 else 3.5
        var p:=clampf((t-landing)/.19,0.,1.)
        py=-floor0-4.*bounce*p*(1.-p)
    else:py=minf(py,-floor0)
    var s:Sprite2D=cargo[id]
    var box:=set_tex(s,tag,is_base)
    # Use a rigid, full-size plate; pivot stays at the same approximate mass centre.
    var art_off:=Vector2(box[0],box[1])-(BASE_HINGE if is_base else Vector2.ZERO)
    s.rotation=av
    s.position=Vector2(px,py)+art_off.rotated(av)
    s.show()
    var residual:=py+floor0
    last_ground_error=maxf(last_ground_error,residual)
    if id=="cap":cap_pose_at_dt=Vector2(px,py)
    active[id]=[tag,px,py,av,residual]

func sample(t:float,idle_clock:float)->void:
    if not configured or absf(start_clock-idle_clock)>0.001:prepare(idle_clock)
    for a:Sprite2D in actor.arts:a.show()
    for a:Sprite2D in replace_slots.values():a.hide()
    for a:Sprite2D in cargo.values():a.hide()
    active={}
    last_ground_error=0.
    if t<0.:
        actor.sample_clocked("idle",0.,1,lane,idle_clock+t)
        return
    update_body(t)
    var pack:Dictionary={"EyeL":"left","EyeR":"right"}
    for i in 2:
        var id:String=["EyeL","EyeR"][i]
        var drop:float=profile["eyes"][i]
        var phase:="dead" if t>drop else "dim" if t>drop-.16 else "shocked"
        if t>.052:
            hide_bone_art(id)
            set_replace(id,"eye_"+phase+"_"+pack[id])
    if t>profile["visor_at"]:
        hide_bone_art("Visor")
        set_replace("Visor","visor_split")
    if t>=profile["chest_at"]:
        hide_bone_art("Chest")
        set_replace("Chest","chest_exposed")
    if t>=profile["neck_at"]:
        for i in 5:hide_bone_art("Spring"+str(i+1))
        hide_bone_art("NeckRod")
        hide_bone_art("NeckTop")
        hide_bone_art("NeckRoot")
        set_replace("NeckRoot",profile["coil"])
    if profile.has("knee") and t>=profile["chest_at"]:
        set_replace("Shin"+str(profile["knee"]),"knee_split")
    if t>=profile["break_at"]:
        hide_bone_art("CapHinge")
        # Cap gimbal is detached with the cap; handpainted socket lives on launched art.
        for a in actor.bones["NeckTop"].get_children():
            if a is Sprite2D and a.texture.resource_path.contains("cap_gimbal"):a.hide()
        hang_cargo("cap",t,profile["break_at"],profile["cap_land"],profile["cap_x"],profile["cap_angle"],profile["cap_arc"],profile["slide"])
    if profile.has("wrist"):
        var w:Dictionary=profile["wrist"]
        if t>=w["start"]:
            hide_bone_art("Wrist"+str(w["side"]))
            hide_branch(actor.bones["Hand"+str(w["side"])])
            set_replace("Wrist"+str(w["side"]),"wrist_socket")
            hang_cargo("palm",t,w["start"],w["end"],w["x"],w["angle"],w["arc"],w["slide"])
    if profile.has("ring"):
        var r:Dictionary=profile["ring"]
        if t>=r["start"]:
            hang_cargo("ring",t,r["start"],r["end"],r["x"],r["angle"],r["arc"],r["slide"])

func snapshot()->Dictionary:
    var d:Dictionary=actor.capture()
    var all:Array=d["plates"]
    for s:Sprite2D in replace_slots.values()+cargo.values():
        if not s.visible:continue
        var g:=global_transform.affine_inverse()*s.global_transform
        all.append([s.texture.resource_path.get_file().get_basename(),g.x.x,g.x.y,g.y.x,g.y.y,g.origin.x,g.origin.y,s.z_index])
    all.sort_custom(func(x:Array,y:Array)->bool:return float(x[7])<float(y[7]))
    d["plates"]=all
    d["cargo"]=active
    return d
