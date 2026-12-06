extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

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
    for i in 6:
        var side: float=-1 if i<3 else 1
        var start:=body+Vector2((i-2.5)*17,0)
        var foot:=Vector2((i-2.5)*32,-3-46*flight-3*maxf(0,sin(clock*3+i*PI)))
        var knee:=start.lerp(foot,.46)+Vector2(side*12,-18-5*breath)
        bone(Rect2(841,497,275,323),Vector2(1030,550),Vector2(900,757),start,knee,.12)
        bone(Rect2(169,866,338,376),Vector2(434,947),Vector2(213,1210),knee,foot,.126)
    part(Rect2(42,523,626,293),Vector2(350,689),pose_at(body,2*breath),.229)
    var pile: float=0 if n.masked_intent else maxf(0,n.stack_height)
    var count:=clampi(ceili(pile),0,6)
    var top:=body+Vector2(17,-56)
    if n.masked_intent: disk(top,0,.99,0)
    for i in count:
        var a:=clampf(pile-i,0,1)
        var wobble:=sin(clock*2.7-i*.43)*(1.0+i*.35)
        var p:=top+Vector2(7*i+wobble,-17*i)
        if rebuild: p+=Vector2(9*sin(i*3.0),-22*(i+1)*(1-a))
        if jump and i==n.count-n.launches-1 and not n.landed and not n.targets.is_empty():
            p+=Vector2(-12*recoil,-19*recoil)
            var f:=Strike.rush(u,.45 if n.beat_no==1 else .02)
            p=p.lerp(n.targets[0]+Vector2(85,-4),f)+Vector2(0,-52*arc(f))
            if f>.34:line(p,p+Vector2(36+61*f,12-42*f),Color(n.tint,.46),6)
            disk(p,-210*f,.99-.49*f,i+1,a)
            continue
        if jump and i>=n.count-n.launches: continue
        if n.dead: p+=Vector2((i-2)*18,18*i+43)*soft(dying/.44)
        disk(p,2*wobble,.99,i+1 if pile>.1 else 0,a)
    if n.lost_age<.39 and not n.masked_intent:
        var t: float=n.lost_age/.39
        disk(top+Vector2(7*(n.lost-1)+80*t,-17*(n.lost-1)-48*arc(t)+44*t),160*t,.96-.43*t,n.lost,1-soft(t))
    var head:=body+Vector2(-39,0)+Vector2(-16*beat,-4*breath)
    for i in 2:
        part(Rect2(790,842,233,403),Vector2(835,1228),pose_at(head+Vector2(-14+23*i,-17),-57+61*i+9*sin(clock*3+i)+17*hit),.126)
    part(Rect2(658,6,524,462),Vector2(921,240),pose_at(head,-5+3*breath-12*beat),.169)
    anchor=top if jump or rebuild else Vector2(-36,-17)
