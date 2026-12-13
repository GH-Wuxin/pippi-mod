extends "res://Pippi/scenes/monsters/ensemble/defeat_puppet.gd"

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
    # The strike arches the back, pushes the planted shoulder off balance,
    # tears the weight off the belt, and drops the mouse onto his far hip.
    var catch_air:=lift_d(.005,.18)
    var buckle:=defeat_phase(.080,.33)
    var give_in:=defeat_phase(.28,.58)
    body+=Vector2(23,-21)*catch_air
    body=body.lerp(Vector2(-29,-53),buckle).lerp(Vector2(-46,-32),give_in)
    var trunk_sag:=22*catch_air-56*give_in
    var swish:=sin(clock*3-.65)
    var tail:=body+Vector2(25,30).rotated(deg_to_rad(trunk_sag))
    var tail_pitch:=-10+11*swish+16*recoil-6*dip
    tail_pitch=lerpf(tail_pitch-53*lift_d(.06,.31),17.,defeat_phase(.35,.63))
    part(Rect2(17,974,1213,237),Vector2(65,1127),pose_at(tail,tail_pitch),.093)
    for i in 2:
        var sole:=Vector2(-21+46*i,-3-31*leap)
        if i==0: sole+=Vector2(-13*lift,-29*lift)
        sole=sole.lerp(Vector2(-13+37*i,-4),defeat_phase(.05+.039*i,.16+.027*i))
        sole=sole.lerp(Vector2(-52+40*i,-4-6*i),defeat_phase(.17+.05*i,.4+.10*i))
        sole+=Vector2(5,-23)*lift_d(.19+.04*i,.39+.07*i)
        var ankle:=sole+Vector2(5,-21).rotated(deg_to_rad(-40*give_in))
        bone(Rect2(991,602,255,329),Vector2(1154,672),Vector2(1059,874),body+Vector2(-18+28*i,15).rotated(deg_to_rad(trunk_sag)),ankle,.137)
        part(Rect2(27,618,414,342),Vector2(342,907),pose_at(sole,(-23*lift if i==0 else 0)-32*give_in),.139)
    var drum:=body+Vector2(46,0).rotated(deg_to_rad(trunk_sag))
    # Its back drops away from the drum, so the heavier prop initially
    # continues to the right before making a flat-face impact at .37.
    var released:=clampf((dying-.13)/.24,0,1) if n.dead else 0.0
    drum=drum.lerp(Vector2(89,-43),released)+Vector2(24,-30)*lift_d(.13,.37)
    drum+=Vector2(31*defeat_phase(.37,.68),-8*lift_d(.37,.53))
    var drum_angle:=6*swish+15*dip+146*released+53*defeat_phase(.38,.62)
    drum_angle-=22*lift_d(.37,.59)
    part(Rect2(870,172,383,377),Vector2(1055,355),pose_at(drum,drum_angle),.207)
    var strap:=defeat_phase(.071,.154)
    art_bit(Rect2(0,48,80,64),pose_at(body+Vector2(20,-8).rotated(deg_to_rad(trunk_sag)),-26+trunk_sag+37*lift_d(.12,.41)),Vector2(33,29),strap)
    part(Rect2(),Vector2(639,373),pose_at(body,3*breath+6*lift-6*dip+trunk_sag),.19,WHITE,
        [Vector2(450,65),Vector2(868,65),Vector2(868,600),Vector2(425,600),Vector2(425,397),Vector2(463,293)])
    var head:=body+Vector2(-24,-62+4*sin(clock*3.2-.34)+6*dip).rotated(deg_to_rad(trunk_sag*.81))
    head+=Vector2(17,-9)*lift_d(.007,.15)+Vector2(-2,15)*give_in
    var listen:=idle_accent(3.63,.64)
    var head_pose:=pose_at(head,-4-8*listen+4*swish-13*dip+17*hit+trunk_sag*.77+20*lift_d(.028,.20)+14*lift_d(.51,.65))
    part(Rect2(),Vector2(245,367),head_pose,.232,WHITE,
        [Vector2(0,139),Vector2(453,139),Vector2(453,324),Vector2(414,373),Vector2(409,536),Vector2(0,536)])
    death_face(1,Rect2(0,139,453,397),Vector2(245,367),head_pose,.232,.033,.184)
    var cover:=beat if kind=="cover" else 0.0
    var wrist:=body+Vector2(-12+16*beat,-3-17*recoil-23*cover)
    wrist=wrist.lerp(body+Vector2(26,-7),defeat_phase(.035,.155))
    wrist=wrist.lerp(Vector2(-46,-14),defeat_phase(.22,.57))
    var shoulder:=body+Vector2(12,-13).rotated(deg_to_rad(trunk_sag))
    var elbow_at:=shoulder+Vector2(9,15)
    elbow_at=elbow_at.lerp(shoulder.lerp(wrist,.53)+Vector2(12,8),buckle)
    bone(Rect2(991,602,255,329),Vector2(1154,672),Vector2(1059,874),elbow_at,wrist,.101)
    # Rotate the beater round the wrist to strike the drum on the back.
    var angle: float=15+5*breath+42*recoil+145*Strike.strike(u,.74,1.82,.08,.84) if playbeat else 15+84*cover+5*breath
    angle+=63*lift_d(.027,.206)+68*give_in+17*idle_accent(3.63,.52,-.17)-19*hit
    var hand:=pose_at(wrist,angle)
    if not n.dead or dying<.156:
        part(Rect2(467,645,465,208),Vector2(829,765),hand,.177)
    else:
        # The handle can leave the hand, rather than a prop painted on the
        # palm turning down with it. Separate grip and beater source cut.
        var free:=clampf((dying-.156)/.25,0.,1.)
        var stick_at:=wrist.lerp(Vector2(-104,-13),free)+Vector2(0,-26)*sin(PI*free)
        stick_at.x-=13*defeat_phase(.41,.58)
        var stick:=pose_at(stick_at,lerpf(angle,-9.,free)-143*sin(free*PI*.91))
        n.draw_set_transform_matrix(root)
        n.draw_line(stick*Vector2(-36,0),stick*Vector2(13,0),Color("45222b"),13,true)
        n.draw_line(stick*Vector2(-36,0),stick*Vector2(12,0),Color("9e6030"),7,true)
        part(Rect2(467,645,288,208),Vector2(829,765),stick,.177)
        part(Rect2(751,645,158,208),Vector2(829,765),hand,.177)
    anchor=hand*Vector2(-51,0) if not stamp else Vector2(-23,-13)

func bird() -> void:
    var whistle:=kind=="whistle"
    var puff:=pulse(u,0,.74,.98,1.41) if whistle else 0.0
    var thrust:=Strike.strike(u,.74,1.68,.065,.82) if kind=="peck" else 0.0
    var lift:=5*sin(clock*4)+15*recoil+16*puff+27*thrust
    var body:=Vector2(12+(24 if kind=="peck" else 8)*recoil-80*thrust,-78-lift)
    # Interrupted launch. The far wing flares on reflex while the other's
    # last stroke is planted in the ground as a failed brace.
    var kick:=lift_d(.003,.136)
    var wing_plant:=defeat_phase(.12,.355)
    var body_stop:=defeat_phase(.31,.567)
    body+=Vector2(14,-18)*kick
    body=body.lerp(Vector2(-53,-36),wing_plant)+Vector2(-10,6)*body_stop
    var lean:=15*kick-35*wing_plant+9*body_stop
    var flap:=sin(clock*6.4)+.55*sin(clock*12.8)*beat
    part(Rect2(100,855,489,395),Vector2(121,1224),pose_at(body+Vector2(25,13).rotated(deg_to_rad(lean)),15+7*breath-25*thrust-54*lift_d(.085,.267)+12*body_stop),.129)
    for i in 2:
        var foot:=Vector2(-13+i*26,-4)
        var fly:=clampf((lift-6)/21,0,1)
        foot=foot.lerp(body+Vector2(5+19*i,51),fly)
        foot=foot.lerp(body+Vector2(-6+23*i,25),defeat_phase(.014+.033*i,.135+.033*i))
        foot=foot.lerp(Vector2(-78+67*i,-5),defeat_phase(.118+.065*i,.325+.067*i))
        foot+=Vector2(-6-11*i,-3-5*i)*body_stop
        var pose:=pose_at(foot,23*fly+4*i-41*lift_d(.061,.24)+(34 if i==0 else -32)*body_stop)
        var ankle:=pose*Vector2(10,-35)
        var hip:=body+Vector2(-13+i*19,12)
        line(hip,ankle,INK,9)
        line(hip,ankle,Color("dba038"),5.8)
        part(Rect2(726,919,312,329),Vector2(880,1230),pose,.15)
    part(Rect2(624,389,611,476),Vector2(737,712),pose_at(body+Vector2(-12,-22).rotated(deg_to_rad(lean)),-93+22*flap-27*recoil-69*lift_d(.006,.204)+74*wing_plant-16*body_stop),.137)
    part(Rect2(58,469,468,383),Vector2(291,686),pose_at(body,4*breath-14*thrust+lean,1+.09*puff,1+.14*puff),.19)
    var head:=body+Vector2(-14-25*thrust,-47+23*thrust-5*puff+2*breath)
    var glance:=idle_accent(3.15,.45)+.56*idle_accent(3.15,.30,-.53)
    head+=Vector2(8,-9)*kick+Vector2(-6,3)*glance
    head=head.lerp(Vector2(-92,-37),defeat_phase(.092,.411))+Vector2(-3,3)*body_stop
    var turn:=pose_at(head,4*breath-14*glance+12*puff-19*thrust+16*hit+31*kick-45*wing_plant+7*lift_d(.376,.49))
    # Feathered lids and shoulder wing still share the original head.
    var hpose:=turn*pose_at(V,0,1+.16*puff,1+.08*puff)
    part(Rect2(122,2,410,443),Vector2(308,290),hpose,.208)
    death_face(2,Rect2(122,2,410,443),Vector2(308,290),hpose,.208,.042,.172)
    var socket:=turn*Vector2(-30-5*puff,6)
    var free:=clampf((dying-.073)/.184,0,1) if n.dead else 0.
    var beak_pos:=socket.lerp(Vector2(-118,-13),free)+Vector2(-10,-33)*lift_d(.073,.257)
    beak_pos+=Vector2(-36*defeat_phase(.257,.545),-9*lift_d(.256,.362)-4*lift_d(.363,.442))
    var beak:=pose_at(beak_pos,turn.get_rotation()*180/PI+3*beat-156*free-41*defeat_phase(.256,.449))
    # Uncovered beak goes from a live gap to a shutdown, not a permanent grin.
    var mouth_set:=defeat_phase(.097,.255)
    art_bit(Rect2(80,48,80,64),turn*pose_at(Vector2(-28,7),-4-6*mouth_set,1,1-.37*mouth_set),Vector2(18,14),defeat_phase(.073,.126))
    part(Rect2(675,130,460,262),Vector2(1052,259),beak,.114)
    part(Rect2(624,389,611,476),Vector2(737,712),pose_at(body+Vector2(21,-9).rotated(deg_to_rad(lean)),37+15*flap-57*recoil-23*puff+24*thrust-47*lift_d(.005,.16)-72*wing_plant+17*body_stop),.154)
    anchor=beak*Vector2(-43,0)
    if (not n.dead or dying<=.001) and whistle and u>.95 and u<1.9:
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
    # Losing the clap: recoil high in the chest, reach down, then collapse
    # over the leading forearm when the far elbow can no longer hold weight.
    var arch:=lift_d(.003,.165)
    var slip:=defeat_phase(.105,.285)
    var collapse:=defeat_phase(.27,.58)
    torso+=Vector2(20,-12)*arch
    torso=torso.lerp(Vector2(-16,-47),slip).lerp(Vector2(-35,-36),collapse)
    var slump:=-46*collapse+17*arch
    var sway:=sin(clock*3-.61)
    var tail_root:=torso+Vector2(21,26).rotated(deg_to_rad(slump))
    part(Rect2(),Vector2(813,1186),pose_at(tail_root,-48+14*sway+24*wind-19*beat+46*lift_d(.075,.44)+53*defeat_phase(.35,.70)),.196,WHITE,
        [Vector2(776,1104),Vector2(973,1104),Vector2(1010,1011),Vector2(1056,964),Vector2(1254,964),Vector2(1254,1254),Vector2(776,1254)])
    for i in 2:
        var foot:=Vector2(-22+47*i,-4)
        foot=foot.lerp(Vector2(-45+69*i,-4),defeat_phase(.09+i*.05,.25+i*.05))
        foot+=Vector2(-17,0)*collapse+Vector2(-12,-13)*lift_d(.18+i*.038,.35+i*.077)
        var hip:=torso+Vector2(-15+i*27,16).rotated(deg_to_rad(slump))
        bone(Rect2(4,1027,387,213),Vector2(72,1153),Vector2(335,1132),hip,foot+Vector2(2,-15),.13)
        part(Rect2(394,1015,379,235),Vector2(653,1213),pose_at(foot,4*arch+19*collapse*(1 if i==1 else -1)),.143)
    part(Rect2(731,8,376,398),Vector2(917,222),pose_at(torso,5*breath-8*beat+slump),.199)
    var head:=torso+Vector2(-13,-62+4*sway+12*stomp).rotated(deg_to_rad(slump*.80))
    head=head.lerp(Vector2(-82,-39),collapse)+Vector2(13,-8)*arch
    var head_pose:=pose_at(head,4*breath+9*high-12*stomp+13*hit+22*collapse+24*lift_d(.018,.115)-13*lift_d(.29,.51))
    part(Rect2(109,0,489,384),Vector2(349,221),head_pose,.224)
    death_face(0,Rect2(109,0,489,384),Vector2(349,221),head_pose,.224,.028,.166)
    var meet:=torso+Vector2(-74+64*high,-9-126*high+17*stomp)
    var close:=Strike.strike(u,.59 if down or kind=="encore" else .72,1.75,.11,.90)
    for i in 2:
        var s: float=-1 if i==0 else 1
        var shoulder:=torso+Vector2(s*24,-14).rotated(deg_to_rad(slump))
        var rest:=torso+Vector2(s*(52+32*wind),20+3*sin(clock*3+i)-34*wind)
        rest.y-=19*idle_accent(3.29,.75,-.34*i)+9*hit
        if overhead: rest.y-=wind*83
        if down: rest.y-=wind*59
        var wrist:=rest.lerp(meet+Vector2(s*5,26),close)
        var hit_time:=.218 if i==0 else .361
        if n.dead:
            wrist=wrist.lerp(torso+Vector2(s*19,-26-10*i),defeat_phase(.006,.11+.023*i))
            wrist=wrist.lerp(Vector2(-98,-12) if i==0 else Vector2(37,-16),defeat_phase(.105+i*.056,hit_time))
            wrist=wrist.lerp(Vector2(-105,-8) if i==0 else Vector2(2,-9),defeat_phase(hit_time+.030,.60))
            wrist+=Vector2(1.3*s,-3)*lift_d(hit_time,hit_time+.068)
        var elbow:=shoulder.lerp(wrist,.47)+Vector2(s*(17+11*wind),24-8*high)
        elbow=elbow.lerp(shoulder.lerp(wrist,.52)+Vector2(s*11,-11+8*collapse),defeat_phase(.115,hit_time))
        for ends in [[shoulder,elbow],[elbow,wrist]]:
            bone(Rect2(4,1027,387,213),Vector2(57,1153),Vector2(341,1132),ends[0],ends[1],.107)
        var pose:=pose_at(wrist,s*(18+23*wind)*(1-close)-12*close,(1-.65*close)*(-1 if i==0 else 1),1)
        if n.dead:
            var brace:=defeat_phase(.09+i*.042,hit_time)
            var degrees:=lerpf(s*(18+23*wind)*(1-close)-12*close,-78. if i==0 else 73.,brace)
            var facing:float=-1.0 if i==0 else 1.0
            var relax:=defeat_phase(hit_time+.018,hit_time+.17)
            # Foreshortened palm planes, wrist fixed to the forearm; the idle
            # applause palms no longer look posed at the end.
            pose=pose_at(wrist,degrees+13*s*relax,facing*lerpf(1-.65*close,1.,brace)*(1.-.30*relax),1.-.43*relax)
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
    spread=(spread+.035*breath+.12*idle_accent(4.28,.89)-.16*hit)*(1-shut)
    var wobble:=sin(33*maxf(0,u-1))*(1-soft(u-1)) if crash and u>=1 else 0.0
    var base:=Vector2(0,-28-8*recoil+3*beat)
    var hinge:=base+Vector2(74,-1)
    # It doesn't have a face; the violet mantle's abrupt contraction
    # is its tell. The hinge jams partway up while the lower cymbal skids,
    # then gives way, leaving the two rims shut and at rest.
    var seize:=defeat_phase(.028,.213)
    var shut_d:=defeat_phase(.252,.439)
    var vent:=lift_d(.004,.234)
    var plant:=defeat_phase(.108,.359)
    var angle:=36*spread+4*wobble-7*hit
    angle=lerpf(angle+59*vent,16.,seize)
    angle=lerpf(angle,-3.,shut_d)+10*lift_d(.441,.556)-3*lift_d(.553,.609)
    base+=Vector2(27,-2)*plant+Vector2(5,-6)*lift_d(.040,.25)
    var base_roll:=(-1.6*breath+1.2*wobble)+9*lift_d(.065,.25)-7*lift_d(.26,.445)
    hinge=base+Vector2(74,-1).rotated(deg_to_rad(base_roll*plant))
    var flesh_spread:=lerpf(spread,1.05,defeat_phase(.003,.062))*(1.-.96*defeat_phase(.074,.213))
    part(Rect2(17,356,1215,236),Vector2(624,455),pose_at(base,base_roll),.158)
    part(Rect2(226,988,399,239),Vector2(427,1106),pose_at(hinge+Vector2(-10,-17*flesh_spread),90,.32+flesh_spread,.8),.095,Color.WHITE.lerp(Color("77718b"),seize))
    var flesh:=base+Vector2(-4,-11-12*flesh_spread)
    part(Rect2(27,618,1194,335),Vector2(624,786),pose_at(flesh,base_roll*plant,1,.18+minf(1,flesh_spread*1.5)),.143,Color.WHITE.lerp(Color("636174"),seize))
    var pearl:=base+Vector2(-17,-22-22*spread)
    if n.dead:
        var release:=clampf((dying-.080)/.305,0.,1.)
        pearl=pearl.lerp(Vector2(-67,-12),release)+Vector2(-20,-67)*sin(PI*release)
        pearl+=Vector2(-78*defeat_phase(.385,.701),-13*lift_d(.385,.507)-4*lift_d(.506,.583))
    var pearl_pose:=pose_at(pearl,8*breath-212*defeat_phase(.081,.655),1,lerpf(minf(1,spread*2),1.,defeat_phase(.055,.126)))
    if (spread>.02 and (not n.dead or dying<=.12)):
        part(Rect2(776,994,256,251),Vector2(904,1119),pearl_pose,.086)
    var lid:=pose_at(hinge,angle+base_roll*plant)
    # Keeper pin kicks under the far rim and settles before the final clap.
    var pin:=hinge+Vector2(16*defeat_phase(.159,.414),6*defeat_phase(.20,.411)-8*lift_d(.15,.38))
    art_bit(Rect2(240,48,80,64),pose_at(pin,-12-173*defeat_phase(.159,.52)),Vector2(17,12),defeat_phase(.153,.222))
    part(Rect2(20,7,1209,311),Vector2(1094,288),lid,.158)
    if n.dead and dying>.12:
        part(Rect2(776,994,256,251),Vector2(904,1119),pearl_pose,.086,Color.WHITE.lerp(Color("b1a4bd"),defeat_phase(.21,.4)))
    anchor=lid*Vector2(-132,-7)
    if (not n.dead or dying<=.001) and crash and u>=1:
        var t:=u-1
        ring(base,63+93*t,Color(GOLD,.75*(1-t)),4)
        ring(base,48+79*t,Color(IVORY,.6*(1-t)),2)
