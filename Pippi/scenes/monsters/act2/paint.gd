extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

const RED:=Color("ff354e")
const LEAF:=Color("9ce251")
const LEMON:=Color("ffde36")
const MINT:=Color("78f9cf")
const LILAC:=Color("c79cff")
const BLUE:=Color("53ccff")
var d:=0.0
var back:=0.0
var go:=0.0
var kick:=0.0
var wind:=0.0
var sway:=0.0
var squash:=0.0
var fade_out:=0.0
var accent:=WHITE

# Atlas-space joints are measured on a 512 unit square. Individual pieces
# keep their original resolution. Optional outlines separate nested parts.
func piece(bounds:Rect2,pivot:Vector2,at:Vector2,s:float,angle:=0.0,x:=1.0,y:=1.0,tint:=WHITE,outline:=PackedVector2Array()):
    var k:=tex.get_width()/512.0
    var poly:=PackedVector2Array()
    for p in outline:poly.append(p*k)
    part(Rect2(bounds.position*k,bounds.size*k),pivot*k,pose_at(at,angle,x,y),s/k,tint,poly)

func poly(v:Array)->PackedVector2Array:
    var a:=PackedVector2Array()
    for i in range(0,v.size(),2):a.append(Vector2(v[i],v[i+1]))
    return a

func alpha(c:Color,a:float)->Color:return Color(c,clampf(a,0,1))
func spin(p:Vector2,deg:float)->Vector2:return p.rotated(deg_to_rad(deg))
func shadow(w:float):
    oval(V,Vector2(w,10),Color(0,0,0,.25))
    oval(V,Vector2(w*.64,6),Color(0,0,0,.21))

func draw_frame(actor):
    n=actor
    tex=n.texture
    root=Transform2D.IDENTITY
    clock=n.clock+n.offset+(.97 if n.alt else 0.0)
    u=n.phase()
    kind=n.motion
    d=n.death_age
    var response:=recoil_transform(n.hit_age,1.0-smoothstep(0,.14,d))
    back=smoothstep(1.01,1.92,u)
    go=smoothstep(.30,.98,u)*(1-back)
    kick=pulse(u,.73,1,1.08,1.49)
    wind=pulse(u,.0,.32,.40,.87)
    breath=sin(clock*3.05)
    sway=sin(clock*1.75)
    if kind in ["run","dive","roll","drop","rain","one","accent","boom","beat","grow","press","tap","solo","rise","dig"]:
        var quick:=kind in ["beat","rain","one","tap","solo"]
        if kind in ["beat","accent","tap"]:u=n.stroke(u,.46)
        wind=Strike.wind(u,.38 if quick else .56,.48 if quick else .67)
        go=Strike.strike(u,.55 if quick else .71,1.65 if quick else 1.88)
        kick=.48*go+.68*Strike.settle(u)
        back=Strike.retreat(u)
    squash=.023*breath-.075*hit-.11*kick
    fade_out=smoothstep(.18,.91,d)
    accent={"cherry":RED,"orange":GOLD,"banana":LEMON,"giant":Color("ff7454"),"roll_grub":GOLD,
        "key_x":BLUE,"key_z":ROSE,"ghost":MINT if n.pending else LILAC}[n.species]
    root=response
    match n.species:
        "cherry":cherry()
        "orange":orange()
        "banana":banana()
        "giant":giant()
        "roll_grub":grub()
        "key_z","key_x":keycap()
        "ghost":ghost()
    root=Transform2D.IDENTITY
    if hit>.01:ring(response*n.marker,57+21*(1-hit),alpha(IVORY,.6*hit),3)
    if n.dead:
        if d<.46:glints(n.marker,d/.46,accent,78)
    else:contacts()
    n.draw_set_transform(V)

func contacts():
    var t:float=n.echo_age/.36
    if t>=1:return
    var k:String=n.echo
    if k in ["climb","lift","ripen","fade","release"]:
        ring(n.marker,62+45*soft(t),alpha(accent,.78*(1-t)),3)
        glints(n.marker,t,accent,92)
        if k!="release" or not n.alt:return
    for dest in n.echo_targets:
        var p:Vector2=dest if k=="release" else dest+Vector2(36,0)
        ring(p,17+52*soft(t),alpha(accent,.84*(1-t)),4)
        glints(p,t,accent,54)
        if k in ["rain","one","roll","drop","run","dive"]:
            for j in 8:
                var f:=Vector2.from_angle(j*TAU/8)
                dot(p+f*(29+43*t)+Vector2(0,65*t*t),6*(1-t),alpha(accent,1-t))
        if k in ["boom","accent","beat"]:
            ring(p,18+78*t,alpha(IVORY,.72*(1-t)),6*(1-t)+.1)

func goal()->Vector2:
    return n.targets[0]+Vector2(36,0) if n.targets.size()>0 else Vector2(-645,-120)

func streak(a:Vector2,b:Vector2,c:Color,w:float):
    if a.distance_to(b)<1:return
    line(a,b,alpha(c,.22),w*2.6)
    line(a,b,c,w)
    line(a,b,alpha(IVORY,c.a*.75),w*.28)

func tether(a:Vector2,b:Vector2):
    var f:=1.0 if n.paired else 1-smoothstep(0,.27,n.loss_age)
    if f<=0 or n.dead or b==V:return
    var end:=a.lerp(b,f)
    var bend:=Vector2(0,-27-6*sway)
    var prev:=a
    for j in range(1,25):
        var t:=j/24.0
        var p:=a.lerp(end,t)+bend*arc(t)
        line(prev,p,alpha(INK,.92*f),8)
        line(prev,p,alpha(RED,f),4)
        prev=p
    for j in 3:
        var t:=fmod(n.clock*.72+j/3.0,1)
        var p:=a.lerp(end,t)+bend*arc(t)
        var v:=(end-a).normalized()
        line(p-v*7+v.orthogonal()*5,p,alpha(IVORY,f),2.7)
        line(p-v*7-v.orthogonal()*5,p,alpha(IVORY,f),2.7)

func cherry():
    var dive:=kind=="dive"
    var running:=kind=="run"
    var body_u:float=n.body_phase(u)
    var t:=Strike.drive(body_u,.72,1.73) if dive or running else 0.0
    if dive:back=Strike.retreat(body_u)
    var end:=goal()+Vector2(33,-14)
    var jump:=arc(t)*(1-back)+arc(back)*.70
    var flip:=(-1.0 if n.step==2 else 1.0)
    var p:=Vector2((46 if dive else 28)*wind+80*d,-81+5*breath-100*arc(d/.73)+90*fade_out)
    if dive:
        p=p.lerp(end,t*(1-back))+Vector2(0,-flip*jump*(36 if n.step==2 else 99))
        if n.beat_no>1 and u<1:
            # The cherry swings past and back on the tether, never resetting
            # to the stem between hits.
            p+=Vector2(96*arc(u),flip*84*sin(TAU*u))
        # Trails lengthen with the distance covered in the most recent 32 ms.
        var prev:=Strike.drive(body_u-.094,.72,1.73)
        var speed:=clampf((t-prev)*4.4,0,1)
        if speed>.01:
            var trail:=(Vector2(0,-81)-end)*(t-prev)
            trail.y+=flip*(arc(t)-arc(prev))*(36 if n.step==2 else 99)
            for j in 3:
                var edge:=p+trail.normalized()*58+Vector2(0,16*j-16)
                streak(edge,edge+trail*(.72+.13*j),alpha(RED,.60*speed),4)
    elif running:
        p+=Vector2(-53*go,-30*jump)
        shock(p,RED,19)
    var rot:=5*sway-25*wind-32*kick*flip+hit*17+310*d
    var s:=1-.83*fade_out
    var stem:=p+spin(Vector2(-6,-49)*s,rot)
    n.marker=p
    tether(stem,n.link_point())
    shadow(62*(1-.6*go))
    for j in [-1,1]:
        var stride:=sin(clock*14)*go if running else 0.0
        piece(Rect2(103,398,91,103),Vector2(166,415),p+spin(Vector2(j*29+stride*j*12,44-abs(stride)*9)*s,rot),.43*s,rot+stride*j*47+go*24,1 if j<0 else -1)
    var stem_poly:=poly([4,255,270,255,270,353,121,350,84,385,54,440,68,506,2,506])
    piece(Rect2(),Vector2(39,478),stem,.37*s,rot-8+8*sin(clock*2.6)-26*hit+19*wind+17*kick+19*Strike.settle(u)*float(dive),1,1,WHITE,stem_poly)
    ring(p,66*s,alpha(RED,.45+.2*breath),4)
    piece(Rect2(6,7,247,248),Vector2(130,133),p,.525*s,rot,1-squash,1+squash)

func orange():
    var dropping:=kind=="drop"
    var t:=Strike.drive(u,.69 if dropping else .67,1.97)
    var rolling:=kind=="roll"
    var altitude:float=n.height*54
    var p:=Vector2(16*wind+125*d,-95-altitude+3*breath+93*fade_out-65*arc(d/.72))
    var rot:=6*sway+17*hit+420*d
    if rolling or dropping:
        var dest:=goal()+Vector2(25,0)
        if rolling:dest=Vector2(maxf(dest.x,-246),-84)
        p+=Vector2(45*wind,0)
        p=p.lerp(dest,t*(1-back))
        if rolling and u>.68 and u<1.13:
            for q in n.targets:
                var speed:=Strike.rush(u,.70)
                var bead:=Vector2(-195,-72).lerp(q,speed)
                if u<1:
                    streak(bead,bead+Vector2(81,9),alpha(IVORY,.74),7)
                    dot(bead,19,IVORY)
        # Rise early. The fall has its greatest downward speed at the floor.
        var lift:=0.0
        if dropping:
            var rise:=clampf(u/.665,0,1)
            lift=237*(1-(1-rise)*(1-rise))*(1-Strike.drive(u,.665,2.0))
            if u<1:lift*=smoothstep(0,.25,u)
        else:lift=17*arc(t)
        p.y-=lift+arc(back)*74
        rot+=(-310 if dropping else -710)*t*(1-back)
        if u>1:rot-=20*Strike.settle(u)
    shadow(69)
    for j in 5:
        var a:=j*.86+clock*1.3
        var x:float=(j-2)*28.0
        var y:float=-15-abs(j-2)*3+3*sin(a)-altitude*(1-abs(j-2)*.25)
        if rolling:x-=sin(u*7+j)*12*go
        piece(Rect2(320,383,126,125),Vector2(383,445),Vector2(x+sin(4*j)*110*d,y+35*fade_out-arc(d/.56)*45),.27+.025*sin(a),a*34)
        if altitude>1:line(Vector2(x,y+12),Vector2(x,-1),alpha(IVORY,altitude/160),1.6)
    var s:=1-.89*fade_out
    var top:=p+spin(Vector2(-4,-54)*s,rot)
    n.marker=top
    piece(Rect2(254,5,258,251),Vector2(382,134),p,.53*s,rot,1-squash,1+squash)
    piece(Rect2(283,258,205,124),Vector2(380,345),top,.49*s,rot+7*breath+wind*15,1,1,WHITE if n.paired else Color(.68,.66,.7))
    if n.paired:dot(top,6,RED);ring(top,8,IVORY,2)
    if kind=="climb":glints(p,clampf(u-.5,0,1),LEAF,95)
    n.marker=top

func banana_piece(p:Vector2,s:float,rot:float):
    piece(Rect2(),Vector2(107,405),p,s,rot,1,1,WHITE,poly([0,251,76,251,97,353,246,410,246,504,0,504]))

func banana():
    var swing:=sin(clock*2.7)
    var p:=Vector2(11*swing+13*wind,-125+7*breath+10*kick-24*wind+120*fade_out)
    var rot:=5*swing+12*wind-13*kick-14*hit+45*d
    var s:=1-.85*fade_out
    n.marker=p
    shadow(74)
    var vine:=poly([263,334,363,254,507,254,511,402,456,383,405,351,343,367,267,393])
    for j in [-1,1]:
        piece(Rect2(),Vector2(294,362),p+Vector2(j*60,-9)*s,.35*s,rot+j*(54+13*breath-30*wind),j,1,WHITE,vine)
    piece(Rect2(),Vector2(254,130),p,.414*s,rot,1-squash,1+squash,WHITE,poly([0,0,512,0,512,252,311,258,248,279,112,242,0,247]))
    var hang:=p+spin(Vector2(0,69)*s,rot)
    if n.dead:
        for target in n.heroes:
            var f:=smoothstep(.02,.63,d)
            var q:=hang.lerp(target,f)+Vector2(0,-159*arc(f))
            if f<1:banana_piece(q,.31*(1-.55*f),360*f)
            if d>.54:
                var g:=clampf((d-.54)/.42,0,1)
                ring(target,48+37*g,alpha(LEMON,1-g),5)
                glints(target,g,BLUE,75)
        piece(Rect2(),Vector2(377,451),Vector2(0,-24),.38*s,0,1,1,WHITE,poly([247,468,350,385,382,357,416,360,417,398,509,442,510,510,245,510]))
        return
    var fire:=kind in ["rain","one"]
    var a:=1-smoothstep(.25,.34,u)+smoothstep(1.13,1.85,u) if fire else 1.0
    if a>.01:banana_piece(hang,.245*a,rot+28*swing)
    if fire and u<1:
        var f:=Strike.rush(u,.58 if n.beat_no==1 else .12)
        for target in n.targets:
            var q:=hang.lerp(target+Vector2(36,0),f)+Vector2(0,-(145+25*(n.step%2))*arc(f))
            if u>.25:
                var past:=Strike.rush(u-.13,.58 if n.beat_no==1 else .12)
                var tail:=hang.lerp(target+Vector2(36,0),past)+Vector2(0,-(145+25*(n.step%2))*arc(past))
                if f>.15:streak(q,tail,alpha(LEMON,.47*smoothstep(.15,.82,f)),4)
                banana_piece(q,.26*smoothstep(.25,.32,u),rot+490*f)
    if kind=="ripen":
        for j in 3:glints(p+Vector2((j-1)*55,-35),clampf(u-.55-j*.12,0,1),LEMON,47)

func shock(p:Vector2,c:Color,r:float):
    if u>=1:return
    var f:=Strike.rush(u,.61)
    if f<=0:return
    for target in n.targets:
        var q:=p.lerp(target+Vector2(36,0),f)
        oval(q,Vector2(r*.52,r),alpha(c,.50))
        for j in 3:
            var a:=q+Vector2(j*15,0)
            ring(a,r+j*4,alpha(c,1-j*.3),4)
        ring(q,r*.65,IVORY,2)

# The far shoulder sits behind the shell. Only the grip and the beater
# can cross the head. Both sockets and the two strike points follow its tilt.
func giant_joint(p:Vector2,tilt:float,s:float,x:float,y:float)->Vector2:
    return p+spin(Vector2(x*(1-squash),y*(1+squash))*s,tilt)

func giant_arm(p:Vector2,tilt:float,side:int,s:float,down:float,lift:float,active:bool,behind:bool):
    var far:=side<0
    var tint:=Color(.78,.77,.85) if far else WHITE
    var shoulder:=giant_joint(p,tilt,s,-100 if far else 76,2 if far else -4)
    var swinging:bool=kind=="boom" or (kind=="accent" and (far==(n.step!=2 or not n.paired)))
    if kind=="accent" and n.paired and n.beat_no>1 and n.phase()<1:swinging=true
    var prepare:=smoothstep(0,.58,u)*(1-smoothstep(1.08,1.80,u)) if swinging else 0.0
    var ready:=maxf(lift,prepare) if active else 0.0
    # The shoulder leads. The wrist stays cocked until the final arc.
    var lead:=Strike.strike(u,.66,1.65,.12,.98) if swinging and active else 0.0
    if kind=="accent" and n.paired and n.beat_no>1 and n.phase()<1:
        var weight:float=n.transfer(n.phase()) if far==(n.step!=2) else 1-n.transfer(n.phase())
        lead*=weight
        ready*=weight
    var elbow:=tilt+lerpf(22+43*ready if far else 9-62*ready,39 if far else 51,lead)+side*(2*breath-9*hit)
    var joint:=Vector2(393,107)
    var grip:=Vector2(462,207)
    var hand:=shoulder+spin((grip-joint)*Vector2(side,1)*.62*s,elbow)
    if behind==far:
        piece(Rect2(340,46,172,226),joint,shoulder,.62*s,elbow,side,1,tint)
    if behind:return
    if not active and n.loss_age>=.69:return
    var contact:=giant_joint(p,tilt,s,-101 if far else -27,26)
    var drift:=side*(2.5*breath+13*hit)+4*sin(clock*3.05-.6*side)*(1.0-ready)
    var start_angle:=deg_to_rad((-108+20*ready if far else -59-23*ready)+tilt+drift)
    # The shaft foreshortens near the skin. Give the wrist its fastest turn
    # here as well, so the projected tip keeps gaining speed until impact.
    var angle:=lerp_angle(start_angle,(contact-hand).angle(),wrist_turn(down,far))
    var ang:=rad_to_deg(angle)
    var reach:=lerpf(1.0,hand.distance_to(contact)/maxf(1,130*s),down)
    if active and swinging and u>.73 and u<1.13:
        # Draw a short arc swept by the tip, ending at its actual position.
        var delta:float=.030/n.TIMES[kind].x
        var prior:=giant_stroke(u-delta)
        var old_angle:=lerp_angle(start_angle,(contact-hand).angle(),wrist_turn(prior,far))
        var radius:=130*s*reach
        var opacity:=.36*clampf(absf(angle-old_angle)*1.6,0,1)
        var prev:=hand+Vector2.from_angle(old_angle)*radius
        for j in range(1,7):
            var f:=j/6.0
            var point:=hand+Vector2.from_angle(lerp_angle(old_angle,angle,f))*radius
            line(prev,point,alpha(GOLD,opacity*f),5+9*f)
            prev=point
    var loss:float=0 if active else n.loss_age/.69
    var q:=hand+Vector2(side*loss*125,loss*142-52*arc(loss))
    var mallet:=poly([1,321,302,321,435,297,509,308,508,407,335,404,126,393,79,410,47,442,3,441])
    piece(Rect2(),Vector2(100,360),q,.38*s,ang+side*235*loss,reach,side,alpha(WHITE,1-smoothstep(.60,1,loss)),mallet)
    # The atlas includes closed fingers. Draw them over the shaft at the same
    # joint so the handle enters the palm even at full extension.
    var fingers:=poly([427,191,446,181,477,188,489,198,482,225,468,238,446,235,432,222])
    piece(Rect2(),joint,shoulder,.62*s,elbow,side,1,tint,fingers)

func wrist_turn(t:float,far:bool)->float:
    return lerpf(t,t*t*t,.12 if far else .27)

func giant_stroke(t:float)->float:
    # Hold the wrist back until the very last frames of the downswing.
    var heavy:=kind=="boom"
    return Strike.strike(t,.78 if heavy else .71,1.82,.095 if heavy else .12,.78)

func drum_wave():
    # The drum and damage share the contact frame. The pressure ripple is
    # the aftershock, so the drum never emits it while the sticks are raised.
    var t:float=n.echo_age/.135
    if t>=1 or n.echo not in ["accent","boom"]:return
    for target in n.echo_targets:
        var end:Vector2=target+Vector2(36,0)
        for j in 5:
            var q:Vector2=n.marker.lerp(end,(.20+j*.16)+.13*t)
            var r:float=(40 if n.echo=="boom" else 25)+17*t+3*j
            n.draw_set_transform_matrix(root)
            n.draw_arc(q,r,PI-.85,PI+.85,18,alpha(accent,.46*(1-t)*(1-t)),3.3,true)

func giant():
    shadow(130)
    var pound:=kind in ["accent","boom"]
    var left:bool=n.step!=2 or not n.paired
    var alt_lift:float=n.raised
    if kind=="lift":alt_lift=smoothstep(.10,.96,u)
    var tilt:=2.2*sway+7*wind-6*kick+4*hit+58*fade_out
    var s:=1-.74*fade_out
    # Rock the weight onto either foot without lifting the whole barrel.
    var feet:=maxf(giant_joint(V,tilt,s,-86,110).y,giant_joint(V,tilt,s,82,110).y)
    var p:=Vector2(-12*go+12*wind+48*d,-feet-2+13*fade_out)
    n.marker=giant_joint(p,tilt,s,-65,0)
    var down:=giant_stroke(u) if pound else 0.0
    var flag:=poly([37,454,99,423,158,409,305,445,407,418,512,410,510,509,22,512])
    var far_strike:=down if left or kind=="boom" else 0.0
    var near_strike:=down if n.paired and (not left or kind=="boom") else 0.0
    if kind=="accent" and n.paired and n.beat_no>1 and n.phase()<1:
        var weight:float=n.transfer(n.phase()) if left else 1-n.transfer(n.phase())
        far_strike=down*weight
        near_strike=down*(1-weight)
    giant_arm(p,tilt,-1,s,far_strike,alt_lift,true,true)
    piece(Rect2(),Vector2(53,472),p+Vector2(71,-47)*s,.27*s,tilt+14+7*sway-23*kick,1,1,WHITE,flag)
    piece(Rect2(0,0,342,319),Vector2(163,166),p,.79*s,tilt,1-squash,1+squash)
    if kind=="accent" and n.paired and n.beat_no>1 and n.phase()<1:
        var weight:float=n.transfer(n.phase()) if left else 1-n.transfer(n.phase())
        far_strike=down*weight
        near_strike=down*(1-weight)
    giant_arm(p,tilt,-1,s,far_strike,alt_lift,true,false)
    giant_arm(p,tilt,1,s,near_strike,alt_lift,n.paired,false)
    if pound:
        var f:float=clampf(n.echo_age/.20,0,1)
        if n.landed and f<1:
            for side in [-1,1]:
                if (side<0 and not left and kind!="boom") or (side>0 and (not n.paired or (left and kind!="boom"))):continue
                var point:=giant_joint(p,tilt,s,-101 if side<0 else -27,26)
                ring(point,14+39*f,alpha(GOLD,(1-f)*(1-f)),3.6)
                glints(point,f,GOLD,48)
        drum_wave()
    if kind=="lift":
        for j in [-1,1]:
            if j==1 and not n.paired:continue
            glints(p+Vector2(-156 if j<0 else 145,-119),clampf(u-.62,0,1),GOLD,55)

func grub_wave(f:float)->float:
    if kind!="beat":return 0.0
    var head:=Strike.drive(u,0,1.52)
    return exp(-pow((1-f-head)*5,2))*(1-smoothstep(1.0,1.31,u))

func grub_offset(f:float)->Vector2:
    var stretch:float=(f-.5)*51*go if kind=="grow" else 0.0
    return Vector2(stretch+(10*wind-29*go)*(1-f),(-29*wind+10*kick)*(1-f)-19*grub_wave(f))

func grub():
    var count:float=n.segments
    var length:float=88+(count-3)*19
    var start:=Vector2(-length*.51,-70)
    var attack:=kind=="beat"
    var grow:=kind=="grow"
    var p:=start
    shadow(79+(count-3)*10)
    for i in range(ceili(count),-1,-1):
        var f:=minf(i/count,1)
        var impact:=grub_wave(f)
        var y:=sin(clock*4-f*5)*6-15*sin(f*PI)
        var x:=length*f+8*sin(clock*3-f*3)
        var a:=start+Vector2(x,y)+grub_offset(f)
        a+=Vector2((f-.5)*182*d,92*fade_out-(81+23*sin(i*6.9))*arc(d/.81))
        var s:float=(1-.77*fade_out)*(1+.13*impact)
        var tint:=Color.WHITE.lerp(Color(1.35,1.26,1.1),impact)
        var rot:float=8*sin(clock*3-i)+d*(140 if i%2 else -169)
        if i==ceili(count):
            piece(Rect2(9,317,222,194),Vector2(117,412),a,.33*s,rot)
            continue
        piece(Rect2(263,312,227,200),Vector2(415,350),a+Vector2(4,22)*s,.235*s,rot*.25+22*sin(clock*5+i*2))
        if i==0:
            p=a
            piece(Rect2(),Vector2(133,181),a,.365*s,rot+10*wind-14*kick,1-squash,1+squash,WHITE,poly([0,0,300,0,302,100,268,117,268,314,0,314]))
        else:
            piece(Rect2(270,53,242,248),Vector2(392,177),a,.264*s,rot,1,1,tint)
    n.marker=p
    # One inset per beat along the carapace. The lit one follows the hit.
    if not n.dead:
        for j in n.count:
            var f:=float(j)/maxi(1,n.count-1)
            var q:=start+Vector2(8+(length-6)*f+8*sin(clock*3-f*3),-35-13*sin(PI*f)+5*sin(clock*4-f*5))
            q+=grub_offset(f)
            var hot:bool=attack and j==n.step-1
            oval(q,Vector2(6.6,8.9),INK,-6)
            line(q+Vector2(-.5,-4),q+Vector2(.5,4),WHITE if hot else LEMON,5.6)
            if hot:ring(q,11,WHITE,2)
    if attack or grow:
        shock(p,GOLD,25 if grow else 15)
        if grow:glints(p,clampf(u-.67,0,1),GOLD,85)

func keycap():
    shadow(75)
    var fire:=kind in ["press","tap","solo"]
    # A switch bottoms out hard. The lighter X springs off sooner than Z.
    var touch:=.82 if kind=="press" else .63 if n.beat_no>1 else .78
    var down:=Strike.strike(u,touch,1.30,.075 if n.alt else .12,.66 if n.alt else .87) if fire else 0.0
    var bounce:=pulse(u,1.30,1.55,1.57,1.91)*(1.0 if n.alt else .52) if fire else 0.0
    var lift:=pulse(u,.07,.63,1.05,1.93) if kind=="release" else 0.0
    var press:float=down*34-lift*18+2*breath-4*bounce+hit*13*(1-down)
    var s:=1-.86*fade_out
    var base:=Vector2(0,-43+44*fade_out)
    piece(Rect2(2,267,255,244),Vector2(129,427),base,.58*s,0,1,1-press/87)
    var side:=1 if n.alt else -1
    var p:=Vector2(0,-110+press)+Vector2(side*227*d,-160*arc(d/.65)+162*d)
    var tilt:=side*(1.6*sway+2*down+540*d)+6*hit*(1-down)
    n.marker=p
    if lift>0:
        ring(p,81+12*lift,alpha(accent,lift*.64),3)
        if n.alt:
            for q in n.targets:
                var f:=smoothstep(.42,1,u)
                var dest:Vector2=p.lerp(q,f)
                line(dest+Vector2(-20,-6),dest+Vector2(0,9),alpha(BLUE,lift),4)
                line(dest+Vector2(0,9),dest+Vector2(20,-6),alpha(BLUE,lift),4)
    var rect:=Rect2(256,14,255,231) if n.alt else Rect2(2,14,246,231)
    var center:=Vector2(380,129) if n.alt else Vector2(124,129)
    piece(rect,center,p,.54,tilt,1+.06*down,1-.09*down,alpha(WHITE,1-smoothstep(.69,.97,d)))
    if n.dead:return
    # The finger touches first, then travels with the switch to bottom-out.
    # Keep them together through the first part of the spring return.
    var f:float=n.solo
    var wobble:=sin(clock*(23+9*f))*(1+3*f)
    var gap:=18+7*breath+13*lift+13*bounce+9*hit
    if fire:
        var raise:=smoothstep(0,touch*.59,u)
        gap=(gap+28*raise)*(1-Strike.drive(u/touch,.50,1.88)) if u<=1 else gap*smoothstep(1.21,1.66,u)
    var tip:=p+Vector2(10+wobble,-42-gap)
    var bend:float=-9+16*down+6*breath
    var joint:=tip+spin(Vector2(-6,-34),bend)
    var upper:=poly([255,244,339,245,477,377,482,413,443,427,401,407,252,315])
    var lower:=poly([417,423,437,392,470,400,490,435,492,510,416,510])
    piece(Rect2(),Vector2(446,411),joint,.405,16*wind-13*down+4*sway,1,1,WHITE,upper)
    piece(Rect2(),Vector2(448,412),joint,.41,bend,1,1,WHITE,lower)
    if fire and n.landed and n.echo_age<.15:
        var t:float=n.echo_age/.15
        for q in n.targets:
            var dest:Vector2=q+Vector2(36,0)
            var bolt:=p.lerp(dest,.76+.24*t)
            streak(bolt+(p-dest)*.23,bolt,alpha(accent,1-t),5)
            line(dest+Vector2(0,-24),dest+Vector2(0,24),alpha(IVORY,1-t),5)
        glints(tip,t,accent,55)

func spirit(p:Vector2,s:float,rot:float,tint:Color):
    # A deforming mesh carries the drawn folds of the shroud. The hood stays
    # rigid, while the torn tail follows the lead of the shoulders.
    var points:=PackedVector2Array()
    var uv:=PackedVector2Array()
    var ids:=PackedInt32Array()
    var tr:=root*pose_at(p,rot,s,s)
    for j in 19:
        var v:=j/18.0
        var curl:=smoothstep(.19,.93,v)
        for i in 5:
            var x:=i/4.0
            var dp:=Vector2(x*272-98,v*335-107)
            dp.x+=curl*(24*sin(clock*3.5-v*6+x)+38*go+16*hit)
            dp.y+=curl*(11*sin(clock*4-v*4+x*2)+9*breath)
            points.append(tr*dp)
            uv.append(Vector2(x*272,v*335)/512)
            if i>0 and j>0:
                var k:=j*5+i
                ids.append_array(PackedInt32Array([k-6,k-5,k-1,k-1,k-5,k]))
    n.draw_set_transform(V)
    RenderingServer.canvas_item_add_triangle_array(n.get_canvas_item(),ids,points,PackedColorArray([tint]),uv,
        PackedInt32Array(),PackedFloat32Array(),tex.get_rid())

func update_arrow(p:Vector2,amount:float,rot:float):
    if amount<.01:return
    oval(p,Vector2.ONE*20,alpha(INK,.8*amount))
    for side in [0,1]:
        var a:float=rot+PI*side
        var prev:=p+Vector2.from_angle(a)*14
        for i in range(1,13):
            var q:=p+Vector2.from_angle(a+2.2*i/12)*14
            line(prev,q,alpha(MINT,amount),3.6)
            prev=q
        var axis:=Vector2.from_angle(a+2.2)
        var tangent:=axis.orthogonal()
        line(prev,prev-tangent*7+axis*6,alpha(MINT,amount),3.3)
        line(prev,prev-tangent*7-axis*6,alpha(MINT,amount),3.3)

func note(p:Vector2,s:float,c:Color):
    oval(p,Vector2(8,5)*s,c,-26)
    line(p+Vector2(6,0)*s,p+Vector2(6,-24)*s,c,3*s)
    line(p+Vector2(6,-24)*s,p+Vector2(17,-19)*s,c,4*s)

func ghost():
    var born:float=n.spawn_age
    var up:=smoothstep(.08,.69,born)
    var fade:=kind=="fade"
    var dig:=kind=="dig"
    var cast:=kind=="rise" or dig
    var drift:=sin(clock*2.32)
    var float_y:=8*drift-19*wind+10*kick
    var grav:=Vector2(0,-66+72*fade_out+56*(1-smoothstep(0,.39,born)))
    shadow(78)
    var stone_tint:=Color(.78,1.17,1.06) if n.pending else Color(.92,.88,1.0)
    piece(Rect2(277,1,229,258),Vector2(394,141),grav,.54,3*fade_out,1,1,stone_tint)
    var cover:=Rect2(144,337,141,141) if n.alt else Rect2(4,337,138,141)
    var album:=grav+Vector2(0,5)
    piece(cover,cover.get_center(),album,.55,-3+3*sway,1,1,WHITE if n.pending else Color(.58,.59,.66))
    var star:=album+Vector2(30,25)
    piece(Rect2(318,358,148,151),Vector2(389,439),star,.214+(.04*breath if n.pending else 0),12*sway,1,1,WHITE if n.pending else Color(.49,.46,.55))
    if n.pending:
        ring(star,16+2*breath,alpha(MINT,.65),2)
        for j in 5:
            var f:=fmod(clock*.34+j*.2,1)
            dot(star+Vector2(sin(j*3+clock)*28,-f*96),2.2,alpha(MINT,arc(f)))
    var p:=Vector2(-14+7*sway-32*go+19*wind+18*hit,-193+float_y-12*hit-(28*go if fade else 0))
    p=album.lerp(p,up)+Vector2(30*d,132*fade_out)
    n.marker=p
    var s:float=(.63+.017*breath-.07*hit)*(.36+.64*up)*(1-.77*fade_out)
    var tint:=Color(.66,1.27,1.01) if n.pending else Color(1.02,.97,1.10)
    tint.a=up*(1-fade_out)*(.84+.12*breath)
    var rot:=4*sway+11*wind-12*kick+12*hit-52*fade_out
    spirit(p,s,rot,tint)
    var wrist:=p+Vector2(9,41)*up+Vector2(-50*go,14*kick-30*wind)
    piece(Rect2(),Vector2(470,335),wrist,.51*(1-.7*fade_out),-12+12*drift+30*go-18*wind,1,1,tint,
        poly([282,269,511,267,511,399,445,400,398,359,321,357,281,319]))
    var target:Vector2=n.link_point()
    if not n.dead and n.paired and not n.alt and target!=V:
        update_arrow(p.lerp(target,.5)+Vector2(0,45+4*breath),1,clock*.9)
    if born<.78:
        update_arrow(album-Vector2(0,90*up),1-up,9*born)
        glints(album,clampf(born/.78,0,1),MINT,105)
    if n.dead:
        for j in 11:
            var q:=p+Vector2.from_angle(j*2.4)*(20+88*d)+Vector2(0,50*d)
            line(q,q+spin(Vector2(8,6),j*35+290*d),alpha(LILAC,1-d),5)
        return
    if fade:
        for j in 6:
            var f:=clampf((u-.07*j)/1.45,0,1)
            var q:=album.lerp(p+Vector2(61*cos(j*2.2),-47),f)+Vector2(27*sin(f*5+j),0)
            note(q,.78*arc(f)+.01,alpha(accent,arc(f)))
        if n.pending and u<1:
            for q in n.targets:
                var f:=smoothstep(.44,1,u)
                var x:Vector2=album.lerp(q,f)+Vector2(0,-110*arc(f))
                piece(cover,cover.get_center(),x,.28,460*f)
    if cast and u<1:
        var f:=Strike.rush(u,.70)
        for q in n.targets:
            var end:Vector2=q+Vector2(36,0)
            if dig:
                var ground:=end+Vector2(0,85)
                for j in 9:
                    var t:=clampf((u-.15-sqrt(j/8.0)*.65)*5,0,1)
                    var x:=album.lerp(ground,j/8.0)
                    if t>0 and t<1:
                        line(x,x+Vector2(-16,-21*arc(t)),alpha(LILAC,arc(t)),7)
                        dot(x+Vector2(12,-42*arc(t)),6*arc(t),INK)
                var lift:=Strike.drive(u,.72,2.15)
                if lift>0:piece(Rect2(277,1,229,258),Vector2(394,141),ground.lerp(end,lift),.52*lift,-13,1,1,alpha(LILAC,lift))
            else:
                var x:=wrist.lerp(end,f)+Vector2(-80*(1-f),-70*arc(f))
                for j in 3:
                    var q2:=x+Vector2(j*24,9*sin(f*8+j))
                    note(q2,1.4-j*.21,alpha(accent,(1-.23*j)*smoothstep(0,.32,u)))
