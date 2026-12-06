extends RefCounted

const Face := preload("res://Pippi/scenes/monsters/drum_face.gd")
const Motion := preload("res://Pippi/scenes/monsters/drum_motion.gd")
const RED := preload("res://Pippi/images/monsters/drum_beasts/red_parts.png")
const BLUE := preload("res://Pippi/images/monsters/drum_beasts/blue_parts.png")
const INK := Color("291b24")
const STRIPS := 48
const ACROSS := 8
const WHITE := Color.WHITE

var head := Transform2D.IDENTITY
var toes := [Vector2.ZERO,Vector2.ZERO]
var tips := [Vector2.ZERO,Vector2.ZERO]
var _indices := PackedInt32Array()
var _uv: Dictionary = {}
var _ribbon := PackedVector2Array()
var _spine := PackedVector2Array()
var _ear_vertices := PackedVector2Array()
var _ear_indices := PackedInt32Array()
var _ear_uv: Array[PackedVector2Array] = []
var _white := PackedColorArray([WHITE])

func _init() -> void:
    _ribbon.resize((STRIPS+1)*2)
    _spine.resize(STRIPS+1)
    _ear_vertices.resize((STRIPS+1)*(ACROSS+1))
    # A grid across the width keeps the centre stripe smooth even when the
    # inside edge folds tightly. Index buffers and atlas UVs never change.
    for src in [Rect2(794,57,201,654),Rect2(1024,57,198,654)]:
        var uv := PackedVector2Array()
        for row in range(STRIPS+1):
            for col in range(ACROSS+1):
                var f := Vector2(float(col)/ACROSS,1.0-float(row)/STRIPS)
                uv.append((src.position+src.size*f)/BLUE.get_size())
        _ear_uv.append(uv)
    for i in STRIPS:
        var j := i*2
        _indices.append_array(PackedInt32Array([j,j+1,j+2,j+1,j+3,j+2]))
        for col in ACROSS:
            var a := i*(ACROSS+1)+col
            var b := a+ACROSS+1
            _ear_indices.append_array(PackedInt32Array([a,a+1,b,a+1,b+1,b]))

static func _transform(at: Vector2, degrees: float, scale_xy := Vector2.ONE) -> Transform2D:
    return Transform2D(deg_to_rad(degrees),scale_xy,0.0,at)

static func _part(n: Node2D, tex: Texture2D, src: Rect2, pivot: Vector2, tr: Transform2D) -> void:
    n.draw_set_transform_matrix(tr)
    n.draw_texture_rect_region(tex,Rect2(src.position-pivot,src.size),src)

func _strip(n: Node2D, tex: Texture2D, rect: Rect2) -> void:
    if not _uv.has(rect):
        var coords := PackedVector2Array()
        for i in range(STRIPS+1):
            var t := float(i)/STRIPS
            var y := rect.position.y+rect.size.y*t
            coords.append(Vector2(rect.position.x,y)/tex.get_size())
            coords.append(Vector2(rect.end.x,y)/tex.get_size())
        _uv[rect] = coords
    n.draw_set_transform(Vector2.ZERO)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),_indices,_ribbon,_white,_uv[rect],
        PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

func bend_ear(i: int, m: Motion) -> void:
    # Integrate the tangent along the ear. The cap follows a curved path,
    # without cutting to a different picture or shortening the ear mid-swing.
    var side := -1.0 if i==0 else 1.0
    var angles: Vector4 = m.ears[i]
    var root := Vector2(22.5*side,-39)
    var at := root
    var step := 79.0*float(m.length[i])/STRIPS
    # At contact guide the leather around the hoop. A brace reaches across
    # the opposite cheek, while a rimshot lands on the same side.
    var cross: float = m.guard[i]
    var weight: float = maxf(cross,m.rim_contact[i])
    var c1 := Vector2(61,-42).lerp(Vector2(79,-19),cross)
    var c2 := Vector2(63,-4).lerp(Vector2(13,19),cross)
    var end := Vector2(31,7).lerp(Vector2(-31,42),cross)
    c1.x *= side
    c2.x *= side
    end.x *= side
    var last := Vector2.ZERO
    for j in range(STRIPS+1):
        var t := float(j)/STRIPS
        var u := 1.0-t
        var a := deg_to_rad(side*(u*u*u*angles.x+3*u*u*t*angles.y+3*u*t*t*angles.z+t*t*t*angles.w))
        var dir := Vector2(sin(a),-cos(a))
        if j > 0: at += (dir+last)*(.5*step)
        last = dir
        _spine[j] = at.lerp(root.bezier_interpolate(c1,c2,end,t),weight)
    for j in range(STRIPS+1):
        var center := _spine[j]
        var a := center-_spine[maxi(0,j-1)]
        var b := _spine[mini(STRIPS,j+1)]-center
        var tangent := (a+b).normalized()
        var normal := Vector2(-tangent.y,tangent.x)
        # Limit the inside width on tight folds so adjacent strips cannot
        # invert or sample the far side of the leather.
        var bend := a.angle_to(b) if j>0 and j<STRIPS else 0.0
        var width := 17.2+2.1*cross
        var radius := .43*(a.length()+b.length())/maxf(absf(bend),.001)
        for col in range(ACROSS+1):
            var x := width*(2.0*col/ACROSS-1.0)
            if x*bend > 0.0:
                x /= sqrt(sqrt(1.0+pow(x/maxf(.1,radius),4)))
            _ear_vertices[j*(ACROSS+1)+col] = head*(center+normal*x)
        if j == STRIPS-3: tips[i] = head*center

func _ear(n: Node2D, i: int, m: Motion) -> void:
    bend_ear(i,m)
    n.draw_set_transform(Vector2.ZERO)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),_ear_indices,_ear_vertices,_white,_ear_uv[i],
        PackedInt32Array(),PackedFloat32Array(),BLUE.get_rid())

func _leg(n: Node2D, blue: bool, i: int, ankle: Vector2) -> void:
    var side := -1.0 if i==0 else 1.0
    var hip := head*Vector2((26 if blue else 33)*side+12,33 if blue else 43)
    var reach := ankle-hip
    var axis := reach.normalized()
    if reach.length_squared() < 1: axis = Vector2.DOWN
    var across := Vector2(axis.y,-axis.x)
    var bone := 20.5 if blue else 25.0
    var bend := sqrt(maxf(0.0,bone*bone-reach.length_squared()*.25))
    # Resolve the knee towards the outside of each stance. The boot is
    # anchored separately, so a breathing torso never slides the feet.
    var knee := hip.lerp(ankle,.5)+across*side*(bend*.84+3)
    var width := 9.6 if blue else 12.8
    var start := hip-(knee-hip).normalized()*width*.8
    var end := ankle+(ankle-knee).normalized()*width*.52
    for j in range(STRIPS+1):
        var t := float(j)/STRIPS
        var p := start.lerp(knee,t)
        var q := knee.lerp(end,t)
        var at := p.lerp(q,t)
        var dir := (q-p).normalized()
        var normal := Vector2(dir.y,-dir.x)*width
        _ribbon[2*j] = at-normal
        _ribbon[2*j+1] = at+normal
    _strip(n,BLUE if blue else RED,Rect2(706,809,156,324) if blue else Rect2(1016,174,216,534))

static func _sole(n: Node2D, amount: float) -> void:
    # Reveal the painted end grain progressively as the wooden foot tips up.
    if amount < .055: return
    var points := PackedVector2Array()
    var edge := PackedVector2Array()
    var uv := PackedVector2Array()
    for i in 32:
        var unit := Vector2.from_angle(TAU*i/32.0)
        points.append(Vector2(0,33)+unit*Vector2(23.0,15.2*amount))
        edge.append(Vector2(0,33)+unit*Vector2(24.1,15.2*amount+1.1))
        var grain := Vector2(1005,1071)+(unit*Vector2(132,98)).rotated(.48)
        uv.append(grain/RED.get_size())
    n.draw_colored_polygon(edge,INK)
    n.draw_polygon(points,PackedColorArray([WHITE]),uv,RED)

static func _shoe(n: Node2D, blue: bool, i: int, tr: Transform2D, sole: float) -> void:
    if blue:
        if i==0:
            _part(n,BLUE,Rect2(56,898,271,203),Vector2(224,925),tr.scaled_local(Vector2(.145,.145)))
        else:
            _part(n,BLUE,Rect2(378,895,256,208),Vector2(514,925),tr.scaled_local(Vector2(.145,.145)))
    else:
        _part(n,RED,Rect2(43,903,359,297),Vector2(225,948),tr.scaled_local(Vector2(.145,.145)))
        n.draw_set_transform_matrix(tr)
        _sole(n,clampf(sole,0,1))

func draw(n: Node2D, blue: bool, m: Motion) -> void:
    var base := Vector2(-15,-89) if blue else Vector2(-16,-116)
    var height := 1.0+m.body.w*.01
    head = _transform(base+Vector2(m.body.x,m.body.y),m.body.z,Vector2(1.0/sqrt(height),height))
    var boots: Array[Transform2D] = []
    for i in 2:
        var side := -1.0 if i==0 else 1.0
        var f: Vector4 = m.feet[i]
        var bottom := Vector2(side*(32 if blue else 39)+f.x,-2+f.y)
        var tr := _transform(bottom+Vector2(0,-25 if blue else -36),f.z)
        boots.append(tr)
        toes[i] = bottom
        _leg(n,blue,i,tr.origin)
    var knot := head*Vector2(66,-2) if blue else head*Vector2(86,-5)
    var hang := _transform(knot,-22+m.tassel,Vector2(.152,.152) if blue else Vector2(.143,.143))
    if blue:
        _part(n,BLUE,Rect2(962,746,189,415),Vector2(1054,770),hang)
        _part(n,BLUE,Rect2(42,99,723,638),Vector2(314,414),head.scaled_local(Vector2(.170,.170)))
    else:
        _part(n,RED,Rect2(798,191,202,503),Vector2(896,210),hang)
        _part(n,RED,Rect2(12,24,786,771),Vector2(303,452),head.scaled_local(Vector2(.200,.200)))
    var face_size := Vector2(.674,.741) if blue else Vector2(.91,.97)
    Face.paint(n,head.scaled_local(face_size),blue,m.face,m.hurt,m.broken)
    for i in 2: _shoe(n,blue,i,boots[i],m.feet[i].w)
    if blue:
        for i in 2: _ear(n,i,m)
    n.draw_set_transform(Vector2.ZERO)
