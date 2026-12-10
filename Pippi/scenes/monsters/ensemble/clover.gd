extends "res://Pippi/scenes/monsters/ensemble/defeat_puppet.gd"

const PORTRAIT = preload("res://Pippi/images/card_portraits/big/harumachi_clover.png")
const ANGLES = [-48.0,57.0,129.0,-131.0]
const CUTOUT = [Vector2(151,1081),Vector2(161,1039),Vector2(174,1022),Vector2(171,1017),
    Vector2(182,969),Vector2(210,943),Vector2(241,945),Vector2(253,916),Vector2(282,907),
    Vector2(378,920),Vector2(415,939),Vector2(422,982),Vector2(493,950),Vector2(532,959),
    Vector2(543,977),Vector2(542,999),Vector2(563,1008),Vector2(566,1036),Vector2(550,1107),
    Vector2(513,1097),Vector2(486,1108),Vector2(453,1126),Vector2(440,1121),Vector2(392,1135),
    Vector2(254,1119),Vector2(275,1092),Vector2(232,1110),Vector2(206,1088),Vector2(221,1110),
    Vector2(179,1108),Vector2(167,1085)]

func portrait(frame: Transform2D) -> void:
    var uv:=PackedVector2Array()
    for p in CUTOUT:
        var q: Vector2=(p-Vector2(365,1019)).rotated(-.105)
        uv.append((Vector2(509,283)+q*1.47)/PORTRAIT.get_size())
    n.draw_set_transform_matrix(root*frame*pose_at(Vector2(-344,-1208)*.244,0,.244,.244))
    n.draw_polygon(PackedVector2Array(CUTOUT),PackedColorArray([Color(1,.91,.85,.79)]),uv,PORTRAIT)

func leaf(i: int,at: Vector2,angle: float,s: float,alpha: float) -> void:
    var color:=Color(1,1,1,alpha)
    if i%2==0:
        part(Rect2(108,2,489,393),Vector2(354,385),pose_at(at,angle),s,color)
    else:
        part(Rect2(679,3,478,384),Vector2(907,376),pose_at(at,angle),s,color)

func paint() -> void:
    var charge: float=1.0 if n.intent=="FINALE_MOVE" else 0.0
    var fold:=soft((u-.94)/.88) if kind=="wither" else 0.0
    var heavy:=kind in ["finale","finale_back"]
    var strike:=kind in ["leap","hop","hop_back","finale","finale_back"]
    var side: float=1.0 if kind in ["hop_back","finale_back"] else -1.0
    var power:=1.6 if heavy else 1.0
    if kind in ["hop_back","finale_back"]:side=lerpf(-1,1,n.transfer(n.phase()))
    var lash:=Strike.strike(u,.72 if heavy else .63,1.73,.06,.94) if strike else 0.0
    var coil:=recoil*(1.28 if heavy else 1.0) if strike else 0.0
    var bloom:=pulse(u,.15,.94,1.28,2.0) if kind=="wind" else 0.0
    var sway:=sin(clock*2.45+.2)
    var bottom:=Vector2(3,-65)
    var face:=Vector2(8*sway-8+side*(lash*64-coil*29)*power-44*fold,
        -146+4*breath+coil*28-lash*13-bloom*19+fold*117)
    var tilt:=4*sway+side*(lash*29-coil*18)+fold*(-84)
    var flex:=Vector2(20*sway-9-side*power*42*lash,-114+coil*45+fold*48)
    # A flower does not have legs to stumble on. It loses turgor in the
    # crown first, kinks at two nodes, rests against the planted plaque,
    # then its attached leaves fold down and stop.
    var kink:=defeat_phase(.061,.328)
    var droop:=defeat_phase(.146,.559)
    var kink_second:=defeat_phase(.29,.562)
    var hinge_d:=maxf(kink*.85,kink_second)
    face+=Vector2(-33,-19)*lift_d(.006,.167)-Vector2(21,5)*lift_d(.147,.333)
    face=face.lerp(Vector2(58,-44),droop)+Vector2(2,-5)*lift_d(.558,.661)
    tilt+=-25*lift_d(.025,.196)+78*kink_second
    flex=flex.lerp(Vector2(-22,-98),kink).lerp(Vector2(18,-87),kink_second)
    var path:=PackedVector2Array()
    for j in 33:
        var t:=float(j)/32
        var point:=bottom.lerp(flex,t).lerp(flex.lerp(face,t),t)
        var joint:=Vector2(8,-86)+Vector2(-16,-10)*lift_d(.201,.391)
        var buckled:=bottom.bezier_interpolate(Vector2(4,-92),Vector2(-11,-89),joint,clampf(t/.48,0,1)) if t<.48 else joint.bezier_interpolate(Vector2(34,-80),face+Vector2(-31,-12),face,(t-.48)/.52)
        path.append(point.lerp(buckled,hinge_d))
    strip(path,Rect2(889,402,56,420),8.0,true)
    var frame:=pose_at(Vector2(0,2),1.6*breath+2.5*coil-3*lash)
    part(Rect2(35,834,622,394),Vector2(344,1208),frame,.244)
    portrait(frame)
    var count: int=4 if n.count<0 else n.count
    for i in 4:
        var a: float=ANGLES[i]+tilt+5*sin(clock*3.4+i*1.8)+side*coil*12
        var base:=face+Vector2.UP.rotated(deg_to_rad(a))*13
        var scale:=.172+.005*sin(clock*3+i)+bloom*.028+charge*.008
        if i<count:
            if n.dead:
                var sign_x:float=-1. if i in [0,3] else 1.
                var buckle:=defeat_phase(.066+.037*i,.22+.059*i)
                if i%2==0:
                    # The top/rear leaves remain attached to the crown.
                    # Curve downwards around their root and stay there.
                    var tip_sag:=Vector2(0,28).rotated(deg_to_rad(sign_x*38.))
                    var stalk:=base+tip_sag*.27*buckle
                    var local_root:=root
                    root=root*pose_at(stalk,12*sign_x*buckle,1-.23*buckle,1-.24*buckle)
                    leaf(i,V,lerpf(a,154. if i==0 else 195.,buckle),scale,1.)
                    root=local_root
                else:
                    var take:float=.21 if i==1 else .335
                    var flutter:=clampf((dying-take)/(.405-.031*i),0.,1.)
                    var target:=Vector2(-94,-12) if i==1 else Vector2(107,-11)
                    var drift:=base.lerp(target,pow(flutter,1.24))+Vector2(26*sin(flutter*TAU+PI)*sin(flutter*PI),-(21+6*i)*sin(PI*flutter))
                    var roll:=a+sign_x*(137*flutter+31*sin(flutter*TAU))+sign_x*32*buckle
                    var local_root:=root
                    var foreshort:=maxf(.21,absf(cos(PI*flutter*1.17)))
                    root=root*pose_at(drift,sign_x*8*sin(PI*flutter),1.,foreshort)
                    leaf(i,V,roll,scale*(1.-.19*flutter),1.)
                    root=local_root
            else:
                leaf(i,base,a,scale,1)
        elif i==n.lost-1 and n.lost_age<.78:
            var t: float=n.lost_age/.78
            var sign_x: float=-1 if i in [0,3] else 1
            var start:=face+Vector2.UP.rotated(deg_to_rad(a))*44
            var at:=start.lerp(Vector2(99*sign_x,-12),t)+Vector2(sign_x*20*sin(TAU*t),-44*arc(t))
            var turn:=a+sign_x*(170*t+16*sin(9*t))
            var opacity:=1.0-soft((t-.48)/.52)
            leaf(i,at-Vector2.UP.rotated(deg_to_rad(turn))*31*(1-.55*t),turn,scale*(1-.55*t),opacity)
            glints(at,t,Color("d7ff85"),24)
    if (charge>0 or bloom>0 or heavy) and not n.masked_intent and count>0 and (not n.dead or dying<=.001):
        for j in 9:
            var p:=fmod(clock*.9+j*.271,1.0)
            var pt:=face+Vector2.from_angle(j*TAU/9+clock*.6)*(47+33*p)
            dot(pt,2+2*arc(p),Color(GOLD,arc(p)))
    var bow:=face+Vector2(0,27).rotated(deg_to_rad(tilt*.73*droop))
    bow=bow.lerp(Vector2(46,-17),defeat_phase(.362,.662))+Vector2(-7,-13)*lift_d(.185,.389)
    part(Rect2(723,840,437,412),Vector2(935,943),pose_at(bow,tilt*.6+6*breath-29*defeat_phase(.43,.663)),.093)
    var face_pose:=pose_at(face,tilt,1+.09*coil,1-.12*coil+.06*bloom)
    part(Rect2(156,430,435,375),Vector2(370,608),face_pose,.204)
    death_face(6,Rect2(156,430,435,375),Vector2(370,608),face_pose,.204,.045,.171)
    art_bit(Rect2(240,0,80,48),pose_at(Vector2(9,-87),15),Vector2(12,17),hinge_d)
    anchor=face+Vector2(-24,-4)
    var shot:float=n.phase()
    if (not n.dead or dying<=.001) and strike and shot>(.41 if n.beat_no==1 else .05) and shot<=1 and not n.targets.is_empty():
        var f:=Strike.rush(shot,.68 if n.beat_no==1 else .16)
        var p:=anchor.lerp(n.targets[0]+Vector2(85,-4),f)+Vector2(0,side*76*arc(f))
        for j in 4:
            var axis:=Vector2.from_angle(j*PI*.5+f*6)
            oval(p+axis*9*power,Vector2(10,6)*power,Color("c9f564"),rad_to_deg(axis.angle()))
        dot(p,5*power,IVORY)
