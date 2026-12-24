extends "res://Pippi/scenes/creature_visuals/performer/resonance.gd"

const Guard=preload("res://Pippi/scenes/creature_visuals/performer/guard.gd")

func barrier(layer:int):
	if id==&"defend_pippi":
		if layer==0:Guard.surface(a,dt)
		return
	if id==&"pen_defense":
		if layer==2:Guard.parry(a,dt,light)
		return
	var hold:=band(dt,-15,-2,8,23)
	var point:Vector2=a.d.nib
	var base:=v(83,-103)
	var lift:=smoothstep(-11,3,dt)
	if layer==0:
		ripples(base,v(56,13),age*1.37,ICE,s,-.12)
		for i in 3:
			var frac:=fposmod(age*1.2+.333*i,1)
			var pos:=base+v((i-1)*15,-53*frac)
			strip([pos+v(-6,6),pos,pos+v(6,6)],fade(MINT,s*sin(frac*PI)),2.65)
	elif layer==2:
		cord(base,point.lerp(base,.53)+v(-20,22),point,fade(ICE,.68*s*lift),1.48)
		glint(point,9*hold,IVORY)

func pressure_keys(layer:int):
	var doubled:=id==&"doubletap"
	var pair:=v(74,-120)
	if layer==0:
		var ticks:Array=a.inputs.TAPS[id]
		var pad:=v(120,-185)
		if doubled:
			var separation:=smoothstep(19,34,t)
			for i in 2:
				var q:=smoothstep(18+8*i,27+8*i,t)
				var pos:=pad+v((i*2-1)*18*separation,-13*q)
				card(pos,SUN if i==0 else ICE,.17*(i*2-1),s*q)
				flash_ring(pos,smoothstep(21+i*8,35+i*8,t),32,SUN)
		else:
			for j in 6:
				var pulse0:=band(t,ticks[j]-3,ticks[j],ticks[j]+3,ticks[j]+9)
				var fill:=smoothstep(ticks[j]-2,ticks[j]+1,t)
				var loc:=pad+v((j-2.5)*11,18)
				var col:=PINK if j%2==0 else AQUA
				var height:=8+fill*(j*5+6)+pulse0*15
				panel(loc.x-3.7,loc.y-height,7.4,height,fade(INK_BLUE.lerp(col,fill),s),.83,1.1,fade(PALE,s))
				glint(loc-v(0,height),4.5*pulse0*s,IVORY)
	elif layer==2 and a.inputs.action>=0:
		var impact:Vector2=a.inputs.PADS[a.inputs.action]
		var q0:float=a.inputs.travel
		glint(impact,6.6*q0*s,ICE)
		oval_arc(impact,v(24,9)*q0,0,0,TAU,fade(SUN if doubled else PINK,q0*s),1.62)

func rate_control(layer:int):
	if layer!=0:return
	var brake:=id==&"tempo_brake"
	var p:=v(129,-182)
	var q:=smoothstep(-18,2,dt)
	var rate:=1.0-q if brake else q
	var tint:=ICE if brake else SUN
	var spin:=age*2.8+(maxf(0,dt+12)*(-.031 if brake else .076))
	cogs(p+v(35,23),37*s,-spin*1.92,s)
	cogs(p,69*s,spin,s)
	ball(p,22*s,fade(NIGHT,s),1.64,tint)
	for i in 13:
		var ph:=-PI-.64+i*.37
		var dir:=Vector2.from_angle(ph)
		line(p+dir*39*s,p+dir*(45+4*int(i%3==0))*s,fade(tint if i/12.0<=rate else MAUVE,s),2.6)
	var dir0:=Vector2.from_angle(-PI-.64+4.44*rate)
	glow_line(p-dir0*8,p+dir0*31*s,fade(RED,s),2.3)
	ball(p,4.3*s,IVORY,1.3,RED)
	for i in 4:
		var cx:=p+v((i-1.5)*17,56)
		var tilt:=v(-4.6,0) if brake else v(4.6,0)
		strip([cx-tilt-v(0,6),cx+tilt,cx-tilt+v(0,6)],fade(tint,s*(.5+.48*sin(age*9-i))),2.27)

func ticks(layer:int):
	if layer!=0:return
	var pos:=v(135,-182)
	var q:=smoothstep(-23,1,dt)
	var pulse0:=band(dt,-3,1,5,19)
	if id==&"count_in":
		for j in 3:
			var time:float=dt+(2-j)*11.0
			var at0:=pos+v((j-1)*39,-9*sin(smoothstep(-13,0,time)*PI))
			var active0:=band(time,-13,-7,1,6)
			beat_circle(at0,15*s,AQUA if j%2==0 else PINK,smoothstep(-12,0,time),s*(.31+.69*active0),3-j)
			flash_ring(at0,smoothstep(0,13,time),25,ICE)
		if dt>0:
			var toss:=smoothstep(0,15,dt)
			card(pos+v(-43*toss,-43*toss),ICE,.4*(1-toss),toss*s)
	elif id==&"low_ar" or id==&"guide_ring":
		var guide:=id==&"guide_ring"
		var p:=pos+v(0,-12)
		beat_circle(p,s*(25 if guide else 32),AQUA if guide else LILAC,q,s,1)
		if guide:
			for i in 7:
				var ph:=clampf(q-.028*i,0,1)*TAU
				ball(p+Vector2.from_angle(ph)*47,4.2-i*.46,fade(SUN,s*(1-i/9.0)))
			cord(f,p+v(0,66),p+v(47,0),fade(ICE,.77*s),2.08)
		else:
			seal(p,60-q*22,q*s,PINK,24,-q)
			for i in 3:
				var v0:=p+v(-17+i*17,54)
				strip([v0-v(5,3),v0+v(0,4),v0+v(5,-3)],fade(LILAC,s),2.8)
		flash_ring(p,smoothstep(-1,18,dt),72,ICE)
	else:
		var sync:=id==&"offset_shift"
		var chip:=v(139,-172)
		var width:=56*s
		var shift0:=sin(age*9)*(1-q)*34
		at(chip,0,s)
		panel(-67,-29,134,58,INK_BLUE,1.45,7,MAUVE)
		for i in range(-10,11):
			var y:=4 if i%5 else 9
			line(v(i*6,20),v(i*6,20-y),fade(IVORY,.67),1.19)
		if sync:
			for j in 2:
				var wave0:=PackedVector2Array()
				for i in range(49):
					var x:=i/48.0
					var y:=sin(x*TAU*3+(shift0*.053 if j==0 else 0.0))
					wave0.append(v(-60+120*x,-6+12*y))
				strip(wave0,PINK if j==0 else ICE,2.17)
			line(v(shift0,-26),v(shift0,27),SUN,1.35)
		else:
			var half:=11+30*q
			box(-half,-17,half*2,32,fade(AQUA,.24))
			for side:float in [-1,1]:
				strip([v((half-6)*side,-19),v(half*side,-19),v(half*side,18),v((half-6)*side,18)],ICE,2.53)
			ball(v((1-q)*-56,-3),7,SUN,1.1,IVORY)
		xf()
		var line_at:=chip+v(0,31)
		glow_line(line_at-v(width,0),line_at+v(width,0),fade(MINT,pulse0*s),2)
		if light and not sync:
			card(chip+v(-14,-30-17*q),HONEY,.16,s*q*.85)

func ribbon_guard(layer:int):
	if layer==1:return
	var turn:=smoothstep(-19,4,dt)
	var mid:=hip+v(12,-5)
	for i in 3:
		var shade:Color=[BLUE,ICE,AQUA][i]
		var curve:=v(132-i*8,35-3*i)
		var tilt:float=-.38-.039*i+.07*sin(age*6)
		var pivot:=mid+v(0,7*i)
		var start:=PI if layer==0 else 0.0
		var q:=clampf(turn*2-(0 if layer==0 else 1),.0,1.0)
		if q<.01:continue
		oval_arc(pivot,curve,tilt,start,start+PI*q,fade(shade,.28*s),9-1.4*i)
		oval_arc(pivot,curve,tilt,start,start+PI*q,fade(shade,.94*s),2.34)
		for j in 6:
			var loc:=orbit_pt(pivot,curve,start+fposmod(.38*age+j*.17,1.0)*PI*q,tilt)
			ball(loc,s*2,fade(IVORY,s*.87))
	if layer==0:
		var p:=mid+v(118,-48)
		var rise:=smoothstep(-7,10,dt)
		var reveal:=s*rise
		at(p+v(0,31*(1-rise)),.1,reveal)
		poly([v(-19,-15),v(0,-21),v(19,-15),v(15,9),v(0,21),v(-15,9)],BLUE,2,ICE)
		strip([v(-10,-2),v(-1,7),v(11,-8)],PALE,2.4)
		xf()
		radiate(p,smoothstep(-2,19,dt),56,10,AQUA)

func cut_intro(layer:int):
	if layer!=0:return
	var p:=v(137,-154)
	var q:=smoothstep(-7,1,dt)
	var take:=smoothstep(1,19,dt)
	var jump:=.15+.62*q
	at(p,0,s)
	panel(-62,-18,124,37,NIGHT,1.72,5,PAPER)
	for j in 25:
		var x:=j/24.0
		var bar:=3.0+absf(cos(j*2.81))*9
		var shade:=HONEY if x<jump else BLUE
		line(v(-54+108*x,-bar),v(-54+108*x,bar),shade,2.38)
	var v0:=v(-54+108*jump,0)
	line(v0+v(0,-21),v0+v(0,21),IVORY,2.91)
	for i in 2:
		var x:=v(-7+13*i,38)-v(0,3*hit)
		poly([x-v(6,9),x+v(7,0),x+v(-6,9)],SUN if hit>.4 else IVORY)
	line(v(17,29),v(17,47),SUN,3.32)
	xf()
	var start:=p+v(31,-32)
	var end:=p+v(39,-89) if light else f+v(5,-22)
	var pos:=curve3(start,p+v(4,-111),end,take)
	ticket(pos,HONEY,-.21+.33*take,s*q*.92,1)
	if not light and q>.04:
		ball(pos-v(11,19),8*q*s,fade(IVORY,s),1,fade(INK,s))
		ring(pos-v(11,19),4.1*s,fade(INK,s),1.52)
	flash_ring(start,smoothstep(0,15,dt),36,SUN)

func rail_switch(layer:int):
	if layer!=0:return
	var entry:=v(52,-109)
	var fork:=v(117,-127)
	var p:=v(177,-220)
	var z:=v(203,-111)
	var q:=smoothstep(-19,9,dt)
	var active_route:=1 if light else 0
	for j in 3:
		var start:=entry if j==0 else fork
		var end:=fork if j==0 else p if j==1 else z
		var elbow:=v(101,-110) if j==0 else v(157,-144) if j==1 else v(153,-129)
		var hue:=SUN if j==0 or j-1==active_route else MAUVE
		for m in 7:
			var x:=m/7.0
			var tang:=(elbow-start).lerp(end-elbow,x).normalized()
			var axis:=tang.orthogonal()
			var pin:=curve3(start,elbow,end,x)
			line(pin-axis*8,pin+axis*8,fade(hue,.55*s),2.75)
		for side:float in [-1,1]:
			var off:=(end-start).normalized().orthogonal()*4*side
			cord(start+off,elbow+off,end+off,fade(PALE,s*.88),1.42)
	var lever:=fork+v(18,-18).rotated(smoothstep(-16,-4,dt)*(.98 if light else -.21))
	line(fork,lever,fade(RED,s),3.22)
	ball(lever,4.55*s,RED)
	var show:=smoothstep(-16,-3,dt)
	var route:=z if light else p
	var point:=curve3(entry,v(101,-110),fork,q/.44) if q<.44 else curve3(fork,v(153,-129) if light else v(157,-144),route,(q-.44)/.56)
	ball(point,6*s,fade(SUN,s),1.48,fade(PALE,s))
	if light:
		ticket(point-v(0,23),MAUVE,-.19,show*s*.84,0)
	else:
		cogs(p,49*show*s,age*3.6,s)
		star(p,9*s,SUN)
	flash_ring(route,smoothstep(6,21,dt),39,MINT)

func quaver_gate(layer:int):
	if layer!=0:return
	var p:=v(133,-164)
	var shift:=smoothstep(-14,2,dt)
	for j in 4:
		var x:=p+v(23*(j-1.5),0)
		var col:=AQUA if j in [0,3] else PINK
		line(x-v(0,69),x+v(0,29),fade(col,s*.32),17)
		var d:=smoothstep(-22+3*j,-7+3*j,dt)
		var at0:=x+v(0,-68+90*d)
		line(at0-v(7,0),at0+v(7,0),fade(col,s),6.5)
		line(at0-v(6,2),at0+v(6,-2),fade(PALE,s),1.74)
		radiate(x+v(0,23),smoothstep(-7+j*3,5+j*3,dt),23,5,col)
	line(p+v(-48,24),p+v(48,24),fade(ICE,s),2.8)
	var spawn:=p+v(0,-43-20*extra)
	var face:=2 if light else 0
	ticket(spawn,BLUE if light else SUN,-.16+.22*extra,s*shift*1.09,face)
	if not light and shift>.03:
		ball(spawn-v(13,17),9*s*shift,fade(SUN,s),1.5,fade(NIGHT,s))
		ring(spawn-v(13,17),4.4*s*shift,fade(NIGHT,s*shift),1.71)

func fresh_combo(layer:int):
	if layer!=0:return
	var pos:=v(113,-178)
	var q:=smoothstep(-20,1,dt)
	for j in 7:
		var d:=smoothstep(j*.082,.43+j*.082,q)
		var p:=pos+Vector2.from_angle(j*.69+2.39)*51*(1-d*.41)
		var hue:=PINK.lerp(AQUA,j/6.0)
		if d<.98:beat_circle(p,11*s,hue,1.0,s*(1-d),j+1)
		else:star(p,4*s,hue,4,d*PI+.2)
	beat_circle(pos,s*(12+9*q),MINT,q,s,1)
	var sn:=smoothstep(-1,15,dt)
	flash_ring(pos,sn,54,ICE)
	radiate(pos,sn,71,13,AQUA)
	if light and a.play.combo_before>=100:
		for i in (3 if plus else 2):
			card(pos+v((i-1)*23,-34*sn),PALETTE[i],.23*(i-1),s*.77*sn)

func cadence(layer:int):
	match id:
		&"defend_pippi",&"pen_defense",&"pen_lift":barrier(layer)
		&"hand_speed",&"doubletap":pressure_keys(layer)
		&"speed_change",&"tempo_brake":rate_control(layer)
		&"low_ar",&"count_in",&"hit_window",&"guide_ring",&"offset_shift":ticks(layer)
		&"flow":ribbon_guard(layer)
		&"skip_intro":cut_intro(layer)
		&"quaver":quaver_gate(layer)
		&"sidetracked_day":rail_switch(layer)
		&"new_combo":fresh_combo(layer)
