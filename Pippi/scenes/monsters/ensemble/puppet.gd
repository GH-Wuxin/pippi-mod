extends RefCounted

# All coordinates below are local to the planted feet. Art stays at source
# resolution; the joint transforms and curved strips are sampled each frame.
const Strike = preload("res://Pippi/scenes/monsters/strike_motion.gd")
const Curves = preload("res://Pippi/scenes/monsters/drum_motion.gd")
const IVORY := Color("fff3d6")
const INK := Color("28182f")
const GOLD := Color("ffcc58")
const AQUA := Color("63e6ed")
const ROSE := Color("ff78ae")
const WHITE := Color.WHITE
const V := Vector2.ZERO
var n
var tex: Texture2D
var root := Transform2D.IDENTITY
var clock := 0.0
var u := 0.0
var kind := ""
var hit := 0.0
var dying := 0.0
var beat := 0.0
var recoil := 0.0
var breath := 0.0
var travel := V
var anchor := V
var width := 76.0

# Angular frequency, horizontal travel, lift and lean for each material.
# The two components are the sine and cosine coefficients of a damped
# spring. A second impact adds velocity without resetting the position.
const RESPONSE := {
    "serpent": Vector4(18,6,0,3), "tick": Vector4(32,13,10,11),
    "stack": Vector4(19,7,1,3), "clover": Vector4(15,2,0,4),
    "mouse": Vector4(25,7,3,4), "bird": Vector4(27,9,8,5),
    "monkey": Vector4(22,8,4,4), "clam": Vector4(16,5,0,1),
    "cherry": Vector4(27,12,8,2), "orange": Vector4(21,8,4,1),
    "banana": Vector4(18,9,5,2), "roll_grub": Vector4(24,7,2,1),
    "giant": Vector4(15,4,0,0), "ghost": Vector4(14,0,0,0),
    "key_z": Vector4(26,0,0,0), "key_x": Vector4(34,0,0,0)
}
var _response := Vector4.ZERO
var _spring := Vector2.ZERO

func _sample_spring(age: float) -> Vector2:
    var phase := _response.x * age
    if phase >= 12.0: return Vector2.ZERO
    return _spring.rotated(-phase) * exp(-.52 * phase)

func impulse(species: String, previous_age: float) -> void:
    _response = RESPONSE[species]
    _spring = _sample_spring(previous_age)
    _spring.y = minf(2.42, _spring.y + 1.96)

func recoil_transform(age: float, weight := 1.0) -> Transform2D:
    hit = _sample_spring(age).x * weight
    return pose_at(Vector2(_response.y, -_response.z) * hit, _response.w * hit)

func idle_accent(period: float, span: float, offset := 0.0) -> float:
    var f := fposmod(clock + n.seed_phase + offset, period) / span
    var active := smoothstep(0, .37, u) * (1.0 - smoothstep(1.53, 2.0, u))
    return pulse(f,0,.23,.41,1.0) * (1.0 - active) * (1.0 - smoothstep(0,.07,dying))

static func pulse(t: float,a: float,b: float,c: float,d: float) -> float:
    return Curves.pulse(t,a,b,c,d)

static func pose_at(at: Vector2,deg := 0.0,sx := 1.0,sy := 1.0) -> Transform2D:
    return Transform2D(deg_to_rad(deg),Vector2(sx,sy),0,at)

static func soft(t: float) -> float:
    return smoothstep(0,1,t)

static func arc(t: float) -> float:
    t = clampf(t,0,1)
    return 4*t*(1-t)

func part(rect: Rect2,pivot: Vector2,at: Transform2D,scale: float,tint := WHITE,clip := PackedVector2Array()) -> void:
    n.draw_set_transform_matrix(root*at.scaled_local(Vector2.ONE*scale))
    if clip.is_empty():
        n.draw_texture_rect_region(tex,Rect2(rect.position-pivot,rect.size),rect,tint)
    else:
        var points := PackedVector2Array()
        var uv := PackedVector2Array()
        for p in clip:
            points.append(p-pivot)
            uv.append(p/tex.get_size())
        n.draw_polygon(points,PackedColorArray([tint]),uv,tex)

func bone(rect: Rect2,a: Vector2,b: Vector2,start: Vector2,end: Vector2,thickness: float,tint := WHITE) -> void:
    var src := b-a
    var dst := end-start
    var orient := Transform2D(-src.angle(),V)
    var pose := Transform2D(dst.angle(),Vector2(maxf(.001,dst.length()/src.length()),thickness),0,start)
    part(rect,a,pose*orient,1.0,tint)

func strip(path: PackedVector2Array,rect: Rect2,half: float,vertical := false) -> void:
    var ids := PackedInt32Array()
    var pts := PackedVector2Array()
    var uv := PackedVector2Array()
    for i in path.size():
        var p := path[i]
        var prev := path[maxi(i-1,0)]
        var next := path[mini(i+1,path.size()-1)]
        var unit := (next-prev).normalized()
        var normal := Vector2(-unit.y,unit.x)
        var bend := (p-prev).angle_to(next-p) if i>0 and i+1<path.size() else 0.0
        var radius := maxf(.01,.46*prev.distance_to(next)/maxf(.001,absf(bend)))
        var t := float(i)/(path.size()-1)
        for j in 5:
            var h := float(j)/4
            var x := (2*h-1)*half
            if x*bend>0: x /= sqrt(sqrt(1.0+pow(x/radius,4)))
            pts.append(root*(p+normal*x))
            var f := Vector2(h,1-t) if vertical else Vector2(t,h)
            uv.append((rect.position+rect.size*f)/tex.get_size())
            if i>0 and j>0:
                var k := i*5+j
                ids.append_array(PackedInt32Array([k-6,k-5,k-1,k-1,k-5,k]))
    n.draw_set_transform(V)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),ids,pts,PackedColorArray([WHITE]),uv,
        PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

func line(a: Vector2,b: Vector2,c: Color,w: float) -> void:
    n.draw_set_transform_matrix(root)
    n.draw_line(a,b,c,w,true)

func dot(at: Vector2,r: float,c: Color) -> void:
    n.draw_set_transform_matrix(root)
    n.draw_circle(at,maxf(.05,r),c,true,-1,true)

func ring(at: Vector2,r: float,c: Color,w := 2.5) -> void:
    n.draw_set_transform_matrix(root)
    n.draw_arc(at,maxf(.05,r),0,TAU,48,c,w,true)

func oval(at: Vector2,r: Vector2,c: Color,angle := 0.0) -> void:
    n.draw_set_transform_matrix(root*pose_at(at,angle,maxf(.01,r.x),maxf(.01,r.y)))
    n.draw_circle(V,1.0,c)

func label(at: Vector2,s: String,size: int,c := IVORY) -> void:
    var font := ThemeDB.fallback_font
    var p := at-Vector2(font.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,size).x*.5,-size*.33)
    n.draw_set_transform_matrix(root)
    n.draw_string_outline(font,p,s,HORIZONTAL_ALIGNMENT_LEFT,-1,size,5,INK)
    n.draw_string(font,p,s,HORIZONTAL_ALIGNMENT_LEFT,-1,size,c)

func glints(at: Vector2,t: float,c: Color,r := 38.0) -> void:
    if t<0 or t>=1: return
    for i in 10:
        var axis := Vector2.from_angle(i*TAU/10+.17)
        var p := at+axis*(9+r*(1-pow(1-t,2)))
        var color := Color(c if i%2 else IVORY,1-t)
        line(p,p+axis*(15 if i%3 else 7)*(1-t),color,2.8)

func draw_frame(actor) -> void:
    n=actor
    tex=actor.texture
    clock=actor.clock
    kind=actor.motion
    u=actor.phase()
    if kind in ["bite","snap","down","encore","hop_back","finale_back"]:u=actor.stroke(u,.49)
    dying=actor.death_age if actor.dead else 0.0
    var response:=recoil_transform(actor.hit_age)
    breath=sin(clock*3.2+actor.seed_phase)
    beat=pulse(u,.58,1.0,1.06,1.73)
    recoil=pulse(u,.0,.48,.52,.99)
    if kind in ["slide","bite","snap","bounce","jump","base","keep","stamp","peck","clap","overhead","down","encore","crash","leap","hop","hop_back","finale","finale_back"]:
        var quick:=kind in ["snap","jump","peck","down","encore","hop","hop_back"]
        beat=Strike.strike(u,.51 if quick else .70,1.74,.085,.93)
        recoil=Strike.wind(u,.39 if quick else .54,.48 if quick else .62)
    travel=V
    anchor=Vector2(0,-92)
    width=70
    var shift := response.origin
    var roll := rad_to_deg(response.get_rotation())
    if actor.dead:
        var t := soft(dying/.34)
        shift += Vector2(29*t,20*t-28*arc(dying/.34)-6*arc((dying-.34)/.14))
        roll += 43*t-8*arc((dying-.34)/.14)
    root=Transform2D.IDENTITY
    oval(Vector2(shift.x,1),Vector2(actor.radius,10),Color(0,0,0,.33))
    root=pose_at(shift,roll,1.0,1.0-.30*soft(dying/.36))
    paint()
    root=Transform2D.IDENTITY
    if not actor.dead: feedback()
    elif dying>.34: glints(Vector2(30,-12),(dying-.34)/.24,actor.tint,54)
    n.draw_set_transform(V)

func paint() -> void:
    pass

func feedback() -> void:
    var t: float = n.echo_age/.34
    if t>=1: return
    var color: Color = n.tint
    var source: Vector2 = n.echo_anchor
    var support: bool = n.echo in ["reverse","open","restack","wind","whistle","cover","polish","shine"]
    glints(source,t,color,28)
    for target in n.echo_targets:
        if support:
            ring(target,65+27*t,Color(color,.75*(1-t)),3)
            glints(target,t,color,69)
        else:
            var end: Vector2 = target+Vector2(85,-4)
            var dir := (end-source).normalized()
            # The note has already landed. Local rings trail the contact, never a second slow flight.
            for i in 3:
                var f := clampf(t*5.2-i*.11,0,1)
                if f<=0 or f>=1: continue
                var p := end-dir*(68.0*(1.0-f)+12*i)
                n.draw_set_transform(V)
                n.draw_arc(p-dir*32,32,dir.angle()-.72,dir.angle()+.72,18,Color(color,(1-f)*.88),5-i,true)
            glints(end,t,color,44)
            if n.echo in ["keep","stamp","clap","overhead","down","encore","crash","peck","leap","hop","hop_back","finale","finale_back","jump","base"]:
                var r := (25.0 if n.echo in ["crash","finale","finale_back","base"] else 16.0)*(1-.18*t)
                dot(end,r+3,Color(INK,1-t))
                dot(end,r,Color(color,1-t))
                ring(end,r,Color(IVORY,1-t),2.4)
                if n.echo=="jump": label(end,str(maxi(1,n.thrown)),17,Color(IVORY,1-t))
                elif n.echo in ["finale","finale_back","hop","hop_back","leap"]:
                    for j in 4: dot(end+Vector2.from_angle(j*PI*.5+.78)*r*.33,r*.25,Color(IVORY,1-t))
                else:
                    line(end+Vector2(-4,6),end+Vector2(-4,-7),Color(IVORY,1-t),3)
                    line(end+Vector2(-4,-7),end+Vector2(5,-4),Color(IVORY,1-t),3)
                    dot(end+Vector2(-7,6),4,Color(IVORY,1-t))
