extends "res://Pippi/scenes/creature_visuals/performer/scoreboard.gd"

# The playfield and the physical keys have different planes. Follow the hand
# solver for the switches, but keep the cabinet still when Pippi leans.
func keyed(layer:int):
	if layer!=0:return
	var locked:=id==&"fingerlock"
	var chord:=id==&"chord_snap"
	var phase:=smoothstep(-14,2,dt)
	var panel_at:=v(74,-120)
	var cap_y:=0.0
	if locked:panel_at=f+v(9,17)
	if chord:
		for i in 4:
			var x:=i-1.5
			var tint:=MINT if i==1 else AQUA
			var top:=panel_at+v(21*x+43,-94)
			var base:=panel_at+v(38*x,0)
			poly([top-v(10,0),top+v(10,0),base+v(18,0),base-v(18,0)],fade(Color("082337"),.82*s))
			if i==0 or i==3:continue
			var sl:=top.lerp(base,phase)
			poly([sl-v(10+7*phase,0),sl+v(10+7*phase,0),base+v(18,1),base+v(-18,1)],fade(tint,.27*s*(1-phase)))
			Silk.streak(a,sl-v(16,0),sl+v(16,0),5,tint,s)
			Silk.streak(a,top,base,3,tint,s*(.2+.8*hit))
	var wide:=78 if chord else 41
	at(panel_at,0,s)
	panel(-wide,-1,wide*2,21,INK_BLUE,2.3,4)
	panel(-wide+2,11,wide*2-4,7,Color("11152c"),1,3)
	xf()
	for j in (4 if chord else 2):
		var i:=j-1 if chord else j
		var q:=panel_at+v((i-.5)*38,0)*s
		var hue:=BLUE if i==0 else RED
		var press:float=a.inputs.travel if a.inputs.action==i else 0.0
		if locked:
			hue=MAUVE
			press=.51*phase if i==0 else .0
		if chord:
			hue=[MINT,AQUA][i] if i in [0,1] else DARK
			press=hit if i in [0,1] else .0
		var glow:=press if not locked else (1.0-smoothstep(0,11,dt))*.56
		cap_y=6*press
		var shade:=hue.lerp(INK,.52)
		at(q,0,s)
		panel(-16,-9+cap_y,32,19-cap_y,shade,1.34,3,hue)
		panel(-15,-11+cap_y,30,9,hue.lerp(PALE,.24),1.25,3,IVORY)
		box(-13,8,26,1.5,hue)
		xf()
		Silk.wash(a,Silk.SOFT,q+v(0,18),35,17,0,hue,s*(.22+glow*.82))
		Silk.streak(a,q+v(-15,14),q+v(15,14),2,hue,s*(.21+glow))
		Silk.streak(a,q+v(-14,cap_y-7),q+v(14,cap_y-7),4,PALE,s*glow)
		if i in [0,1] and not chord:text_at(q+v(0,3+cap_y*.5),"Z" if i==0 else "X",10,PALE,s)
		if i==0 and locked:
			for side in [-1,1]:
				var pt:=q+v(22*side,-3)
				Silk.streak(a,pt,pt+v(4*side,-11),3,RED,s*hit)
			Silk.wash(a,Silk.SOFT,q,22,10,0,RED,hit*s)

func pedal_phase(i:int)->float:
	return .5+.5*cos((dt-i*8)*PI/8.0)

func shoe_level(side:String)->float:
	var ankle:Vector2=a.d["ankle"+side]
	var axis:Vector2=a.d["toe"+side]-ankle
	var rot:=axis.angle()-v(20,18).angle()
	return ankle.y+v(20 if rot>0 else -7,18).rotated(rot).y

func pedals(layer:int):
	if layer!=0:return
	var floor_y:=maxf(shoe_level("N"),shoe_level("F"))
	for i in 2:
		var heel:Vector2=a.d.ankleN if i==0 else a.d.ankleF
		var toe:Vector2=a.d.toeN if i==0 else a.d.toeF
		var press:=pedal_phase(i)
		var q:=v(heel.lerp(toe,.4).x,floor_y+3.5-4*(1-press))
		var c:=PINK if i==0 else SUN
		Silk.wash(a,Silk.SOFT,q,59,18,0,c,press*s)
		at(q,0,s)
		poly([v(-21,-4),v(19,-4),v(25,14-4*press),v(-27,14-4*press)],INK_BLUE,1.6)
		panel(-21,-7,42,12,c.darkened(.36),1.3,3)
		panel(-19,-7,38,7,c,1.6,2,PALE)
		xf()
		for j in 2:
			var end:=q+v(29-57*i,-11-j*8)
			Silk.streak(a,q+v(11-22*i,0),end,2.7,c,s*press**3)
			Silk.glimmer(a,end,c,.39,s*press**5)
	var at0:=hip+v(12,-13)
	for j in 6:
		var theta:=j*PI/3+age*2.8
		var pt:=at0+v(cos(theta)*98,sin(theta)*49).rotated(-.34)
		mote(pt,3+s*1.2,PINK if j%2==0 else SUN,s*(.72+.26*cos(2*theta)))

func cursor_at(p:Vector2):
	at(p,-.07,s)
	poly([v(0,0),v(4,17),v(8,12),v(12,18),v(15,16),v(11,10),v(17,9)],IVORY,1.4)
	xf()

func console_frame(p:Vector2,c:Color):
	Silk.wash(a,Silk.SOFT,p,140,103,0,c,s*.37)
	at(p,0,s)
	panel(-31,52,62,6,DARK,1)
	box(-7,40,14,14,INK_BLUE)
	panel(-72,-48,144,93,Color("242139"),2.1,5)
	panel(-67,-43,134,79,c.darkened(.80),1.2,3,c)
	for j in 9:box(-61+15*j,-31,1,65,fade(c,.16))
	for j in 5:box(-66,-31+j*14,132,1,fade(c,.16))
	box(-65,-41,130,8,fade(c,.33))
	for j in 3:ball(v(-60+j*6,-37),1.68,PALETTE[j])
	ball(v(60,40),1.5,MINT)
	xf()
	Silk.streak(a,p-v(58,42)*s,p+v(11,-42)*s,1.5,c,s)

func editing(layer:int):
	if layer!=0:return
	var p:=v(151,-182)
	var drag:=smoothstep(-15,6,dt)
	var box0:=id==&"box_select"
	var play0:=id==&"replay"
	var hue:=BLUE if box0 else MAUVE
	console_frame(p,hue)
	var origin:=p+v(-59,-26)*s
	var dest:=origin+v(96,50)*drag*s
	if box0:
		for j in 4:
			var pt:=p+v(-43+29*j,-8+(22 if j==3 else 0))*s
			var selected:=pt.x<dest.x and pt.y<dest.y and j<3
			Silk.note(a,pt,12*s,ICE if selected else Color("2b7390"),j+1,s)
		box(origin.x,origin.y,96*drag*s,50*drag*s,fade(AQUA,.18*s),1.4,fade(ICE,s))
		for pt in [origin,dest,v(origin.x,dest.y),v(dest.x,origin.y)]:ball(pt,2.5,fade(PALE,s))
		cursor_at(dest)
	elif play0:
		var back:=1-drag
		var start:=p+v(-44,11)*s
		var end:=p+v(44,-17)*s
		strip([start,start.lerp(end,.5),end],fade(AQUA,s*.6),1.6)
		for i in 3:
			var z:=i*.5
			var pt:=start.lerp(end,z)
			Silk.note(a,pt,10*s,BLUE if i>0 else PINK,1+i,s*(.48+.52*float(z<=back)))
		var dot:=start.lerp(end,back)
		Silk.wash(a,Silk.RIM,dot,13*s,13*s,0,ICE,s)
		for i in 2:
			var q:=p+v(-49+8*i,-19)*s
			poly([q+v(3,-5)*s,q+v(3,5)*s,q+v(-5,0)*s],fade(SUN,s))
		var edge:=p+v(-54,26)*s
		line(edge,edge+v(108*s,0),fade(PAPER,s*.33),3)
		line(edge,edge+v(108*back*s,0),fade(PINK,s),3)
		mote(edge+v(108*back*s,0),4,IVORY,s)
		ticket((start+v(0,12)).lerp(f+v(7,-12),smoothstep(-4,16,dt)),PINK,-.18,.88*drag*s,1)
	else:
		var l:=p+v(-46,23)*s
		var r:=p+v(47,-19)*s
		var b1:=p+v(-27,-15-16*drag)*s
		var b2:=p+v(22+15*drag,-17+51*drag)*s
		var pts:=PackedVector2Array()
		for j in 29:pts.append(l.bezier_interpolate(b1,b2,r,j/28.0))
		strip(pts,fade(PALE,s),16*s)
		strip(pts,fade(INK_BLUE,s),12*s)
		Silk.note(a,l,10*s,MINT,1,s)
		Silk.wash(a,Silk.RIM,r,8*s,8*s,0,ICE,s)
		strip([l,b1,b2,r],fade(PINK,s*.75),1.2)
		for pt in [b1,b2]:ball(pt,2.8,fade(RED,s),1,fade(PALE,s))
		cursor_at(b2)
		Silk.glimmer(a,pts[int(extra*28)],SUN,.85,s*extra)
	at(v(82,-112),0,s)
	poly([v(-45,0),v(35,0),v(48,12),v(-40,12)],DARK,1.54)
	for j in 10:box(-38+8*j,3,6,3,PAPER)
	box(-18,8,39,2,IVORY)
	xf()

# Song selection, removal, and collections use the same library but have
# different cursor destinations, selection masks, and handoffs to the hand.
func song_library(layer:int):
	if layer!=0:return
	var trash:=id==&"delete_beatmap"
	var choose:=id==&"song_select"
	var p:=v(141,-185)
	var swipe:=smoothstep(-17,1,dt)
	var bring:=smoothstep(1,19,dt)
	var hue:=RED if trash else (PINK if choose else MINT)
	var last:=p
	Silk.wash(a,Silk.SOFT,p,115,100,0,hue,s*.32)
	at(p,0,s)
	panel(-68,-53,136,110,NIGHT,2.2,6,INK)
	xf()
	text_at(p+v(-8,-41)*s,"Delete" if trash else ("Songs" if choose else "Collections"),14,IVORY,s)
	for i in 4:
		var selected:=i==2 or (i==1 and choose)
		var shine:=swipe if selected else 0.0
		var x:=(-14*shine+6*(i-1.3)**2-8) if choose else 0.0
		var at0:=p+v(x,-20+20*i+(1-swipe)*(9 if choose else 0))*s
		var col:Color=RED.lightened(.24) if trash and i<3 else (PALETTE[i] if choose else MINT)
		if trash and i==2:col=Color("f81939")
		var base:Color=Color("32304b") if choose else (Color("121320") if not trash else col.darkened(.16))
		at(at0,0,s)
		panel(-61,-8.5,122,17,base.lerp(col,.69*shine),1,3,col)
		if choose:
			ball(v(-49,0),6,NIGHT,1,PALE)
			ball(v(-49,0),3,col)
			for j in 3+i:star(v(-34+7*j,2.8),2.65,SUN,5)
			box(-36,-5,39+9*i,3,PALE)
		elif trash:
			box(-33,-2,52+i*8,2.8,PALE)
			for sign0 in [-1,1]:line(v(41,4*sign0),v(49,-4*sign0),PALE,2)
		else:
			box(-54,-2,36+6*i,3.5,PAPER)
			panel(19,-6,17,12,Color("378a39"),1,2,IVORY)
			star(v(27,0),5,SUN,5)
			box(39,-6,18,12,Color("378a39"))
			line(v(44,0),v(52,0),PALE)
			line(v(48,-4),v(48,4),PALE)
		xf()
		if trash:text_at(at0-v(48,0)*s,str(i+1),12,IVORY,s)
		if selected:
			last=at0+v(44,-1)*s
			if choose:
				var pickup:=smoothstep(-6+i*3,13+i*3,dt)
				var end:=f+v((i-1)*21-11,-16)
				ticket(at0.lerp(end,pickup),col,(i-1.5)*.44,s*pickup*.93,0)
	if not choose:
		cursor_at(last+v(7,-33*(1-swipe))*s)
		Silk.glimmer(a,last,SUN,1.1,s*hit)
		if trash:
			ticket((f-v(3,20)).lerp(p+v(-28,20),swipe),RED,-.11,s*(1-swipe*.8)*(1-bring),0)
			for j in (3 if plus else 2):
				ticket((p+v(0,21)).lerp(n+v(19*j,-11),bring),PALETTE[j],-.4+.29*j,.72*s*bring,j)
		else:
			var pt:=center+v(0,-9)
			at(pt,-.04,s)
			panel(-31,-21,62,42,HONEY,1.55,4)
			panel(-32,-12,64,36,SUN,1.3,4)
			xf()
			var badge:=curve3(last,last-v(21,61),pt,swipe)
			star(badge,12*s,RED,5,.33*(1-swipe))
			Silk.glimmer(a,badge,IVORY,.74,hit*s)

func study(layer:int):
	var ribbon:=id==&"bookmark"
	var lap:=id==&"practice_loop"
	var p:Vector2=v(139,-171) if lap else center+v(0,-4)
	var q:=smoothstep(-13,2,dt)
	if layer==(0 if lap else 1):
		var hue:=BERRY if ribbon else (PINK if lap else AQUA)
		var size0:=s*(1.32 if lap else .88)
		at(p,-.1,size0)
		for i in range(2,-1,-1):
			panel(-47,-28+5*i,94,52,INK_BLUE,1.3,4,PAPER)
		if not lap:box(-1,-26,2,49,fade(MAUVE,.57))
		box(-44,-24,88,7,hue.darkened(.64))
		for j in 8:ball(v(-36+10*j,-20),2.26,MINT if j<6 else SUN)
		xf()
		var stages:=4 if lap else 3
		for i in stages:
			var pt:=p+(v(-33+i*21,11 if i%2==0 else -6) if lap else v(-20+25*i,9-4*i))*size0
			var trigger:=clampf(q*stages-i,0,1)
			Silk.note(a,pt,7.8*size0,hue,i+1,s*(.61+.39*trigger),.37*(1-trigger))
			if i==stages-1 and lap:text_at(pt+v(0,22)*s,"300",13,ICE,s*q)
		if ribbon:
			var at0:=p+v(-29,-42+12*q)*s
			at(at0,.14,s)
			var end:=24+43*q
			poly([v(-9,0),v(10,0),v(10,end),v(1,end-9),v(-10,end)],BERRY,1.1,Color("82214a"))
			box(-7,2,3,end-13,PINK)
			xf()
			Silk.streak(a,at0+v(-9,21),at0+v(8,16),4,PALE,s)
		elif lap:
			for sign0 in [-1,1]:
				var depart:=smoothstep(-13+sign0*6,8+sign0*6,dt)
				var pos:=curve3(p+v(sign0*37,0),p+v(sign0*94,-69),p+v(sign0*49,25),depart)
				ticket(pos,PINK if sign0<0 else MINT,sign0*.22,s*(1-depart if sign0<0 else depart),0)
		else:
			for j in 3:
				var z:=smoothstep(-18+j*4,-4+j*4,dt)
				var pt:=v(92+29*j,-162-20*j)
				Silk.note(a,pt,13*s,AQUA,j+2,z*s,.41*(1-z))
			for j in 3:ticket(v(112+2*j,-90-4*j),BLUE,.08,s*.76,0)
			ticket(curve3(p+v(12,-6),v(145,-233),v(117,-104),q),AQUA,.22*(1-q),s*.76,0)

func choose_three(layer:int):
	if layer!=0:return
	var easy:=id==&"ez_power"
	var p:=v(146,-167)
	if not easy:
		for i in [-1,1]:
			var dir:=.28 if i==1 else PI-.28
			feather_fan(p+v(i*21,-11),i,.52+.47*k,58,dir-.57*i,s)
			Silk.wash(a,Silk.SOFT,p+v(37*i,-15),70,77,0,BERRY if i<0 else BLUE,s*.71)
	else:
		at(p-v(0,54)*s,-.1,s)
		poly([v(-27,-13),v(32,-13),v(25,13),v(-34,13)],Color("155432"),2,MINT)
		heart(v(-14,0),6,MINT)
		xf()
		text_at(p+v(10,-54)*s,"EZ",18,PALE,s,-.1)
	for j in 3:
		var q:=smoothstep(-13,5,dt) if j==1 else 0.0
		var pt:=p+v(38*(j-1),absf(j-1)*6-18*q)
		var hue:Color=[AQUA,HONEY,MAUVE][j]
		if easy:
			for i in 3:ticket(pt+v(0,9+i*3),hue,.02*(j-1),s*.81,0,-1)
		ticket(pt,hue,(j-1)*.11,(.85+.25*q)*s,j+1)
		if not easy:star(pt-v(0,25)*s,5.7*s,SUN,5)
		Silk.glimmer(a,pt+v(14,-21),IVORY,.76,q*s)
