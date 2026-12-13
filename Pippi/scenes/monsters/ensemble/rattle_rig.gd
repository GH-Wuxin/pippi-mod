extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

const BODY=preload("res://Pippi/images/monsters/rattle/body.png")
const FACE=preload("res://Pippi/images/monsters/rattle/face.png")
const RED=Color("ff4b59")
const BLUE=Color("28dbff")
const BRASS=Color("eaa542")
const LEMON=Color("ffed6c")
const DARK=Color("28162b")
const BEAD=[RED,BLUE]
const HEAD_CUT=[Vector2(0,44),Vector2(699,44),Vector2(740,234),Vector2(754,285),Vector2(788,386),Vector2(817,395),Vector2(817,810),Vector2(0,810)]
const CREST_CUT=[Vector2(740,0),Vector2(1254,0),Vector2(1254,351),Vector2(784,351),Vector2(756,271),Vector2(740,246)]
const COAT_CUT=[Vector2(0,842),Vector2(521,842),Vector2(521,1035),Vector2(468,1100),Vector2(475,1254),Vector2(0,1254)]
const FOOT_CUT=[Vector2(464,1136),Vector2(540,1023),Vector2(615,921),Vector2(769,921),Vector2(769,1021),Vector2(791,1071),Vector2(791,1254),Vector2(474,1254)]
const RIBBON_CUT=[Vector2(780,849),Vector2(1254,849),Vector2(1254,1162),Vector2(888,1162),Vector2(785,1024)]
const BROW_CUT=[Vector2(698,782),Vector2(1201,782),Vector2(1201,998),Vector2(1059,944),Vector2(956,945),Vector2(829,1008),Vector2(699,1008)]
var head_pose:=Transform2D.IDENTITY
var soles:=[Vector2.ZERO,Vector2.ZERO]
var balls:=[Vector2.ZERO,Vector2.ZERO]
var mounts:=[Vector2.ZERO,Vector2.ZERO]
var tie:=V
var knot:=0.0
var wind:=0.0
var slam:=0.0
var loose:=0.0
var startled:=0.0
var dying_roll:=0.0
var roll_side:=0.0
var _swing_offset := Vector2.ZERO
var _swing_speed := Vector2.ZERO
var _prior_mounts := PackedVector2Array()
var _swing_clock := -1.0
var jump:=0.0
var tilt:=0.0
var shift:=0.0
var bob:=0.0
var lean:=0.0
var tug:=0.0
var tail:=0.0
var lift:=0.0

func render(actor):
    n=actor
    clock=n.clock
    u=n.stroke(n.phase(),.43)
    kind=n.motion
    dying=n.death_age
    breath=sin(clock*3.5)
    hit=pulse(n.hit_age,0,.047,.083,.31)
    knot=n.knot
    # Common impact is phase 1. Anticipation, rotation and recoil overlap.
    wind=pulse(u,.01,.54,.64,1.0)
    slam=pulse(u,.70,1,1.055,1.64)
    if kind in ["opening","roll_red","roll_blue","thunder"]:
        var heavy:=kind=="thunder"
        var quick:=kind.begins_with("roll_")
        wind=Strike.wind(u,.41 if quick else .6,.54 if quick else .72)
        slam=Strike.strike(u,.79 if heavy else .58,1.72,.10,.86)
    loose=pulse(u,1.16,1.46,1.5,1.98)
    dying_roll=soft(dying/.42)
    roll_side=-1.0 if kind=="roll_red" else (1.0 if kind=="roll_blue" else 0.0)
    if roll_side!=0:roll_side*=2*n.transfer(n.phase())-1
    tug=0
    lift=0
    jump=0
    lean=0
    tilt=0
    shift=0
    bob=0
    if kind=="opening":
        shift=17*wind-29*slam+5*loose
        lean=12*wind-18*slam+6*loose
        bob=-15*wind+18*slam-4*loose
        tilt=wind*.06-slam*.16
        lift=30*wind
    elif kind.begins_with("roll_"):
        shift=roll_side*(18*slam-12*wind)
        lean=roll_side*(15*slam-10*wind-4*loose)
        tilt=roll_side*(.16*slam-.08*wind)
        bob=11*slam-5*wind
        lift=17*wind
    elif kind=="thunder":
        var crouch:=pulse(u,.0,.23,.26,.48)
        jump=arc(clampf((u-.38)/.62,0,1))
        shift=16*wind-12*slam
        lean=12*wind-9*slam+4*loose
        bob=24*crouch-16*wind+29*slam-10*loose
        tilt=.08*wind-.09*slam
        lift=21*wind
    elif kind=="muffle":
        tug=pulse(u,.09,.25,.29,.42)+1.3*pulse(u,.39,.58,.64,.87)
        shift=10*tug-12*slam
        lean=6*sin(5*PI*u)*tug-16*slam+6*loose
        bob=-12*tug+26*slam+5*loose
        tilt=-.06*slam
        lift=9*tug
    elif kind=="unwind":
        shift=-12*wind+17*slam
        lean=-14*wind+20*slam-8*loose
        tilt=.14*slam
        bob=18*wind-21*slam+9*loose
        lift=20*slam
    var tap_red:=pulse(n.side_age[0],0,.082,.106,.26)
    var tap_blue:=pulse(n.side_age[1],0,.082,.106,.26)
    lean+=3.0*breath+10*hit+7*(tap_blue-tap_red)
    shift+=4*sin(clock*3.5-.5)+15*hit
    bob+=4*breath-8*hit-41*jump+4*(tap_red+tap_blue)
    tilt+=.035*sin(clock*3.5-.21)
    startled=clampf(knot*1.8+hit*.81,0,1)
    tail=9*sin(clock*3.5-.88)+.56*lean+12*wind-26*slam+17*hit
    root=Transform2D.IDENTITY
    oval(Vector2(0,2),Vector2(119-20*jump,13),Color(0,0,0,.31-.11*jump))
    # Rotate around the centre of mass and settle the drum on its rim.
    if n.dead:
        var f:=dying_roll
        var bounce:=arc((dying-.42)/.19)
        root=pose_at(V,79*f-9*bounce)
        root.origin=Vector2(32*f,-104*f-30*arc(dying/.42)-12*bounce)-root.basis_xform(Vector2(0,-173*f))
    body()
    cords()
    if not n.dead:effects()
    elif dying>.42:
        root=Transform2D.IDENTITY
        glints(Vector2(42,-20),(dying-.42)/.27,BRASS,74)
    n.draw_set_transform(V)

func body():
    tex=BODY
    var coat:=Vector2(shift*.36+3.6*sin(clock*1.75),-69+bob*.48-19*jump+2.4*sin(clock*3.5+.62))
    for i in 2:
        var s:float=i*2-1
        var raised:float=lift*(.5+.5*s*roll_side) if kind.begins_with("roll_") else (lift if i==0 else 0.0)
        var foot:=Vector2(s*36+shift*.09,-2-raised-41*jump)
        foot.x+=s*jump*12
        soles[i]=foot
        var ankle:=foot+Vector2(6,-29)
        bone(Rect2(913,352,168,490),Vector2(996,413),Vector2(996,777),coat+Vector2(s*22,9),ankle,.137)
        part(Rect2(),Vector2(643,1215),pose_at(foot,-raised*.64+s*jump*13),.195,WHITE,PackedVector2Array(FOOT_CUT))
    var neck:=Vector2(shift,-210+bob)
    var socket:=neck+Vector2(0,58).rotated(deg_to_rad(lean))
    bone(Rect2(913,352,168,490),Vector2(996,416),Vector2(996,775),socket,coat+Vector2(0,-4),.245)
    part(Rect2(),Vector2(258,1054),pose_at(coat,lean*.36),.232,WHITE,PackedVector2Array(COAT_CUT))
    head_pose=pose_at(neck,lean,1.0+tilt-.075*absf(lean)/20,1.0-.044*slam)
    mounts[0]=head_pose*Vector2(-93,3)
    mounts[1]=head_pose*Vector2(98,3)
    part(Rect2(),Vector2(852,972),head_pose*pose_at(Vector2(44,-70),-13+tail),.236,WHITE,PackedVector2Array(RIBBON_CUT))
    part(Rect2(),Vector2(388,425),head_pose,.254,WHITE,PackedVector2Array(HEAD_CUT))
    part(Rect2(),Vector2(994,251),head_pose*pose_at(Vector2(-6,-78),3*sin(clock*3.5-.42)-6*slam),.294,WHITE,PackedVector2Array(CREST_CUT))
    tex=FACE
    for i in 2:
        var side:float=i*2-1
        part(Rect2(903,962,202,292),Vector2(997,990),head_pose*pose_at(Vector2(side*76,22),side*10+tail*.86),.161)
    expression()
    studs()

func expression():
    var f:=head_pose*pose_at(Vector2(-12+tilt*80,-8+2*breath+6*slam),0,1-.6*absf(tilt),1)
    var blink:=pulse(fmod(clock,3.97),.0,.062,.075,.145)
    var surprise:=soft((startled-.30)/.43)
    var squeeze:=maxf(blink,arc(surprise))
    var shout:=pulse(u,.32,.78,1.09,1.56) if kind in ["opening","thunder","roll_red","roll_blue"] else 0.0
    var strain:=minf(1,tug)+.35*wind if kind=="muffle" else 0.0
    for i in 2:
        var s:float=i*2-1
        part(Rect2(145,1016,232,215),Vector2(260,1110),f*pose_at(Vector2(s*44,8),-s*4,s,1),.091)
        var pos:=Vector2(s*23,-13-3*surprise)
        var h:=maxf(.075,(1-squeeze)*(1-.8*strain)*(1-.93*dying_roll))
        if h<.17:
            var middle:=f*(pos+Vector2(-s*9,3))
            line(f*(pos+Vector2(s*12,-5)),middle,DARK,4.1)
            line(middle,f*(pos+Vector2(s*10,7)),DARK,3.2)
        elif surprise<.5:
            part(Rect2(51,796,386,209),Vector2(239,904),f*pose_at(pos,3*s,s,h),.098)
        else:
            part(Rect2(442,789,222,221),Vector2(552,899),f*pose_at(pos,0,1,h),.154)
        var brow:=f*pose_at(pos+Vector2(0,-13-10*surprise+5*strain+3*slam+i*3*breath),s*(4-36*surprise-8*strain),s,1)
        part(Rect2(),Vector2(939,887),brow,.099,WHITE,PackedVector2Array(BROW_CUT))
    var mouth:=f*pose_at(Vector2(0,25+2*breath),-4+4*breath,1.0,1.0+.14*breath)
    if surprise>=.5 or dying_roll>.25:
        part(Rect2(915,562,188,213),Vector2(1009,670),mouth*pose_at(V,0,1+.55*strain,maxf(.25,.94-.54*strain+.23*slam)),.166)
    elif shout>.56:
        part(Rect2(472,530,377,248),Vector2(651,649),mouth*pose_at(V,0,1,.65+.39*shout),.171)
    else:
        part(Rect2(49,539,376,227),Vector2(235,661),mouth*pose_at(V,0,1,1-.55*arc(surprise)),.17)

func polar_band(i:int,total:int,outer:float)->Vector2:
    var angle:=deg_to_rad(151-122*(float(i)+.5)/total)
    return head_pose*(Vector2(-11,0)+Vector2(cos(angle)*(72+outer),sin(angle)*(81+outer)))

func studs():
    if n.conceal or n.goal<=0:return
    # Replace the bottom section of the brass rim with inset lamp sockets.
    # In larger parties split them into two arcs, leaving the face clear.
    var rows:=2 if n.goal>14 else 1
    for j in n.extra_hits:
        var mark:=polar_band(1+j*2,5,25)
        dot(mark,12,DARK)
        dot(mark,9,Color("ff694c"))
        ring(mark,7,IVORY,1.8)
    var done:int=n.goal-n.remaining
    var index:=0
    for row in rows:
        var count:int=n.goal if rows==1 else (ceili(n.goal*.5) if row==0 else floori(n.goal*.5))
        var outer:float=0 if rows==1 else (-4 if row==0 else 9)
        var r:=minf(9.6,68.0/count) if rows==1 else minf(5.8,64.0/count)
        var path:=PackedVector2Array()
        for j in 49:path.append(polar_band(j,49,outer))
        n.draw_set_transform_matrix(root)
        n.draw_polyline(path,Color("542239"),r*2+6,true)
        for j in count:
            var p:=polar_band(j,count,outer)
            var lit:=index<done
            var flash:=1.0-soft(n.lit_age/.27) if index==done-1 else 0.0
            var size:=r*(1+.21*flash)
            if lit:dot(p,size*1.53,Color(GOLD,.21))
            if n.previewing and index==done-1:ring(p,size+4,IVORY,1.9)
            dot(p,size+1.6,DARK)
            dot(p,size,BRASS if lit else Color("ac8970"))
            n.draw_set_transform_matrix(root)
            n.draw_arc(p,size-.5,-2.8,-.64,14,Color("fff0aa"),1.5,true)
            dot(p,size*.80,Color("ffdf49") if lit else Color("23192d"))
            if lit:
                dot(p-Vector2(1.4,1.4),size*.46,IVORY)
                if flash>0:glints(p,n.lit_age/.27,GOLD,17)
            index+=1
# A hanging cord takes up slack between the two moving eyelets. Solve the
# quadratic bow against a target length and space the braid by distance.
func braid(a:Vector2,b:Vector2,length:float,bias:float,side:int):
    var low:=0.0
    var high:=maxf(length,1)*1.8
    var gravity:=Vector2(bias,1).normalized()
    var mid:=(a+b)*.5
    for k in 8:
        var h:=(low+high)*.5
        var control:=mid+gravity*h
        var dist:=0.0
        var last:=a
        for j in range(1,10):
            var pt:=a.bezier_interpolate(a.lerp(control,.666667),b.lerp(control,.666667),b,j/9.0)
            dist+=last.distance_to(pt)
            last=pt
        if dist<length:low=h
        else:high=h
    var pts:=PackedVector2Array()
    var ctrl:=mid+gravity*low
    for i in 31:
        var t:=i/30.0
        pts.append(a.lerp(ctrl,t).lerp(ctrl.lerp(b,t),t))
    n.draw_set_transform_matrix(root)
    n.draw_polyline(pts,DARK,8.3,true)
    n.draw_polyline(pts,Color("ba6333"),5.2,true)
    var next:=1.0
    var travelled:=0.0
    for j in range(1,pts.size()):
        var delta:=pts[j]-pts[j-1]
        var size:=delta.length()
        var dir:=delta.normalized()
        while next<=travelled+size:
            var p:=pts[j-1]+dir*(next-travelled)
            var cross:=Vector2(-dir.y,dir.x)*1.65
            line(p-cross-dir,p+cross+dir,Color("ffce61") if side==0 else Color("ffe9a3"),2.3)
            next+=5.5
        travelled+=size

func glow(p:Vector2,i:int,amount:float):
    if amount<=.005:return
    var col:Color=BEAD[i]
    var t:=fmod(clock*1.26,1.0)
    for j in 7:dot(p,25+j*2.5,Color(col,.065*amount))
    ring(p,24.5,Color(IVORY,amount),2.7)
    ring(p,28+14*t,Color(col,amount*(1-t)),3.2)
    for j in 3:
        var pt:=p+Vector2.from_angle(j*TAU/3+clock*1.6)*32
        dot(pt,1.9,Color(IVORY,amount))

# Inertia of the free bead follows movement of its own eyelet. Sample once
# per actor clock, even if the canvas redraws twice on a contact frame.
func _follow_mounts():
    var dt:float=clock-_swing_clock
    if _swing_clock>=0 and dt>0.0 and dt<.12 and not n.dead:
        for i in 2:
            var delta:Vector2=mounts[i]-_prior_mounts[i]
            var impulse:float=(-delta.x+.28*(2*i-1)*delta.y)/109.
            _swing_offset[i]=clampf(_swing_offset[i]+impulse,-.62,.62)
            _swing_speed[i]+=clampf(impulse*3.5,-2.0,2.0)
        # Analytic damped pendulum. No frame-rate-dependent integration.
        var decay:=exp(-5.5*dt)
        var cs:=cos(13.5*dt)
        var sn:=sin(13.5*dt)
        var prev:=_swing_offset
        _swing_offset=(prev*cs+_swing_speed*(sn/13.5))*decay
        _swing_speed=(_swing_speed*cs-prev*(13.5*sn))*decay
    elif dt>=.12:
        _swing_offset=Vector2.ZERO
        _swing_speed=Vector2.ZERO
    _swing_clock=clock
    _prior_mounts=PackedVector2Array(mounts).duplicate()

func cords():
    _follow_mounts()
    tex=FACE
    var old:=root
    var tie_local:=Vector2(0,112-26*tug+12*slam+4*sin(clock*4))
    tie=root*(head_pose*tie_local)
    var rings:=[Vector2.ZERO,Vector2.ZERO]
    var angles:=[0.0,0.0]
    var tension:=[0.0,0.0]
    var ends:=[Vector2.ZERO,Vector2.ZERO]
    for i in 2:
        var s:float=i*2-1
        var lag:=sin(clock*3.5-.93+i*.61)
        var anchor_local:=Vector2(-93 if i==0 else 98,3)
        var swing:=deg_to_rad(s*(33+9*sin(clock*2.1+i))+.21*tail+12*lag)+_swing_offset[i]*(1-knot)
        var free:=anchor_local+Vector2(sin(swing),cos(swing))*109
        var tap_time:float=n.side_age[i]
        var flick:=pulse(tap_time,0,.087,.102,.273)
        var take:=Strike.strike(u,.72 if kind=="thunder" else (.55 if kind=="opening" else .43),2.06,.067,.90)
        var rebound:=sin(PI*smoothstep(1.0,1.31,u))
        var active:bool=(i==0 and kind in ["opening","roll_red"]) or (i==1 and kind=="roll_blue") or kind=="thunder"
        var hand_weight:=1.0
        if kind in ["roll_red","roll_blue"]:
            hand_weight=(1+roll_side*s)*.5
            active=hand_weight>.001
            free+=Vector2(s*14*slam,-29*slam+13*loose)*(1.0-hand_weight)
        if active:
            take*=hand_weight
            var raise:=smoothstep(0,.62 if kind=="thunder" else .4,u)*(1-smoothstep(1.05,1.72,u))
            free=free.lerp(anchor_local+Vector2(s*89,-74 if kind=="thunder" else -43),raise*hand_weight)
            free=free.lerp(Vector2(-59 if i==0 else 63,22),take)
            free.y-=48*arc(take)
            free+=Vector2(s*11,-14)*rebound*hand_weight
            tension[i]=take
        elif kind=="opening":
            free+=Vector2(s*13*slam,-28*slam+16*loose)
        if kind=="unwind":
            free=free.lerp(anchor_local+Vector2(s*98,-22),slam)
            free+=Vector2(0,22*loose)
        free=free.lerp(Vector2(-60 if i==0 else 63,18),flick)
        free.y-=28*arc(flick)
        var tied:=tie_local+Vector2(-s*(29+11*tug)+7*lag,36+12*tug-13*loose)
        var pos:=free.lerp(tied,knot)
        pos+=Vector2(-s*19,-35)*arc(knot)
        if n.releasing:pos.y-=67*arc(n.knot_age/.44)
        var ball:Vector2=old*(head_pose*pos)
        mounts[i]=old*mounts[i]
        if n.dead:
            var t:=soft((dying-.18-.05*i)/.35)
            var bounce:=arc((dying-.53-.05*i)/.21)
            var floor_pos:=Vector2(50+s*101,-21)
            ball=ball.lerp(floor_pos,t)+Vector2(17*s*bounce,-24*bounce)
        balls[i]=ball
        var palm:Vector2=mounts[i].lerp(tie,knot)
        var toward:Vector2=(palm-ball).normalized()
        if toward.length_squared()<.1:toward=Vector2.UP
        var angle:=Vector2.UP.angle_to(toward)+.12*lag*(1-knot)
        angles[i]=rad_to_deg(angle)
        rings[i]=ball+Vector2.UP.rotated(angle)*23
        ends[i]=rings[i].lerp(tie,knot)
    root=Transform2D.IDENTITY
    for i in 2:
        var s:float=i*2-1
        var dist:float=mounts[i].distance_to(ends[i])
        var length:float=lerpf(93,dist+5,knot)
        if n.dead:length=lerpf(length,dist+4,dying_roll)
        braid(mounts[i],ends[i],length,s*.22+.25*sin(clock*3.5+i)+.65*_swing_offset[i],i)
        if knot>.001:
            braid(ends[i],rings[i],ends[i].distance_to(rings[i])+knot*3,s*.45,i)
    if knot>.02:
        var size:=.18*soft(knot*1.45)
        part(Rect2(387,1039,488,183),Vector2(625,1136),pose_at(tie,5*breath+lean*.5,1-.12*tug,1+.24*tug),size)
    for i in 2:
        var p:Vector2=balls[i]
        if not n.dead:glow(p,i,n.show_lights[i])
        part(Rect2(144 if i==0 else 650,0,456,529),Vector2(373 if i==0 else 881,307),pose_at(p,angles[i]),.094)
        if n.side_age[i]>=.085 and not n.dead:
            glints(p,(n.side_age[i]-.085)/.19,BEAD[i],28)
        if tension[i]>.91 and knot<.1 and not n.dead:ring(p,24,Color(IVORY,.69),2)
    if n.tangled and n.knot_age>.30 and not n.dead:
        glints(tie,(n.knot_age-.30)/.32,GOLD,57)
    if n.releasing and not n.dead:glints(tie,n.knot_age/.39,GOLD,56)
    root=old

func effects():
    root=Transform2D.IDENTITY
    var centre:=head_pose*Vector2(-12,12)
    # Anticipation and the travelling pressure front reach the target on
    # the same frame as native damage. A tangled finish has a little puff.
    var heavy:=kind=="thunder"
    var weak:=kind=="muffle"
    var progress:float=n.phase()
    var start:=.16 if n.beat_no>1 else .80
    if kind!="idle" and kind!="unwind" and progress>start and progress<1.0:
        var q:=Strike.flight(progress,start)
        for target in n.targets:
            var end:Vector2=target+Vector2(76,1)
            var dir:Vector2=(end-centre).normalized()
            var p:=centre.lerp(end,q)
            var radius:=92.0 if heavy else (15.0 if weak else 36.0)
            for j in (1 if weak else 3):
                var col:=Color(IVORY if j==0 else (RED if j==1 else BLUE),.75*arc(q))
                n.draw_set_transform(V)
                n.draw_arc(p-dir*(radius+j*16),radius,dir.angle()-.92,dir.angle()+.92,28,col,5-j,true)
    var t:float=n.contact_age
    if t>.62:return
    var k:String=n.contact_kind
    var color:=BLUE if k=="roll_blue" else RED
    if k=="unwind":
        glints(centre,t/.42,GOLD,112)
        return
    if k=="muffle":
        for i in 7:
            var f:=clampf(t/.37,0,1)
            var p:=tie+Vector2((i-3)*9*f,-38*f+6*sin(i*4.0))
            dot(p,3+5*f,Color("d8c4a9",.61*(1-f)))
        return
    if k=="thunder":
        for j in 3:
            var f:=clampf((t-j*.053)/.44,0,1)
            if f<=0 or f>=1:continue
            var col:Color=[GOLD,RED,BLUE][j]
            ring(centre,83+147*soft(f),Color(col,.83*(1-f)),4.4-2*f)
        glints(centre,t/.4,GOLD,143)
    else:
        glints(balls[1 if k=="roll_blue" else 0],t/.24,color,46)
    for target in n.strikes:
        var end:Vector2=target+Vector2(76,1)
        var f:=clampf(t/.29,0,1)
        if f<1:
            ring(end,22+57*f,Color(GOLD if k=="thunder" else color,1-f),3)
            glints(end,f,IVORY,57)
