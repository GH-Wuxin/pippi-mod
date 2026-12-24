extends "res://Pippi/scenes/creature_visuals/performer/library.gd"

const DESKS=[
	&"finger_switch",&"fingerlock",&"replay",&"box_select",&"delete_beatmap",
	&"bookmark",&"ez_power",&"song_select",&"add_to_collection",&"community_rhythm_game",
	&"host_rotate",&"spectate",&"mutual",&"multiplayer",&"slash_alt",
	&"supporter",&"easy_mod",&"half_time_mod",&"tempo_brake",&"chord_snap",
	&"sight_read",&"practice_loop",&"map_editor",&"heat_abnormal",&"true_dj_mag"
]

func lobby_seat(p:Vector2,col:Color,amount:float):
	if amount<.01:return
	Silk.wash(a,Silk.DISC,p,17*amount,17*amount,0,INK_BLUE,s)
	Silk.wash(a,Silk.RIM,p,16*amount,16*amount,0,col,s)
	Silk.wash(a,Silk.GLASS,p+v(0,7)*amount,10*amount,5*amount,0,col,s)
	Silk.wash(a,Silk.GLASS,p-v(0,4)*amount,6*amount,6*amount,0,IVORY,s)
	Silk.sheen(a,p,v(16,16)*amount,0,-2.8,-1.2,PALE,s,1.42)

func lobby(layer:int):
	var p:=v(143,-167)
	var pass0:=smoothstep(-7,19,dt)
	if id==&"host_rotate":
		crown(layer)
		if layer!=0:return
		var dest:=v(198,-139)
		lobby_seat(dest,AQUA,s*1.19)
		for j in 4:
			var q:=clampf(1.34*pass0-j*.09,0,1)
			var pos:=curve3(f,v(118,-244+j*12),dest,q)
			mote(pos,5-j*.5,SUN,s*sin(q*PI))
			Silk.glimmer(a,pos,IVORY,.47,s*sin(q*PI))
		Silk.wash(a,Silk.SOFT,dest,39,39,0,SUN,s*pass0)
		return
	if layer!=0:return
	if id==&"spectate":
		var lens:=v(131,-184)
		var focus:=smoothstep(-13,7,dt)
		var r:=s*53
		Silk.wash(a,Silk.DISC,lens,r,r,0,Color("4b253f"),s)
		Silk.wash(a,Silk.GLASS,lens,r*.91,r*.91,0,Color("774a38"),s)
		Silk.wash(a,Silk.SURFACE,lens,r*.9,r*.9,0,HONEY,.77*s)
		Silk.sheen(a,lens,v(r,r)*.94,0,-2.6,1.7,SUN,s,1.9)
		for j in 3:
			var point:=lens+v((j-1)*19,(j-1)*23)*s
			var zoom:=maxf(1-absf(j-focus*2),0)
			Silk.note(a,point,(9+2*j+3*zoom)*s,AQUA,j+1,s)
		var reticle:=lens+v(19,23)*(2*focus-1)*s
		Silk.wash(a,Silk.RIM,reticle,20*s,20*s,0,PALE,s)
		Silk.streak(a,lens+v(-38,-9),lens+v(18,-29),7,IVORY,s*.53)
		at(lens,0,s)
		line(v(-37,36),v(-65,60),INK,10)
		line(v(-37,36),v(-65,60),TAN,6)
		xf()
	elif id==&"mutual":
		for i in 2:
			var pt:=p+v(43*(2*i-1),-7+14*i)
			var q:=smoothstep(-14+i*13,1+i*13,dt)
			var hue:=PINK if i==0 else AQUA
			var origin:=p+v(-43*(2*i-1),7-14*i)
			var loc:=curve3(origin,p+v(0,60*(2*i-1)),pt,q)
			Silk.wash(a,Silk.SOFT,pt,58,47,0,hue,s*(.25+.48*q))
			lobby_seat(pt,hue,s*1.35)
			Silk.sheen(a,pt,v(33,37)*s,0,-2.9,1.88,hue,q*s,5)
			Silk.glimmer(a,loc,SUN,.88,s*sin(q*PI))
			Silk.wash(a,Silk.SURFACE,pt,31*s,35*s,0,hue,.82*s*q)
		heart(p,7*s,BERRY)
	else:
		var seats:int=maxi(1,a.play.participants)
		var count:=mini(6,seats)
		for i in 2:
			var selected:=k if i==1 else 1.0-k
			var pt:=p+v(-13*selected,-41+33*i)
			var hue:=BERRY if i==1 else MAUVE
			at(pt,0,s)
			poly([v(-48,-14),v(62,-14),v(56,14),v(-54,14)],hue.darkened(.48-.42*selected),1.45,IVORY)
			xf()
			text_at(pt-v(13,1)*s,"Multi" if i==1 else "Solo",16,PALE,s)
			for j in i+1:lobby_seat(pt+v(29+13*j,0)*s,hue,s*.49)
		for i in count:
			var pos:=p+v((i-(count-1)*.5)*24,27)
			var q:=clampf(pass0*1.3-float(i)*.29/count,0,1)
			var hue:Color=PALETTE[i%5]
			lobby_seat(pos,hue,s*.69)
			mote(pos.lerp(p+v(0,57),q),4.8,hue,s*sin(q*PI))
		Silk.glimmer(a,p+v(0,57),SUN,1.14,s*sin(pass0*PI))
		if seats>6:text_at(p+v(0,63),str(seats),14,IVORY,s)

func supporter_letter(layer:int):
	if layer!=1:return
	var loc:=center+v(6,6)
	at(loc,-.17,s)
	panel(-27,-16,54,35,IVORY,1.42,3)
	poly([v(-27,-14),v(0,-13-24*k),v(27,-14),v(0,7)],PAPER,1.2)
	poly([v(-27,17),v(0,-3),v(27,17)],PALE,1)
	xf()
	for j in 12:
		var theta:=j*PI/6+age*1.7
		var point:=orbit_pt(loc,v(49,31)*s,theta,-.33)
		Silk.wash(a,Silk.RIM,point,3.3,3.3,0,PALETTE[j%5],s)
	accent_heart(loc+v(8+50*k,-8-27*k),30*s,age*9)
	Silk.glimmer(a,loc+v(66,-41),PALE,.76,s*hit)

func extra_lives(layer:int):
	if layer!=0:return
	var amount:=1 if light else 2
	for j in amount:
		var pos:=v(96+38*j,-178+8*j-5*wave)
		var alpha0:=s*smoothstep(-21+j*6,-6+j*6,dt)
		if alpha0<.01:continue
		Silk.wash(a,Silk.SOFT,pos,50,59,0,MINT,alpha0*.56)
		Silk.wash(a,Silk.SURFACE,pos,19,19,0,MINT,alpha0)
		Silk.sheen(a,pos,v(18,18),0,-2.8,-.81,ICE,alpha0,2)
		heart(pos,alpha0*(11+wave),MINT)
		Silk.glimmer(a,pos+v(10,-13),PALE,.42,alpha0)
	text_at(v(96+(amount-1)*19,-139),"EZ",18,MINT,s)

func hour_glass(layer:int):
	if layer!=0:return
	var p:=v(124,-153)
	var tilt:=-PI*(1-smoothstep(-26,-4,dt))+.18*(1-k)
	var pour:=smoothstep(-7,32,dt)
	Silk.wash(a,Silk.SOFT,p,97,104,0,LILAC,.4*s)
	at(p,tilt,s)
	for side in [-1,1]:
		var x:float=side*29.0
		line(v(x,-44),v(x,44),INK,6)
		line(v(x,-43),v(x,43),TAN,4.1)
		line(v(x-1,-41),v(x-1,41),SUN,1.24)
		for j in 2:ball(v(x,side*(12+19*j)),4.8,HONEY,1)
		panel(-36,side*43-5,72,10,TAN,1.9,4)
		box(-32,side*43-3,64,2,HONEY)
		poly([v(-24,side*38),v(24,side*38),v(20,side*19),v(4,side*2),v(-4,side*2),v(-20,side*19)],fade(LILAC,.29),1.3,PAPER)
		line(v(-19,side*34),v(-15,side*21),IVORY,2.75)
	var fill:=lerpf(19,3,pour)
	poly([v(-fill,-fill),v(fill,-fill),v(0,0)],HONEY)
	poly([v(-21,37),v(0,34-17*pour),v(21,37)],SUN)
	for i in 9:
		var pt:=v(1.42*sin(i*3.6),fposmod(age*65+i*3.9,34-16*pour))
		ball(pt,1.16,IVORY if i%2==0 else SUN)
	xf()
	Silk.glimmer(a,p+v(-22,-32).rotated(tilt)*s,PALE,.65,s)

func brake_record(layer:int):
	if layer!=0:return
	var pt:=v(123,-141)
	var first:=minf(dt,0)
	var turn:=first*.24+1.7*(1-exp(-maxf(dt,0)*.14))
	var dark:=Color("0e1224")
	var angle:=-.24
	var size0:=v(63,53)*s
	Silk.wash(a,Silk.SOFT,pt,101,97,0,Color("158bca"),.62*s)
	Silk.wash(a,Silk.DISC,pt,size0.x,size0.y,angle,dark,s)
	for i in 8:
		var z:=.37+i*.085
		Silk.wash(a,Silk.RIM,pt,size0.x*z,size0.y*z,angle,INK_BLUE.lerp(BLUE,float(i%2)*.23),s)
	for j in 4:
		var theta:=turn+j*PI*.5
		var col:=HONEY if j%2 else AQUA
		for i in 3:
			Silk.sheen(a,pt,size0*(.62+.14*i),angle,theta+.11*i,theta+.53+.23*i,col,s*(.68-i*.14),2.2)
	Silk.wash(a,Silk.GLASS,pt,22*s,18*s,angle,Color("ff8226"),s)
	Silk.sheen(a,pt,v(16,13)*s,angle,turn,turn+1.69,IVORY,s,2)
	mote(pt,3,IVORY,s)
	at(pt,angle,s)
	var needle:=v(52-19*k,-19)
	line(v(69,-43),needle,INK,7.5)
	line(v(69,-43),needle,IVORY,4.5)
	ball(v(69,-43),7.65,DARK,1.7,PALE)
	ball(needle,4.8,HONEY,1.2)
	xf()
	Silk.wash(a,Silk.SURFACE,pt,size0.x,size0.y,angle,ICE,s*extra)
	Silk.sheen(a,pt,size0,angle,-1.32,1.29,ICE,s*k,3.4)
	Silk.glimmer(a,f+v(15,0),IVORY,.85,s*hit)

func sip_can(layer:int):
	var drink:=smoothstep(-18,-1,dt)*(1-smoothstep(6,20,dt))
	if layer==1:
		var tilt:=-.31-1.02*drink
		var p:=n+v(0,-4).rotated(tilt)
		at(p,tilt,s)
		panel(-10,-16,21,33,Color("b12c41"),1.54,4)
		panel(-9,-18,18,4,PAPER,1.04,2)
		box(-7,-17,4,1.8,INK_BLUE)
		box(-9,14,18,2,IVORY)
		box(5,-13,3,26,Color("ff8272"))
		ball(v(-1,-3),6.8,Color("f2ccc3"))
		poly([v(-3,-9),v(3,-9),v(-2,-3),v(3,-3),v(-4,5),v(-1,-2),v(-5,-2)],RED)
		xf()
	elif layer==0:
		var p:=v(126,-188)
		Silk.wash(a,Silk.SOFT,p,84,72,0,RED,s*.62*drink)
		for i in 9:
			var q:=fposmod(age*1.2+i*.35,1.0)
			var pt:=p+v(40*sin(i*2.45),41-83*q)
			Silk.wash(a,Silk.RIM,pt,4,4,0,HONEY,s*sin(q*PI))
		text_at(p,"×2",34,SUN,s*k,-.06)
		text_at(p+v(2,24),"BPM",15,IVORY,s*k)

func dj_set(layer:int):
	dj(layer)
	if layer==2:
		var p:=h+v(-4,-42).rotated(head)
		at(p,head-.09,s)
		poly([v(-34,0),v(-28,-19),v(10,-26),v(28,-12),v(24,7),v(-21,8)],Color("15142a"),1.6)
		poly([v(-10,4),v(38,-4),v(47,1),v(19,7),v(-11,8)],DARK,1.55)
		line(v(-25,1),v(22,-8),SUN,2)
		star(v(-11,-3),7.2,SUN,5)
		xf()
		sprite_piece(PLUME,p+v(-22,-14),v(18,40),-.9,s)
	elif layer==0:
		for i in (1 if light else 3):
			var b:=smoothstep(-16+i*6,9+i*6,dt)
			var p:=curve3(v(176,-159+13*i),v(126,-226),hip+v(66,4),b)
			ticket(p,PALETTE[(2+i)%5],.23*(i-1),s*(1-b)*.86,0)
			mote(p,4,PALETTE[i],s*sin(PI*b))

func desks(layer:int):
	match id:
		&"finger_switch",&"fingerlock",&"chord_snap":keyed(layer)
		&"slash_alt":pedals(layer)
		&"box_select",&"replay",&"map_editor":editing(layer)
		&"delete_beatmap",&"song_select",&"add_to_collection":song_library(layer)
		&"sight_read",&"practice_loop",&"bookmark":study(layer)
		&"ez_power",&"community_rhythm_game":choose_three(layer)
		&"host_rotate",&"spectate",&"mutual",&"multiplayer":lobby(layer)
		&"supporter":supporter_letter(layer)
		&"easy_mod":extra_lives(layer)
		&"half_time_mod":hour_glass(layer)
		&"tempo_brake":brake_record(layer)
		&"heat_abnormal":sip_can(layer)
		&"true_dj_mag":dj_set(layer)
