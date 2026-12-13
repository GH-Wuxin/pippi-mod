extends "res://Pippi/scenes/monsters/ensemble/defeat_puppet.gd"

func disk(at: Vector2,angle: float,scale: float,index: int,alpha:=1.0) -> void:
    part(Rect2(102,11,463,471),Vector2(333,246),pose_at(at,angle),.224*scale,Color(WHITE,alpha))
    if not n.masked_intent and index>0 and alpha>.3:
        label(at,str(index),32,Color(IVORY,alpha))

func paint() -> void:
    var jump:=kind=="jump"
    var base:=kind=="base"
    var rebuild:=kind=="restack"
    var flight:=arc(clampf((u-.19)/.81,0,1)) if base else 0.0
    var bob:=Vector2(-13*beat if jump else 0,3*breath+6*recoil-12*beat if not base else -82*flight+9*Strike.settle(u))
    var body:=Vector2(0,-48)+bob
    var tilt:=defeat_phase(.024,.18)
    var base_sag:=defeat_phase(.135,.373)
    body+=Vector2(14,-10)*lift_d(.005,.124)
    body=body.lerp(Vector2(30,-27),base_sag)+Vector2(-9,-4)*lift_d(.32,.491)
    body.x-=18*defeat_phase(.405,.659)
    for i in 6:
        var side: float=-1 if i<3 else 1
        var start:=body+Vector2((i-2.5)*17,0)
        var foot:=Vector2((i-2.5)*32,-3-46*flight-3*maxf(0,sin(clock*3+i*PI)))
        var stag:float=absf(2.5-i)*.032
        foot=foot.lerp(Vector2((i-2.5)*29+24*side,-5),defeat_phase(.052+stag,.24+stag))
        foot+=Vector2(25+8*side,-21)*lift_d(.14+stag,.32+stag)
        foot=foot.lerp(Vector2((i-2.5)*22+17,-4),defeat_phase(.232+stag,.60+stag))
        var knee:=start.lerp(foot,.46)+Vector2(side*12,-18-5*breath)
        knee+=Vector2(16*side,17)*defeat_phase(.115+stag,.40+stag)
        bone(Rect2(841,497,275,323),Vector2(1030,550),Vector2(900,757),start,knee,.12)
        bone(Rect2(169,866,338,376),Vector2(434,947),Vector2(213,1210),knee,foot,.126)
    part(Rect2(42,523,626,293),Vector2(350,689),pose_at(body,2*breath+21*tilt-32*base_sag),.229)
    var pile: float=0 if n.masked_intent else maxf(0,n.stack_height)
    var count:=clampi(ceili(pile),0,6)
    var top:=body+Vector2(17,-56)
    if n.masked_intent: # Masked information must never leak, even through death.
        if n.dead and dying>0: fallen_disk(top,0,1,0,1.0)
        else: disk(top,0,.99,0)
    for i in count:
        var a:=clampf(pile-i,0,1)
        var wobble:=sin(clock*2.7-i*.43)*(1.0+i*.35)
        var lag:=_sample_spring(maxf(0,n.hit_age-.013*i)).x
        wobble+=1.65*i*(lag-hit)*(1-smoothstep(0,.12,dying))
        var p:=top+Vector2(7*i+wobble,-17*i)
        if rebuild: p+=Vector2(9*sin(i*3.0),-22*(i+1)*(1-a))
        if jump and i==n.count-n.launches-1 and not n.landed and not n.targets.is_empty():
            p+=Vector2(-12*recoil,-19*recoil)
            var f:=Strike.rush(u,.45 if n.beat_no==1 else .02)
            p=p.lerp(n.targets[0]+Vector2(85,-4),f)+Vector2(0,-52*arc(f))
            if f>.34:line(p,p+Vector2(36+61*f,12-42*f),Color(n.tint,.46),6)
            if n.dead and dying>0: fallen_disk(p,i,count,i+1,a,-210*f,.99-.49*f)
            else: disk(p,-210*f,.99-.49*f,i+1,a)
            continue
        if jump and i>=n.count-n.launches: continue
        if n.dead and dying>0:
            fallen_disk(p,i,count,i+1 if pile>.1 else 0,a,2*wobble)
        else:
            disk(p,2*wobble,.99,i+1 if pile>.1 else 0,a)
    if n.lost_age<.39 and not n.masked_intent:
        var t: float=n.lost_age/.39
        disk(top+Vector2(7*(n.lost-1)+80*t,-17*(n.lost-1)-48*arc(t)+44*t),160*t,.96-.43*t,n.lost,1-soft(t))
    var head:=body+Vector2(-39,0)+Vector2(-16*beat,-4*breath)
    head+=Vector2(-21,3)*base_sag+Vector2(14,-7)*lift_d(.019,.168)-Vector2(0,6)*defeat_phase(.39,.62)
    var pinch:=defeat_phase(.053,.227)
    for i in 2:
        part(Rect2(790,842,233,403),Vector2(835,1228),pose_at(head+Vector2(-14+23*i,-17),-57+61*i+9*sin(clock*3+i)+17*hit+(38 if i==0 else 96)*pinch),.126)
    var hpose:=pose_at(head,-5+3*breath-12*beat-24*base_sag+24*lift_d(.018,.16))
    part(Rect2(658,6,524,462),Vector2(921,240),hpose,.169)
    death_face(5,Rect2(658,6,524,462),Vector2(921,240),hpose,.169,.044,.163)
    anchor=top if jump or rebuild else Vector2(-36,-17)

# Buckled upper tiers are carried left-to-right together at first. The
# weight-bearing ring under the rear belly kinks, then the others leave in
# order and roll off to one side, using the original round disk texture.
func fallen_disk(start:Vector2,i:int,total:int,text_index:int,alpha:float,start_angle:=0.,start_scale:=.99)->void:
    var rank:=maxi(0,total-1-i)
    var release:=.112+.047*rank
    var pre:=defeat_phase(.007,release)
    var travel_time:=.217+.014*(i%3)
    var flight:=clampf((dying-release)/travel_time,0,1)
    var stop:=defeat_phase(release+travel_time,release+travel_time+.17)
    var spacing:=38+16.0*i
    var p0:=start+Vector2(11+8.0*i,1+2.0*i)*pre
    var landing:=Vector2(spacing,-15.5-2.1*(i%3))
    var p:=p0.lerp(landing,pow(flight,1.38))
    p+=Vector2((27.+i*2)*stop,-(16+4*i)*sin(PI*flight)-6.5*lift_d(release+travel_time,release+travel_time+.105))
    var angle:=start_angle+(27+i*3)*pre+(54+53*i)*flight+(27+20*i)*stop
    var edge:=lerpf(1.,.24+.035*(i%3),smoothstep(.23,.97,flight))
    var pitch:=lerpf(start_scale,.99,flight)
    var f:=pose_at(p,0,1,edge)*pose_at(V,angle)
    part(Rect2(102,11,463,471),Vector2(333,246),f,.224*pitch,Color(WHITE,alpha))
    if text_index>0 and alpha>.3 and dying<.112:
        label(p,str(text_index),32,Color(IVORY,alpha*(1-smoothstep(.038,.112,dying))))
    if i==0:
        art_bit(Rect2(160,0,80,48),pose_at(p,0,1,edge)*pose_at(V,angle),Vector2(48,24),defeat_phase(.191,.345)*alpha)
