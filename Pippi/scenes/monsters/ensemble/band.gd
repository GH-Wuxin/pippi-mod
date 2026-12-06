extends "res://Pippi/scenes/monsters/ensemble/puppet.gd"

func paint() -> void:
    match n.species:
        "mouse": mouse()
        "bird": bird()
        "monkey": monkey()
        "clam": clam()

func mouse() -> void:
    var stamp:=kind=="stamp"
    var playbeat:=kind=="keep" or stamp
    var lift:=Strike.wind(u,.54,.66) if playbeat else 0.0
    var dip:=Strike.settle(u) if playbeat else 0.0
    var leap:=arc(clampf((u-.33)/.67,0,1)) if stamp else 0.0
    var body:=Vector2(7+7*recoil-9*beat,-74+3*breath-11*lift+13*dip-31*leap)
    var swish:=sin(clock*3-.65)
    var tail:=body+Vector2(25,30)
    part(Rect2(17,974,1213,237),Vector2(65,1127),pose_at(tail,-10+11*swish+16*recoil-6*dip),.093)
    for i in 2:
        var sole:=Vector2(-21+46*i,-3-31*leap)
        if i==0: sole+=Vector2(-13*lift,-29*lift)
        var ankle:=sole+Vector2(5,-21)
        bone(Rect2(991,602,255,329),Vector2(1154,672),Vector2(1059,874),body+Vector2(-18+28*i,15),ankle,.137)
        part(Rect2(27,618,414,342),Vector2(342,907),pose_at(sole,-23*lift if i==0 else 0),.139)
    var drum:=body+Vector2(46,0)
    part(Rect2(870,172,383,377),Vector2(1055,355),pose_at(drum,6*swish+15*dip),.207)
    part(Rect2(),Vector2(639,373),pose_at(body,3*breath+6*lift-6*dip),.19,WHITE,
        [Vector2(450,65),Vector2(868,65),Vector2(868,600),Vector2(425,600),Vector2(425,397),Vector2(463,293)])
    var head:=body+Vector2(-24,-62+4*sin(clock*3.2-.34)+6*dip)
    part(Rect2(),Vector2(245,367),pose_at(head,-4+4*swish-13*dip+17*hit),.232,WHITE,
        [Vector2(0,139),Vector2(453,139),Vector2(453,324),Vector2(414,373),Vector2(409,536),Vector2(0,536)])
    var cover:=beat if kind=="cover" else 0.0
    var wrist:=body+Vector2(-12+16*beat,-3-17*recoil-23*cover)
    var shoulder:=body+Vector2(12,-13)
    bone(Rect2(991,602,255,329),Vector2(1154,672),Vector2(1059,874),shoulder+Vector2(9,15),wrist,.101)
    # Rotate the beater round the wrist to strike the drum on the back.
    var angle: float=15+5*breath+42*recoil+145*Strike.strike(u,.74,1.82,.08,.84) if playbeat else 15+84*cover+5*breath
    var hand:=pose_at(wrist,angle)
    part(Rect2(467,645,465,208),Vector2(829,765),hand,.177)
    anchor=hand*Vector2(-51,0) if not stamp else Vector2(-23,-13)

func bird() -> void:
    var whistle:=kind=="whistle"
    var puff:=pulse(u,0,.74,.98,1.41) if whistle else 0.0
    var thrust:=Strike.strike(u,.74,1.68,.065,.82) if kind=="peck" else 0.0
    var lift:=5*sin(clock*4)+15*recoil+16*puff+27*thrust
    var body:=Vector2(12+(24 if kind=="peck" else 8)*recoil-80*thrust,-78-lift)
    var flap:=sin(clock*6.4)+.55*sin(clock*12.8)*beat
    part(Rect2(100,855,489,395),Vector2(121,1224),pose_at(body+Vector2(25,13),15+7*breath-25*thrust),.129)
    for i in 2:
        var foot:=Vector2(-13+i*26,-4)
        var fly:=clampf((lift-6)/21,0,1)
        foot=foot.lerp(body+Vector2(5+19*i,51),fly)
        var pose:=pose_at(foot,23*fly+4*i)
        var ankle:=pose*Vector2(10,-35)
        var hip:=body+Vector2(-13+i*19,12)
        line(hip,ankle,INK,9)
        line(hip,ankle,Color("dba038"),5.8)
        part(Rect2(726,919,312,329),Vector2(880,1230),pose,.15)
    part(Rect2(624,389,611,476),Vector2(737,712),pose_at(body+Vector2(-12,-22),-93+22*flap-27*recoil),.137)
    part(Rect2(58,469,468,383),Vector2(291,686),pose_at(body,4*breath-14*thrust,1+.09*puff,1+.14*puff),.19)
    var head:=body+Vector2(-14-25*thrust,-47+23*thrust-5*puff+2*breath)
    var turn:=pose_at(head,4*breath+12*puff-19*thrust+16*hit)
    # The cheek feathers expand first; the whistle follows the head pivot.
    part(Rect2(122,2,410,443),Vector2(308,290),turn*pose_at(V,0,1+.16*puff,1+.08*puff),.208)
    var socket:=turn*Vector2(-30-5*puff,6)
    var beak:=pose_at(socket,turn.get_rotation()*180/PI+3*beat)
    part(Rect2(675,130,460,262),Vector2(1052,259),beak,.114)
    part(Rect2(624,389,611,476),Vector2(737,712),pose_at(body+Vector2(21,-9),37+15*flap-57*recoil-23*puff+24*thrust),.154)
    anchor=beak*Vector2(-43,0)
    if whistle and u>.95 and u<1.9:
        var t:=clampf((u-.95)/.95,0,1)
        for j in 3:
            var q:=clampf(t*1.65-j*.29,0,1)
            if q<=0 or q>=1: continue
            n.draw_set_transform_matrix(root)
            n.draw_arc(anchor,14+59*q,PI-.57,PI+.57,22,Color(AQUA,1-q),3,true)

func monkey() -> void:
    var overhead:=kind=="overhead"
    var down:=kind=="down"
    var high:=pulse(u,.06,.73,1.16,1.90) if overhead else 0.0
    if down and n.beat_count>1:high=1-n.transfer(n.phase())
    var wind:=recoil if kind in ["clap","encore","down","overhead"] else 0.0
    var stomp:float=beat*(1-high) if down else beat*(1-n.transfer(n.phase())) if kind=="encore" else 0.0
    var torso:=Vector2(7+6*wind-16*beat,-68+3*breath-18*high+12*stomp)
    var sway:=sin(clock*3-.61)
    part(Rect2(),Vector2(813,1186),pose_at(torso+Vector2(21,26),-48+14*sway+24*wind-19*beat),.196,WHITE,
        [Vector2(776,1104),Vector2(973,1104),Vector2(1010,1011),Vector2(1056,964),Vector2(1254,964),Vector2(1254,1254),Vector2(776,1254)])
    for i in 2:
        var foot:=Vector2(-22+47*i,-4)
        var hip:=torso+Vector2(-15+i*27,16)
        bone(Rect2(4,1027,387,213),Vector2(72,1153),Vector2(335,1132),hip,foot+Vector2(2,-15),.13)
        part(Rect2(394,1015,379,235),Vector2(653,1213),pose_at(foot,0),.143)
    part(Rect2(731,8,376,398),Vector2(917,222),pose_at(torso,5*breath-8*beat),.199)
    var head:=torso+Vector2(-13,-62+4*sway+12*stomp)
    part(Rect2(109,0,489,384),Vector2(349,221),pose_at(head,4*breath+9*high-12*stomp+13*hit),.224)
    var meet:=torso+Vector2(-74+64*high,-9-126*high+17*stomp)
    var close:=Strike.strike(u,.59 if down or kind=="encore" else .72,1.75,.11,.90)
    for i in 2:
        var s: float=-1 if i==0 else 1
        var shoulder:=torso+Vector2(s*24,-14)
        var rest:=torso+Vector2(s*(52+32*wind),20+3*sin(clock*3+i)-34*wind)
        if overhead: rest.y-=wind*83
        if down: rest.y-=wind*59
        var wrist:=rest.lerp(meet+Vector2(s*5,26),close)
        var elbow:=shoulder.lerp(wrist,.47)+Vector2(s*(17+11*wind),24-8*high)
        for ends in [[shoulder,elbow],[elbow,wrist]]:
            bone(Rect2(4,1027,387,213),Vector2(57,1153),Vector2(341,1132),ends[0],ends[1],.107)
        var pose:=pose_at(wrist,s*(18+23*wind)*(1-close)-12*close,(1-.65*close)*(-1 if i==0 else 1),1)
        if i==0:
            part(Rect2(2,385,625,618),Vector2(326,904),pose,.118)
        else:
            part(Rect2(),Vector2(940,905),pose,.118,WHITE,[Vector2(626,570),Vector2(734,517),Vector2(744,416),Vector2(882,416),Vector2(920,394),Vector2(967,394),Vector2(1014,417),Vector2(1254,414),Vector2(1254,855),Vector2(1071,941),Vector2(1006,994),Vector2(929,1004),Vector2(626,1004)])
    anchor=meet

func clam() -> void:
    var crash:=kind=="crash"
    var shut:=Strike.strike(u,.81,1.52,.105,.91) if crash else 0.0
    var spread: float=.32+.56*n.opened+.32*recoil
    if crash: spread=maxf(spread,.32+.88*smoothstep(0,.59,u)*(1-smoothstep(1.0,1.51,u)))
    spread=(spread+.035*breath)*(1-shut)
    var wobble:=sin(33*maxf(0,u-1))*(1-soft(u-1)) if crash and u>=1 else 0.0
    var base:=Vector2(0,-28-8*recoil+3*beat)
    var hinge:=base+Vector2(74,-1)
    var angle:=36*spread+4*wobble+5*hit
    part(Rect2(17,356,1215,236),Vector2(624,455),pose_at(base,-1.6*breath+1.2*wobble),.158)
    part(Rect2(226,988,399,239),Vector2(427,1106),pose_at(hinge+Vector2(-10,-17*spread),90,.32+spread,.8),.095)
    var flesh:=base+Vector2(-4,-11-12*spread)
    part(Rect2(27,618,1194,335),Vector2(624,786),pose_at(flesh,0,1,.18+minf(1,spread*1.5)),.143)
    var pearl:=base+Vector2(-17,-22-22*spread)
    if spread>.02:
        part(Rect2(776,994,256,251),Vector2(904,1119),pose_at(pearl,8*breath,1,minf(1,spread*2)),.086)
    var lid:=pose_at(hinge,angle)
    part(Rect2(20,7,1209,311),Vector2(1094,288),lid,.158)
    anchor=lid*Vector2(-132,-7)
    if crash and u>=1:
        var t:=u-1
        ring(base,63+93*t,Color(GOLD,.75*(1-t)),4)
        ring(base,48+79*t,Color(IVORY,.6*(1-t)),2)
