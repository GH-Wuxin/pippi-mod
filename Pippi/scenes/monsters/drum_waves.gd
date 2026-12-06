extends RefCounted

# The two drums stay planted. The drumbeat crosses the space to each receiver.
const RED := Color("ff5844")
const BLUE := Color("42caff")
const IVORY := Color("fff2cc")
const GOLD := Color("ffc052")
const INK := Color("311d36")
const ORIGIN := Vector2(-23,-100)

static func _arc(n: Node2D, at: Vector2, radius: float, start: float, end: float, color: Color, width: float) -> void:
    n.draw_arc(at,radius,start,end,32,color,width,true)

static func _oval(n: Node2D, at: Vector2, radius: float, color: Color, width: float) -> void:
    n.draw_set_transform(at,0,Vector2(1,.21))
    _arc(n,Vector2.ZERO,radius,0,TAU,color,width)
    n.draw_set_transform(Vector2.ZERO)

static func _spark(n: Node2D, at: Vector2, angle: float, length: float, width: float, color: Color) -> void:
    var along := Vector2.from_angle(angle)
    var across := along.orthogonal() * width
    n.draw_colored_polygon(PackedVector2Array([at-along*length*.18,at+across,at+along*length,at-across]),color)

static func heat(n: Node2D, time: float, foot: Vector2) -> void:
    for i in 8:
        var t := fmod(time*.81+float(i)*.371,1.0)
        var x := (-76.0 if i%2 == 0 else 76.0) + 11.0*sin(t*5.0+i)
        var at := foot + Vector2(x,-20-151*t)
        _spark(n,at,-1.5,7.0+5.0*t,2.5,Color(GOLD,.87*sin(PI*t)))

static func dust(n: Node2D, at: Vector2, t: float, blue: bool) -> void:
    for i in 12:
        var side := -1 if i%2 == 0 else 1
        var x := side*(17.0+(43.0+float(i%5)*12.0)*t)
        var y := -(13.0+float(i%4)*9.0)*4.0*t*(1.0-t)
        _spark(n,at+Vector2(x,y),float(i)+4.0*t,6,2.8,Color(BLUE if blue else GOLD,1.0-t))

static func _note(n: Node2D, at: Vector2, size: float, tint: Color, alpha: float) -> void:
    n.draw_circle(at,size+3,Color(INK,alpha))
    n.draw_circle(at,size+1,Color(IVORY,alpha))
    n.draw_circle(at,size-2,Color(tint,alpha))
    for sign_x in [-1,1]:
        n.draw_circle(at+Vector2(sign_x*size*.34,-size*.16),size*.105,Color(INK,alpha))
    _arc(n,at,size*.35,.22,PI-.22,Color(INK,alpha),maxf(1.4,size*.115))

# A taiko note scrolls towards the player and reaches the ring exactly when
# the foot or ear lands. Keep the ring clear of damage numbers and hit sparks.
static func _target(at: Vector2) -> Vector2:
    return at + Vector2(154,5)

static func approach(n: Node2D, kind: String, age: float, impact: float, targets: PackedVector2Array, foot: Vector2) -> void:
    if kind in ["brace","gather"]: return
    var large := kind in ["big","rim"]
    var tint := RED if kind in ["big","don"] else BLUE
    var span := minf(impact,.40 if large else .31)
    var t := clampf(1.0-(impact-age)/span,0.0,1.0)
    if t <= 0.0: return
    var size := 32.0 if large else 21.0
    var alpha := smoothstep(0.0,.18,t)
    for at in targets:
        var goal := _target(at)
        var start := ORIGIN + Vector2(-68,foot.y*.40)
        var note := start.lerp(goal,t*t)
        var trail := (start-goal).normalized()
        n.draw_circle(goal,size+6,Color(INK,.46*alpha))
        _arc(n,goal,size+6,0,TAU,Color(IVORY,.91*alpha),2.7)
        _arc(n,goal,size+12,0,TAU,Color(IVORY,.50*alpha),1.6)
        for side in [-1,1]:
            var tail := note+Vector2(0,side*size*.51)
            n.draw_line(tail,tail+trail*minf(104.0*t,start.distance_to(note)),Color(tint,.64*alpha),3,true)
        _note(n,note,size,tint,alpha)

static func behind(n: Node2D, kind: String, age: float, targets: PackedVector2Array) -> void:
    var t := clampf(age/.46,0,1)
    if kind in ["big","don"]:
        var large := kind == "big"
        var foot := Vector2(0,-3) if large else Vector2(-60,-4)
        var r := lerpf(16.0,174.0 if large else 95.0,1.0-pow(1.0-t,3))
        _oval(n,foot,r,Color(RED,1.0-t),8 if large else 5)
        _oval(n,foot,r*.81,Color(IVORY,1.0-t),4)
        if age < .26: dust(n,foot,age/.26,false)
    if kind == "brace":
        for at in targets:
            var r := 93.0+11.0*sin(PI*t)
            _arc(n,at,r,0,TAU,Color(BLUE,.58*(1.0-t)),5)
            _arc(n,at,r+8,-PI*.88,-PI*.12,Color(IVORY,.8*(1.0-t)),2.5)
    if kind == "gather":
        _oval(n,Vector2(0,-5),77.0+40.0*t,Color(GOLD,1.0-t),6)

static func front(n: Node2D, kind: String, age: float, targets: PackedVector2Array, tips: Array) -> void:
    if kind in ["","gather"]: return
    if kind == "brace":
        var t := clampf(age/.44,0,1)
        for at in targets:
            for i in 6:
                var a := float(i)*TAU/6.0+.16
                var p := at+Vector2.from_angle(a)*(83.0+25.0*t)
                _spark(n,p,-PI*.5,13,4,Color(IVORY,(1.0-t)*.94))
        return
    var blue := kind in ["left","right","rim"]
    var large := kind in ["big","rim"]
    var tint := BLUE if blue else RED
    var duration := .36 if large else .24
    if age >= duration: return
    var t := age/duration
    var alpha := 1.0-smoothstep(.28,1.0,t)
    if blue:
        if kind != "right": _clap(n,tips[0],t,-1.0)
        if kind != "left": _clap(n,tips[1],t,1.0)
    for at in targets:
        var end := _target(at)
        var axis := (end-ORIGIN).normalized()
        var size := 32.0 if large else 21.0
        # Broken arcs fan away from the drum. Leave the player's damage number clear.
        for j in 3:
            var f := clampf(age/.145-float(j)*.15,0,1)
            if f <= 0.0 or f >= 1.0: continue
            var p := ORIGIN.lerp(end,.09+.91*f)
            var a := axis.angle()
            var r := (47.0 if large else 31.0)*(1.0+.45*f)
            _arc(n,p-axis*r,r,a-.86,a+.86,Color(tint,.86*(1.0-f*.65)),6-j)
            _arc(n,p-axis*(r+5),r,a-.62,a+.62,Color(IVORY,.9*(1.0-f)),2)
        for i in 9:
            var angle := float(i)*TAU/9.0 + .17
            var p := end+Vector2.from_angle(angle)*(size+4+42*(1.0-pow(1.0-t,2)))
            _spark(n,p,angle,lerpf(25.0,3.0,t),3.4,Color(IVORY if i%2 else tint,alpha))
        _arc(n,end,size+6+48.0*t,0,TAU,Color(IVORY,.9*alpha),3)
        _note(n,end,size*(1.0+.16*sin(t*PI)),tint,alpha)

static func _clap(n: Node2D, at: Vector2, t: float, side: float) -> void:
    for j in 5:
        var a := -.95+.45*float(j)
        if side < 0: a = PI-a
        _spark(n,at+Vector2.from_angle(a)*(8.0+29.0*t),a,15.0*(1.0-t)+1.0,2.6,Color(IVORY,1.0-t))
