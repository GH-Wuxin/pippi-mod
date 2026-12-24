extends "res://Pippi/scenes/creature_visuals/performer/halos.gd"

# Mechanical objects are driven by the card clock, never by a random timer.
func headset(layer:int):
	var nod:=sin(age*14.0)
	var ease:=smoothstep(-19,-3,dt)*(1-smoothstep(14,35,dt))
	var pressure:=pow(maxf(0,cos(age*14.0)),5)
	var center0:=h+v(-2,-31-9*(1-ease)).rotated(head)
	if layer==0:
		for sign_x:float in [-1.0,1.0]:
			var from:=center0+v(39*sign_x,4).rotated(head)
			for i in 12:
				var x:float=sign_x*(i*7+12)
				var hh:float=3+absf(cos(age*10+i*.72))*sin(PI*i/12)*(23+pressure*29)
				var col:=PINK if i%4<2 else AQUA
				line(from+v(x,-hh),from+v(x,hh),fade(col,.64*s),3.6)
				ball(from+v(x,-hh-5),1.6,fade(IVORY,s))
			arc(from,30+6*nod,-1.2 if sign_x>0 else PI-1.2,1.2 if sign_x>0 else PI+1.2,fade(AQUA,s*.58),1.7)
		var speaker:=v(116,-116)
		jewel(CONE,speaker,(67+8*pressure)*s,0,s)
		flash_ring(speaker,fposmod(age*2.226,1),53,AQUA)
	elif layer==2:
		var left:=center0+v(-30,1).rotated(head)
		var right:=center0+v(37,-2).rotated(head)
		var bridge:=center0+v(-4,-80).rotated(head)
		cord(left,bridge,right,fade(INK,s),6.3)
		cord(left,bridge,right,fade(PINK,s),2.8)
		var plug:=left+v(-1,8)
		cord(plug,plug+v(-9,57),hip+v(-15,1),fade(INK,s),1.8)
		sprite_piece(CUP,right,v(15,23)*s,head-.09,s)
		sprite_piece(CUP,left,v(32,29)*s,head+.12,s)
		glint(left+v(-7,-10),s*(2+pressure*4),ICE)

func sync_gears(layer:int):
	if layer!=0:return
	var p:=v(131,-176)
	var speed:=smoothstep(-14,1,dt)
	var turn:=age*1.8+maxf(0,dt+14)*.069
	for i in 5:
		var l:=fposmod(t/31+(maxf(0,dt+6)/22)+i*.2,1)
		var x:float=-109+l*299
		var tint:=PINK if i%2 else BLUE
		var pos:=v(x,-90+12*sin(i))
		glow_line(pos,pos+v(22+34*speed,-9),fade(tint,s*sin(l*PI)),1.4)
		strip([pos+v(13,-10),pos+v(26,-9),pos+v(19,0)],fade(IVORY,s*sin(l*PI)),2.2)
	cogs(p+v(18,-4),82*s,turn,s)
	cogs(p+v(-32,18),43*s,-turn*1.91+.29,s)
	badge_on(2,p+v(18,-4),.07*wave,32*s,s)
	radiate(p,smoothstep(-2,17,dt),76,13,MAUVE)
	# Light+ is a replay. Two separate halos replace the additional tap.
	if light:
		for j in 2:
			var v0:=smoothstep(j*5,17+j*5,dt)
			flash_ring(p+v(18+9*j*int(plus),-4),v0,67,ICE if j else PINK)

func glyph_key(p:Vector2,z:bool,size:float,pressed:float,led:float):
	if size<.01:return
	var c:=PINK if z else AQUA
	at(p,.0,size)
	panel(-16,-12,32,25,NIGHT,1.55,4,INK)
	var y:=-4+4*pressed
	panel(-15,y-11,30,22,INK_BLUE.lerp(c,.19+.54*pressed),1.48,3,c)
	if z:
		strip([v(-6,y-6),v(6,y-6),v(-6,y+6),v(6,y+6)],IVORY,2.6)
	else:
		line(v(-6,y-6),v(6,y+6),IVORY,2.7)
		line(v(-6,y+6),v(6,y-6),IVORY,2.7)
	line(v(-9,11),v(9,11),c.lerp(IVORY,pressed) if led>.5 else DARK,2.25)
	xf()

func switches(layer:int):
	var seq:=id==&"key_sequence"
	var echo:=id==&"muscle_memory"
	var warm:=id==&"warmup"
	var taps:Array=a.inputs.TAPS[id]
	var pos:=v(128,-195)
	var push:float=a.inputs.travel
	if layer==0:
		var span:=1 if warm else 2
		for i in span:
			var at0:Vector2=a.inputs.PADS[i]
			var down:=push if a.inputs.action==i else .0
			var col:=PINK if i==0 else AQUA
			glyph_key(at0+v(0,8),i==0,s*.94,down,down)
			if down>.05:
				bloom(at0,23,col,down)
				oval_arc(at0,v(26,11)*(.3+.7*down),0,.0,TAU,fade(col,down),2)
		if warm:
			var locked:=smoothstep(29,46,t)
			for i in 3:
				var b:=v(101+i*16,-156-19*locked)
				ring(b,s*(8-i),fade(RED.lerp(SUN,locked),s),1.45)
			return
		if seq:
			for i in 3:
				var flag:=smoothstep(taps[i]-1.4,taps[i]+.3,t)
				var pt:=pos+v((i-1)*36,-flag*6)
				var wake:=band(t,taps[i]-3,taps[i],taps[i]+1,taps[i]+6)
				glyph_key(pt,i!=1,s*(.74+.17*flag),wake,flag)
				if flag>.01:
					var foot:Vector2=a.inputs.PADS[i%2]
					cord(foot,v(pt.x+13,foot.y-33),pt,fade(ICE,wake*s),1.45)
					ring(pt,16+.45*absf(t-taps[i]),fade(SUN,wake*s),1.4)
			var end:=smoothstep(44,49,t)
			glow_line(pos+v(-48,17),pos+v(-48+96*end,17),fade(SUN,s*end),1.66)
			radiate(pos,smoothstep(47,63,t),63,16,SUN)
		elif echo:
			var q:=smoothstep(32,47,t)
			var n0:=v(121,-196)
			for i in 2:
				var ph:=float(taps[i])
				var preview:=band(t,ph-7,ph,ph+15,ph+32)
				var cursor:=n0+v(-18+i*35,0)
				beat_circle(cursor,13*s,PINK if i==0 else AQUA,1,s*preview,i+1)
				var tip:Vector2=a.inputs.PADS[i]
				cord(cursor,cursor+v(-16,-26),tip,fade(MAUVE,s*q),1.37)
				var z:=smoothstep(ph+13,ph+24,t)
				glint(curve3(cursor,cursor+v(-16,-26),tip,z),6*s*q,MAUVE)
				if light:
					card(v(160,-118-55*q),ICE,-.16,.74*s*q)
		else:
			for j in 2:
				for i in 13:
					var x:=i*7.5
					var offset:=sin(age*8.6-i*.49+j*PI)
					var point:=pos+v(x-44,offset*17)
					ball(point,(1.8+push)*s,PINK if j==0 else AQUA)
			if light:card(pos+v(7,-32*k),SUN,.15,s*.81*k)
	elif layer==2 and push>.1:
		var mark:Vector2=a.inputs.fingertip(a.rig)
		glint(mark,push*s*4.4,PALE)

func oscillator(layer:int):
	var tremor:=id==&"vibro"
	var pos:=v(135,-172)
	var q:=smoothstep(-16,3,dt)
	if layer==0:
		var th:=age*(32.0 if tremor else 13.7)
		var strength:=.5+.5*sin(th)
		var radius:=26+6*strength
		for i in 2:
			var heig:=1 if i==0 else -1
			var strand:=PackedVector2Array()
			for j in 59:
				var x:=j/58.0
				var wave0:=sin(x*(19+8*q)+th)*sin(x*PI)
				var height:=wave0*(7+12*q)+heig*q*26
				strand.append(pos+v(-63+126*x,height))
			var hue:=PINK if i==0 else ICE
			strip(strand,fade(hue,s*.23),5)
			strip(strand,fade(hue,s),1.64)
		if tremor:
			for j in 2:
				var where:=pos+v((j*2-1)*q*43,0)
				jewel(CONE,where,radius*1.53*s,0,s)
				ring(where,(radius+1)*s,fade(ICE if j else PINK,s*.73),1.15)
			glow_line(pos-v(0,14),pos+v(0,14),fade(SUN,s*q),1.68)
			digits(pos+v(0,-50),2,fade(SUN,q*s),1.24)
			strip([pos+v(-14,-53),pos+v(-7,-46)],fade(SUN,q*s),1.8)
			line(pos+v(-14,-46),pos+v(-7,-53),fade(SUN,q*s),1.8)
		else:
			for j in 5:
				var u0:=smoothstep(-17+j*3,1+j*3,dt)
				var z:=v(-33+17*j,28)
				var span:=u0*((17+7*j) if light else 29)
				glow_line(pos+z,pos+z-v(0,span),fade(SUN if light else AQUA,s),4)
			radiate(pos,smoothstep(-2,23,dt),79,17,PINK)
	elif layer==2 and tremor:
		for tap in [a.d.indexTip,a.d.middleTip]:
			var q0:=fposmod(age*8,.99)
			oval_arc(tap,v(16,6)*q0,0,0,TAU,fade(AQUA,(1-q0)*s),1.28)

func pulse_stone(layer:int):
	var burning:=id==&"burning_heart"
	var farewell:=id==&"see_you_next_time"
	var launch:=smoothstep(-18,2,dt)
	var col:=SUN if burning else (MINT if farewell else PINK)
	var pos:Vector2=(h+v(5,23)).lerp(v(118,-190),launch)
	if layer==0:
		if burning:
			for j in 13:
				var angle:=sin(2.2*j)*.63
				var z:=fposmod(age*1.87+j*.1331,1)
				var base:=pos+v(24*cos(j*4),13)
				var top:=base+v(28*sin(z*4+j),-66)*z
				var radius:=s*(1-z)*(7+4*cos(j*1.8))
				oval_arc(top,v(radius*.71,radius*1.55),angle,0,TAU,fade(RED,.4*s),2.8)
				ball(top,radius*.69,fade(SUN,s))
			bloom(pos,51,RED,s*.87)
		elif farewell:
			for j in 7:
				var z:=fposmod(j*.14285+age*.34,1)
				var at0:=hip+v(-49+20*j+12*sin(j+z*4),44-z*166)
				glow_line(at0-v(4,0),at0+v(4,0),fade(MINT,s*sin(z*PI)),2.2)
				glow_line(at0-v(0,4),at0+v(0,4),fade(MINT,s*sin(z*PI)),2.2)
			if light:digits(pos+v(0,42),1,fade(IVORY,s*launch),1.4)
		else:
			var points:=PackedVector2Array()
			for j in 46:
				var x:float=-74+j*3.4
				var pulse0:=x-25*cos(age*6)
				var peak:float=30*maxf(0,1-absf(pulse0)*.19)-14*maxf(0,1-absf(pulse0-7)*.14)
				points.append(pos+v(x,-peak+4*sin(.2*x+age)))
			strip(points,fade(PINK,.31*s),5.4)
			strip(points,fade(PALE,s),1.45)
			if light:
				var q:=smoothstep(2,21,dt)
				glow_line(pos+v(19,0),pos+v(20+81*q,-24*q),fade(PINK,s*sin(PI*q)),2.3)
	elif layer==1:
		accent_heart(pos,s*(34+19*launch),age*(10 if burning else 7.1),.12*wave)
		if farewell:
			feather_fan(pos+v(-24,0),-1,launch,36,-2.8,s)
			feather_fan(pos+v(24,0),1,launch,36,-.34,s)
		radiate(pos,smoothstep(0,22,dt),67,13,col,0,6)

func link_buckles(layer:int):
	if layer!=1:return
	var save:=id==&"salvage_combo"
	var pos:=v(94,-154)
	var q:=smoothstep(-14,2,dt)
	for bit:float in [-1.0,1.0]:
		for i in 4:
			var x:=bit*(8+17*i+(1-q if save else q)*18)
			var y:=bit*14*sin(q*PI)*(1.0-.17*i)
			var theta:=bit*.22*cos(age*8+i)
			var spot:=pos+v(x,y)
			var rr:=v(12,6 if i%2 else 3.6)*s
			oval_arc(spot,rr,theta,0,TAU,fade(NIGHT,s),5)
			oval_arc(spot,rr,theta,0,TAU,fade(AQUA if bit<0 else SUN,s),3.06)
			oval_arc(spot,rr,theta,PI,5.7,fade(IVORY,s),1.24)
	var center0:=pos+v(0,-21*q)
	prism(center0,37*q,21,0,q*s)
	radiate(pos,smoothstep(-1,17,dt),50,15,ICE)

func tracking_lens(layer:int):
	if layer!=0:return
	var lock:=smoothstep(-18,0,dt)
	var pos:=v(135,-178)
	var pivot:=pos+v(-27*(1-lock),sin(age*9)*23*(1-lock))
	for i in 4:
		var th:=PI*.5*i+PI*.25*lock
		arc(pos,30+13*(1-lock),th,th+1.12,fade(AQUA,s),2.25)
		var d:=Vector2.from_angle(th)
		line(pos+d*24,pos+d*36,fade(IVORY,s),1.36)
	if light:
		card(pos+v(22*(1-lock),8),MAUVE,.22,.91*s)
		card(pos-v(7,7),AQUA,-.13,.97*s)
	else:
		for i in 3:
			var base:=pos+v((i-1)*32,42)
			var tint:=PINK if i==1 else AQUA
			panel(base.x-13,base.y-3,26,6,INK_BLUE,.87,2,fade(PALE,s))
			box(base.x-11,base.y-2,(5 if i==1 else (14 if i==0 else 19)),4,tint)
		ring(pivot,13*s,fade(RED,s),2)
		glow_line(pivot-v(18,0),pivot+v(18,0),fade(RED,s))
		glow_line(pivot-v(0,18),pivot+v(0,18),fade(RED,s))
	flash_ring(pivot,smoothstep(0,18,dt),52,AQUA)

func pp_vault(layer:int):
	if layer!=0:return
	var top:=v(123,-219)
	var climb:=id==&"score_push"
	var count:=5 if id==&"bp_fifty" else 3
	for i in count:
		var q:=smoothstep(-23+i*3,2+i*3,dt)
		var start:=v(80+21*i,-100)
		var p:=curve3(start,top+v(50-i*18,8),top+v((i-2)*19,0),q)
		var size:=s*(.18+.82*q)
		if climb:
			glow_line(start,p,fade(AQUA,q*s),1.66)
			prism(p,(25+10*i)*size,16,0,s)
		else:
			var tint:=SUN if i==count-1 else MAUVE
			var z:=.24+.76*absf(cos((1-q)*TAU))
			xf(p,-.18,v(z,1)*size)
			ball(Vector2.ZERO,12,tint,1.86,INK)
			ring(Vector2.ZERO,9,IVORY,1)
			star(Vector2.ZERO,6,IVORY,4,.18)
			xf()
	if not climb:
		var seal0:=smoothstep(-5,2,dt)
		at(top+v(-9,33),-.095,s*seal0)
		panel(-28,-12,56,24,INK_BLUE,1.37,4,SUN)
		for i in 2:
			var pt:=v(-12+i*14,-1)
			ring(pt+v(3,0),4.6,PINK,2.15)
			line(pt+v(-1,-4),pt+v(-1,9),PINK,2.15)
		xf()
	else:
		strip([top+v(-7,22),top-v(0,2),top+v(7,22)],fade(SUN,s),2.2)

func hit_echo(layer:int):
	if layer!=0:return
	var pos:=hip+v(56,5)
	var freq:=1.276
	var phase:=fposmod(age*freq*2,1)
	var perfect:=not light or plus or int(age*freq*2)%2==1
	ripples(pos,v(63,18),phase,ICE if perfect else PINK,s)
	if perfect:
		prism(pos+v(56,-52*phase),29,16,.28,s*sin(phase*PI))

func resonance(layer:int):
	match id:
		&"nightcore_mod":headset(layer)
		&"double_time_mod":sync_gears(layer)
		&"warmup",&"slash_alt",&"key_sequence",&"muscle_memory":switches(layer)
		&"vibro",&"burst":oscillator(layer)
		&"burning_heart",&"ai_no_sukima",&"see_you_next_time":pulse_stone(layer)
		&"combo_break",&"salvage_combo":link_buckles(layer)
		&"autopilot_mod":tracking_lens(layer)
		&"bonus_pp",&"bp_fifty",&"score_push":pp_vault(layer)
		&"hit_sound":hit_echo(layer)
