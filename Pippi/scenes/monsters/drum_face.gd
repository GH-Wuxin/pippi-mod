extends RefCounted

# Ink on the drum skin. All features share its transform, but eyelids,
# brows, cheeks and jaw follow separate envelopes. Coordinates use a
# 100-unit drumhead so the two characters can keep different proportions.
const INK := Color("251820")
const CREAM := Color("fff1d1")
const TOOTH := Color("eebc80")

static func _line(n: Node2D, p: PackedVector2Array, color: Color, width: float) -> void:
    n.draw_polyline(p,color,width,true)

static func _fill(n: Node2D, p: PackedVector2Array, color: Color, edge := 0.0) -> void:
    n.draw_colored_polygon(p,color)
    var outline := p.duplicate()
    outline.append(p[0])
    _line(n,outline,INK if edge>0 else color,edge if edge>0 else .82)

static func _oval(n: Node2D, at: Vector2, radii: Vector2, angle: float, color: Color) -> void:
    var pts := PackedVector2Array()
    for i in 20:
        var v := Vector2.from_angle(TAU*i/20.0)*radii
        pts.append(at+v.rotated(angle))
    _fill(n,pts,color)

static func _eye(n: Node2D, side: float, blue: bool, close: float, hurt: float, broken: float, puff: float, open: float) -> void:
    var at := Vector2(side*(17.5 if blue else 18.5)-4.5,-5.0-2.0*open)
    if broken > .48:
        _line(n,[at+Vector2(-5,-7),at+Vector2(5,7)],INK,4)
        _line(n,[at+Vector2(-5,7),at+Vector2(5,-7)],INK,4)
        return
    var lid := clampf(maxf(close,hurt),0,1)
    if lid < .93:
        _oval(n,at,Vector2(5.6,lerpf(10.2,1.2,lid)),side*.09,INK)
        if lid < .67:
            _oval(n,at+Vector2(-1.6,-4.0*(1-lid)),Vector2(1.32,1.98*(1-lid)),0,CREAM)
    if lid > .04:
        var corner := at+Vector2(-side*6.0,2.0)
        var mid := at+Vector2(0,-1.6*lid)
        var outer := at+Vector2(side*7.5,2.0-6.0*hurt)
        _line(n,[corner,mid,outer],INK,1.0+2.1*lid)
        if hurt > .25: _line(n,[corner,at+Vector2(side*7,6*hurt)],INK,2.6)
    var outer_y := -29.0+6.0*lid+7.0*hurt-2.0*open
    var inner_y := -12.0-5.0*lid-3.0*open-2*puff
    var brow := at.x
    _fill(n,[Vector2(brow+side*13,outer_y-1),Vector2(brow+side*11,outer_y+5.5),
        Vector2(brow-side*8,inner_y+1.6),Vector2(brow-side*9,inner_y-1.5)],INK)
    if blue:
        for j in 2:
            var pos := Vector2(side*33-2,6+j*6)
            _oval(n,pos,Vector2(5.8,1.7),side*(.15-.24*j),CREAM)

static func _top(u: float, width: float, y: float, smile: float) -> Vector2:
    return Vector2(width*u,y+smile*(1.0-u*u))

static func _mouth(n: Node2D, blue: bool, face: Vector4, hurt: float, broken: float) -> void:
    var puff := face.w*(1.0-hurt)
    var gape := clampf(lerpf(face.x,.46,hurt)*(1.0-puff),0,1)
    var width := lerpf((17.0 if blue else 25.0)+6.0*gape,5.5,puff)
    var y := lerpf(11.0-4.0*gape,13.0,puff)+hurt*6.0
    var smile := lerpf(6.0-9.0*gape,-7.0,hurt)*(1.0-puff)
    var depth := lerpf((1.3 if blue else 6.5)+24.0*gape,10.0,puff)
    var x_shift := -4.0
    var points := PackedVector2Array()
    for j in 17:
        var u := j/8.0-1.0
        points.append(_top(u,width,y,smile)+Vector2(x_shift,0))
    for j in range(15,0,-1):
        var u := j/8.0-1.0
        var lower := depth*pow(maxf(0.0,1.0-u*u),.69)
        points.append(_top(u,width,y,smile)+Vector2(x_shift,lower))
    _fill(n,points,INK,1.7)
    if gape > .30 and hurt < .65:
        var r := (gape-.30)/.70
        _oval(n,Vector2(x_shift+1,y+smile+depth*.75),Vector2(width*.47*r,depth*.19*r),0,Color("cb5156"))
    if puff > .03:
        for s in [-1,1]:
            _oval(n,Vector2(s*23-3,13),Vector2(13,11)*puff,0,Color(1,.47,.38,.63*puff))
            _oval(n,Vector2(s*23-7,9),Vector2(4,1.7)*puff,-.35,Color(1,.8,.55,.55*puff))
    var fang := (1.0-puff)*(1.0-.72*hurt)
    if fang > .16:
        for s in [-1,1]:
            if blue and s < 0: continue
            var a := _top(s*.68,width,y,smile)+Vector2(x_shift,0)
            var tip := a+Vector2(-s*2,13.0)*fang
            var l := a+Vector2(-5.1,0)*fang
            var r := a+Vector2(5.1,0)*fang
            _fill(n,[l,r,tip],TOOTH,1.4)
            _fill(n,[l.lerp(a,.25)+Vector2(0,1),r.lerp(a,.22)+Vector2(0,1),a.lerp(tip,.76)],CREAM)
    if broken > 0:
        var ink := Color(INK,broken)
        _line(n,[Vector2(-17,-46),Vector2(-10,-36),Vector2(-12,-32),Vector2(-5,-22)],ink,1.8)
        _line(n,[Vector2(44,13),Vector2(35,11),Vector2(24,21),Vector2(19,20),Vector2(13,35)],ink,2)
        _fill(n,[Vector2(40,17),Vector2(34,18),Vector2(30,14),Vector2(23,25),
            Vector2(15,24),Vector2(21,32),Vector2(17,42),Vector2(32,33)],ink)

static func paint(n: Node2D, transform: Transform2D, blue: bool, face: Vector4, hurt: float, broken: float) -> void:
    n.draw_set_transform_matrix(transform)
    _eye(n,-1,blue,face.y,hurt,broken,face.w,face.x)
    _eye(n,1,blue,face.z,hurt,broken,face.w,face.x)
    _mouth(n,blue,face,hurt,broken)
