extends "res://Pippi/scenes/monsters/ensemble/defeat_puppet.gd"

const HEAD := [Vector2(57,28),Vector2(764,28),Vector2(764,192),Vector2(655,193),Vector2(628,443),Vector2(57,443)]

func paint() -> void:
    if n.species=="serpent": serpent()
    else: louse()

func serpent() -> void:
    var biting:=kind in ["bite","snap"]
    var flip: float=n.reverse
    var turn:=pulse(u,.0,.70,.94,1.93) if kind=="reverse" else 0.0
    var glide:=beat if kind=="slide" else 0.0
    var thrust:=Strike.strike(u,.68,1.83,.10,.98) if biting else 0.0
    var rear:=recoil if biting else 0.0
    if biting and n.beat_count>1:
        var held:=Strike.strike(n.body_phase(n.phase()),.73,1.66,.18,.96)
        thrust=maxf(thrust,.62*held)
        rear*=1-.85*held
    var drop:=0.0 # Live attack pose remains continuous into the independent spine below.
    var head:=Vector2(-25+6*sin(clock*2.2)+42*rear-153*thrust-34*glide+18*turn,
        -151+5*breath-21*rear+(45 if kind=="bite" else lerpf(45,19,n.transfer(n.phase())))*thrust+19*glide+22*turn+64*drop)
    var bend:=Vector2(16+14*sin(clock*2.2-.58)-43*thrust-14*Strike.settle(u)*float(biting),-89-15*turn+27*drop)
    var tail:=Vector2(66+9*sin(clock*2.2-1.1),-39+6*sin(clock*2.2-.72)-37*turn-12*glide)
    # The hit whips a travelling wave down the S; it is the jaw and the
    # lower rib that hit first, and only the far loop is left standing.
    var neck_jolt:=lift_d(.005,.167)
    var slack:=defeat_phase(.091,.301)
    head+=Vector2(52,-18)*neck_jolt
    head=head.lerp(Vector2(-112,-29),slack)+Vector2(6,-5)*lift_d(.302,.433)
    bend+=Vector2(42,-33)*lift_d(.073,.267)
    bend=bend.lerp(Vector2(9,-26),defeat_phase(.16,.440))
    tail+=Vector2(-17,-18)*lift_d(.225,.506)
    tail=tail.lerp(Vector2(120,-30),defeat_phase(.39,.67))
    var path:=PackedVector2Array()
    for i in 45:
        var t:=float(i)/44
        path.append((head+Vector2(-22,-6)).bezier_interpolate(head+Vector2(125+thrust*72,-4-18*turn),bend+Vector2(95,-4),bend,t))
    for i in range(1,45):
        var t:=float(i)/44
        path.append(bend.bezier_interpolate(bend+Vector2(-135,6),Vector2(-104,11),tail,t))
    if n.dead:
        # Tailward travelling bend; tapered ends track the solid jaw and tail cap.
        for i in path.size():
            var f:=float(i)/(path.size()-1)
            var late:=defeat_phase(.085+.26*f,.365+.292*f)
            var laid:=Vector2(-137+(257*f),-24-6*sin(TAU*f*1.25)-3*sin(TAU*2*f))
            path[i]=path[i].lerp(laid,late*smoothstep(0,.14,f)*(1.-smoothstep(.87,1.,f))*.965)
            var ripple:=lift_d(.05+.29*f,.215+.29*f)*sin(PI*f)
            path[i]+=Vector2(21,-26)*ripple
    n.draw_set_transform_matrix(root)
    n.draw_polyline(path,INK,44,true)
    strip(path,Rect2(16,492,1218,247),21)
    # The ball and tick marks use arc distance, including while the spine stretches.
    var lengths:=PackedFloat32Array([0])
    for i in range(1,path.size()): lengths.append(lengths[-1]+path[i].distance_to(path[i-1]))
    for f in [.21,.38,.56,.73]:
        dot(_along(path,lengths,f),3.6,IVORY)
    part(Rect2(354,772,548,482),Vector2(571,1033),pose_at(tail,-7*breath-41*lift_d(.31,.48)+7*defeat_phase(.47,.66)),.151)
    if not n.masked_intent and (not n.dead or dying<.39):
        var arrow:=pose_at(tail,180*soft(flip))
        for w in [12,7]:
            var col:=INK if w==12 else IVORY
            line(arrow*Vector2(-12,0),arrow*Vector2(12,0),col,w)
            line(arrow*Vector2(-12,0),arrow*Vector2(2,-13),col,w)
            line(arrow*Vector2(-12,0),arrow*Vector2(2,13),col,w)
    var ball:=_along(path,lengths,lerpf(lerpf(.15,.99,n.orb),.99,defeat_phase(.026,.39)))
    # The ball loses the track at the tail's whip and rolls until it seats.
    var loose:=clampf((dying-.39)/.223,0,1) if n.dead else 0.
    ball=ball.lerp(Vector2(161,-12),loose)+Vector2(0,-14)*lift_d(.39,.61)
    ball.x+=13*defeat_phase(.61,.75)
    var signal_loss:=defeat_phase(.028,.408)
    if signal_loss<.9999:ring(ball,25+2*breath,Color(AQUA,.8*(1-signal_loss)),2)
    dot(ball,14,INK)
    dot(ball,11.5,IVORY.lerp(Color("aba895"),defeat_phase(.565,.73)))
    dot(ball+Vector2(-3,-3),4*(1.-.55*signal_loss),WHITE.lerp(IVORY,signal_loss))
    var jaw:=.08+.035*breath+maxf(0,hit)*.48+drop*.2+.13*idle_accent(3.9,.67)
    if biting: jaw+=.94*smoothstep(.01,.53,u)*(1-Strike.drive(u,.80,1.7))+.22*pulse(u,1.08,1.26,1.31,1.87)
    if kind=="slide": jaw+=.23*glide
    jaw=lerpf(jaw,.67,defeat_phase(0,.046))
    jaw=lerpf(jaw,.024,defeat_phase(.052,.149))
    jaw+=.11*lift_d(.271,.389)
    var initial:=3*breath+8*hit-6*idle_accent(3.9,.91,.15)+10*rear-17*thrust+6*turn
    var skull:=pose_at(head,initial+24*neck_jolt-(15+initial)*slack+10*lift_d(.292,.44))
    var hinge:=skull*Vector2(-5,4)
    var lower:=skull*pose_at(Vector2(-5,4),-6-37*jaw)
    var mouth:=PackedVector2Array([hinge,skull*Vector2(-69,0),lower*Vector2(-69,2)])
    n.draw_set_transform_matrix(root)
    n.draw_colored_polygon(mouth,Color("48182f"))
    part(Rect2(679,201,518,134),Vector2(1164,249),lower,.147)
    var flick:=pulse(fmod(clock,3.7),.26,.40,.51,.69)*(1.-defeat_phase(.004,.052))
    if not biting and flick>.02:
        part(Rect2(638,360,543,80),Vector2(1159,394),skull*pose_at(Vector2(-65,9),-6+5*breath,flick,1),.082)
    part(Rect2(),Vector2(465,308),skull,.174,WHITE,PackedVector2Array(HEAD))
    death_face(3,Rect2(57,28,707,415),Vector2(465,308),skull,.174,.037,.148)
    anchor=tail if kind=="reverse" else skull*Vector2(-74,5)

func _along(path: PackedVector2Array,dist: PackedFloat32Array,f: float) -> Vector2:
    var s:=dist[-1]*f
    var i:=clampi(dist.bsearch(s),1,path.size()-1)
    return path[i-1].lerp(path[i],inverse_lerp(dist[i-1],dist[i],s))

func louse() -> void:
    var visit: bool=kind=="polish" and not n.targets.is_empty()
    var assist:=kind in ["shine","polish"]
    var t:=soft(u/.89) if u<1 else 1.0-soft((u-1.24)/.76)
    var dest:=Vector2.ZERO
    if visit: dest=n.targets[0]+Vector2(67,64)
    var sign_x: float=1.0 if dest.x<=0 else -1.0
    if visit:
        travel=(dest+Vector2(68*sign_x,34))*t+Vector2(0,-93*arc(t))
    elif kind=="bounce":
        var leap:=Strike.strike(u,.67,1.52,.08,1.0)
        travel=Vector2(36*recoil-138*beat,-52*arc(leap)+11*recoil+6*Strike.settle(u))
    var old:=root
    root=root*pose_at(travel)
    var lift:=5*breath+5*recoil-5*beat
    var body:=Vector2(9,-53+lift)
    var roll: float=360*t*sign_x if visit else (-32*beat if kind=="bounce" else 0.0)
    # Scramble backward with the right legs, tuck the exposed head, then
    # fall onto the rear curve. The front shell is levered up by the impact;
    # the rear half tears clear only when the hinge jams on the ground.
    var recoil_back:=lift_d(.006,.174)
    var drag:=defeat_phase(.083,.345)
    var flop:=defeat_phase(.286,.566)
    body+=Vector2(27,-7)*recoil_back
    body=body.lerp(Vector2(29,-32),drag).lerp(Vector2(14,-26),flop)
    roll+=17*drag-19*flop
    for i in 4:
        var x: float=-26+i*19
        var a:=body+Vector2(x,-2)
        var foot:=Vector2(x*1.32+6,-6-16*arc(t)-3*maxf(0,sin(clock*6+i*PI)))
        var stagger:=float(i)*.028
        var sign_leg:float=-1 if i<2 else 1
        foot=foot.lerp(Vector2(x*1.38+34,-3),defeat_phase(.015+stagger,.20+stagger))
        foot+=Vector2(-14,-22)*lift_d(.094+stagger,.273+stagger)
        foot=foot.lerp(Vector2(13+x*.63,-7-2*(i%2)),defeat_phase(.24+stagger,.52+stagger))
        var knee:=a.lerp(foot,.4)+Vector2(-12 if i<2 else 12,-6)
        knee+=Vector2(sign_leg*17,-10)*lift_d(.038+stagger,.35+stagger)
        bone(Rect2(584,886,166,298),Vector2(697,932),Vector2(642,1134),a,knee,.122)
        bone(Rect2(766,913,193,279),Vector2(893,971),Vector2(788,1181),knee,foot,.16)
    var split:=defeat_phase(.067,.284)
    var break_free:=defeat_phase(.259,.621)
    var case_at:=pose_at(body,roll+3*breath)
    if split<.001:
        part(Rect2(0,52,764,763),Vector2(377,433),case_at,.115)
    else:
        # Under the shell: the unused ventral plate in the same original atlas.
        part(Rect2(992,946,241,246),Vector2(1106,1059),pose_at(body+Vector2(4,4),-13*split),.158)
        # Front tile circles around the shoulder root, never leaving the
        # far plate airborne: different collision beats on the two edges.
        var left:=case_at*pose_at(Vector2(-18*split-39*break_free,-26*lift_d(.086,.286)-23*split-4*lift_d(.44,.552)),-51*split+30*break_free)
        var right:=case_at*pose_at(Vector2(16*split+19*break_free,-5*lift_d(.12,.28)-23*split-12*lift_d(.254,.487)),21*split+28*lift_d(.27,.466)+12*break_free)
        part(Rect2(),Vector2(377,433),left,.115,WHITE,[Vector2(0,52),Vector2(570,52),Vector2(529,184),Vector2(459,278),Vector2(492,348),Vector2(423,437),Vector2(422,505),Vector2(335,610),Vector2(282,758),Vector2(251,815),Vector2(0,815)])
        part(Rect2(),Vector2(377,433),right,.115,WHITE,[Vector2(570,52),Vector2(764,52),Vector2(764,815),Vector2(251,815),Vector2(282,758),Vector2(335,610),Vector2(422,505),Vector2(423,437),Vector2(492,348),Vector2(459,278),Vector2(529,184)])
        art_bit(Rect2(80,0,80,48),pose_at(body+Vector2(1,3),-7),Vector2(30,15),split)
    var head:=body+Vector2(-36+10*arc(t),14-8*beat)
    head+=Vector2(-8,-7)*recoil_back
    head=head.lerp(body+Vector2(-31,3),defeat_phase(.083,.455))
    var hpose:=pose_at(head,-6*breath+14*hit-31*recoil_back+27*defeat_phase(.17,.52))
    part(Rect2(774,230,480,422),Vector2(1060,494),hpose,.114)
    death_face(4,Rect2(774,230,480,422),Vector2(1060,494),hpose,.114,.039,.162)
    if assist:
        var show:=pulse(u,.0,.40,1.48,1.93)
        if n.dead:show*=1.-defeat_phase(.003,.15)
        if show>.015:
            var brush_at:=Vector2(-16*sign_x,-43) if visit else Vector2(27,-74)
            var wipe:=sin((u-.88)*23)*pulse(u,.78,.91,1.25,1.47)
            var brush:=pose_at(brush_at,sign_x*(20*wipe-12*recoil)+(0 if visit else 12),sign_x*show,show)
            part(Rect2(5,855,575,361),Vector2(534,1035),brush,.119)
    root=old
    anchor=travel+Vector2(-65*sign_x,-43) if visit else travel+Vector2(-8,-86 if assist else -48)
