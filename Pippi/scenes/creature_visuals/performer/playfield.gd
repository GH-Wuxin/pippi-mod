extends "res://Pippi/scenes/creature_visuals/performer/ensemble.gd"

# Hold the imprint where the stylus actually landed as the arm recovers.
# Counts, intervals and retargets come from the running playback.
var imprint:=Vector2.ZERO
var last_stamp:=-1
var stamped_at:=-1.0
var stamped_card:StringName
var born:=0.0

func keep_stamp(layer:int):
	if layer!=0:return
	if beat<0 or id!=stamped_card or age<stamped_at or beat!=last_stamp:
		imprint=a.d.nib
		last_stamp=beat
		stamped_card=id
		born=age
	stamped_at=age

func stroke_time(span:=.29)->float:
	return clampf((age-born)/span,0,1) if beat>=0 else 0.0

func peck_pair(layer:int):
	if layer!=0:return
	var low:=id==&"double_note"
	var q:=stroke_time(.24)
	var delta:=v(4,38) if low else v(37,-19)
	var tint:=AQUA if low else PINK
	var side:=1 if maxi(0,beat)%2==0 else -1
	var p:Vector2=imprint if beat>=0 else v(134,-142 if not low else -184)
	var next:=p+delta*side
	var show:=s*(1-smoothstep(2,14,dt))
	var rebound:=s*float(a.play.known_next or beat<0)*(1.0-q*.4)
	for j in 4:
		var m:=p.lerp(next,.2*j+.16)
		ball(m,1.45,fade(IVORY,.75*rebound))
	beat_circle(next,10.2,tint if side<0 else SUN,.7,rebound)
	beat_circle(p,13.5,tint if side>0 else SUN,smoothstep(-9,0,dt),show*(1-q))
	flash_ring(p,q,33,tint)
	radiate(p,q,44,9,IVORY,.23*beat)

func keys_play(layer:int):
	if layer!=0:return
	var chord:=id==&"chord_snap"
	var trill:=id==&"mmmmmmm"
	var press:float=a.inputs.travel
	var q:=stroke_time(.22)
	var at0:=v(76,-120)
	if trill:
		# Elastic vibrating string. The pinches travel away from the contact.
		var c0:=v(35,-122)
		var c1:=v(156,-122)
		for j in 3:
			var pts:=PackedVector2Array()
			for i in 28:
				var x:=i/27.0
				var osc:=sin(24*x-30*age+j*.85)*sin(PI*x)*(3.9+9*hit)
				pts.append(c0.lerp(c1,x)+v(0,osc+6*j))
			strip(pts,fade([SUN,PINK,AQUA][j],s*.78),1.86)
		for i in 2:
			var pin:Vector2=a.inputs.PADS[i]
			ball(pin,4.6*s,PALE)
			if a.inputs.action==i:
				glint(pin,13*s*press,IVORY)
		return
	if chord:
		at(at0+v(0,7),0,s)
		panel(-30,-5,60,18,DARK,1.75,3)
		for side:float in [-1,1]:
			var x:=side*14
			var hue:=PINK if side<0 else AQUA
			panel(x-13,-10+6*press,26,14,hue.darkened(.55-.35*press),1.35,3,hue)
			line(v(x-8,-6+6*press),v(x+8,-6+6*press),IVORY,1.35)
		xf()
		for i in 2:
			var base:=at0+v(14*(i*2-1),6)
			var end:=at0+v(53+31*q,-57+q*22)
			var hue:=PINK if i==0 else AQUA
			cord(base,base+v(32,-86+i*55),end,fade(hue,s*(.3+press*.65)),2.4,0,.2+.8*press)
			flash_ring(end,q,30.0+i*6,hue)
		return
	for i in 2:
		var pos:Vector2=a.inputs.PADS[i]
		var push:=press if a.inputs.action==i else 0.0
		var hue:=PINK if i==0 else AQUA
		glyph_key(pos+v(0,10),i==0,s*.94,push,push)
		var rise:=pos+v(47+27*i,-48-q*31)
		if push>.01:
			glow_line(pos+v(2,0),pos.lerp(rise,push),fade(hue,s*push),1.64)
			star(rise,s*push*9,IVORY)
			oval_arc(pos,v(21,9)*(.4+.6*push),0,0,TAU,fade(hue,s*push),2.1)

func touch_marks(layer:int):
	if layer!=2 or beat<0:return
	var i:int=(beat+a.play.step_offset)%2
	var p:Vector2=a.inputs.TOUCH[i]
	var q:=stroke_time(.28)
	var hue:=AQUA if i==0 else PINK
	for j in 2:
		var r:float=6+q*16+j*4
		oval_arc(p,v(r,r*.59),-.21,0,TAU,fade(hue,s*(1-q)),1.67)
	for j in 4:
		var b:=p+v(9+j*6,-(19+j*4)*sin(PI*q))
		ball(b,2.1*s*sin(PI*q),fade(ICE,s*.94))

func blocked_key(layer:int):
	if layer!=0:return
	var q:=stroke_time(.36)
	var p:=v(111,-151)
	var closed:=smoothstep(-14,1,dt)
	var fall:=q*q*27
	at(p+v(0,fall),-.18+.36*q,s)
	arc(v(0,-10-13*(1-closed)),11,PI,TAU,INK,7)
	arc(v(0,-10-13*(1-closed)),11,PI,TAU,SUN,3.75)
	for side:float in [-1,1]:
		line(v(11*side,-10-13*(1-closed)),v(11*side,0),SUN,3.75)
	panel(-18,-10,36,27,INK_BLUE,2.35,5,SUN)
	ball(v(0,0),4,PALE)
	line(v(0,1),v(0,9),PALE,3)
	xf()
	for j in range(1,5):
		var pt:=p+v(-j*12,fall+sin(j*.73)*(11-10*closed))
		oval_arc(pt,v(8,4.7 if j%2 else 2.2),-.32,0,TAU,fade(SUN,s),2)
	radiate(p,q,46,8,HONEY,0,28)

func closing_ring(layer:int):
	if layer!=0:return
	var p:=v(147,-158)
	var approach:=smoothstep(-23,0,dt)
	var q:=stroke_time(.36)
	if beat>=0:p=imprint
	beat_circle(p,22,PINK,approach,s*(1-q))
	arc(p,27,-PI*.5,-PI*.5+.02+TAU*approach,fade(SUN,s*(1-q)),2.14)
	for i in 4:
		var axis:=Vector2.from_angle(i*PI*.5+.7*(1-approach)+q*.28)
		var pt:=p+axis*(33+37*(1-approach)+25*q)
		line(pt,pt+axis*9,fade(PALE,s*(1-q)),2.0)
	flash_ring(p,q,55,SUN)
	radiate(p,q,65,14,PINK)

func stream_lane(layer:int):
	if layer!=0:return
	var p:=v(132,-142)
	var side:=1 if maxi(0,beat)%2==0 else -1
	var q:=stroke_time(.2)
	for i in 7:
		var x:float=(i-fposmod(progress,1.0))/6
		var pos:=p+v(105*x,22*sin(6.7*x+progress*.74))
		var hue:=AQUA if (i+int(progress))%2 else PINK
		var r:float=s*(11-5.4*x)*smoothstep(-.19,.0,x)
		if r>.1:
			ball(pos,r,fade(NIGHT,s*.81),1.65,fade(hue,s))
			ball(pos,r*.47,fade(hue,s))
	if beat>=0:
		flash_ring(imprint,q,25,SUN if side>0 else IVORY)
		radiate(imprint,q,48,6,PINK if side>0 else AQUA,float(beat))

func shifted_pulse(layer:int):
	if layer!=0:return
	var slip:=smoothstep(-6,3,dt)
	var q:=stroke_time(.31)
	var p:=v(144,-166)
	for j in range(-3,4):
		var pt:=p+v(j*17,0)
		var len0:=4 if j%2 else 10
		line(pt-v(0,len0),pt+v(0,len0),fade(PAPER,s*.6),1.95)
	var aim:=p+v(26*slip-13,-.2)
	line(p-v(0,24),p+v(0,24),fade(RED,s),2.2)
	star(aim,12*s,ICE,4,.14)
	flash_ring(aim,q,27,RED)
	for i in 3:
		var x:=v(aim.x-6+8*i,aim.y+20+i*6+24*q)
		strip([x-v(7,6),x,x+v(7,-6)],fade(HONEY,s*sin(PI*q)),2.35)

func point_chain(layer:int):
	if layer!=0:return
	var from:=v(83,-97)
	var bow:=v(141,-233)
	var last:=v(208,-183)
	var act:=smoothstep(-17,11,dt)
	for j in 10:
		var q:=float(j)/9
		var p:=curve3(from,bow,last,q)
		var wave0:=1-smoothstep(.02,.19,absf(act-q))
		var col:=AQUA if light else SUN
		if j==0 or j==9:beat_circle(p,10,col,wave0,s)
		else:ball(p,s*(1.94+2.46*wave0),fade(IVORY if wave0>.4 else col,s))
	var pt:=curve3(from,bow,last,act)
	glint(pt,9*s,IVORY)
	var take:=smoothstep(6,22,dt)
	ticket(curve3(last,last+v(-22,-70),f+v(12,-14),take),AQUA if light else SUN,.21-.39*take,s*get_ticket(act,take),2 if light else 0)

func get_ticket(act:float,take:float)->float:
	return smoothstep(.69,.91,act)*(1-smoothstep(.66,1.0,take))*.81

func short_slider(layer:int):
	if layer!=0:return
	var tail:=id==&"slider_tail"
	var start:=v(117,-185) if tail else v(124,-129)
	var end:=v(119,-93) if tail else v(206,-159)
	var bow:=v(211,-88) if tail else v(174,-221)
	var act:=smoothstep(-15,1,dt) if tail else smoothstep(-2,18,dt)
	var col:=BLUE if tail else PINK
	var vis:=s*(1-extra*.52)
	for edge in 2:
		cord(start,bow,end,fade(IVORY if edge==0 else NIGHT,vis*.89),18 if edge==0 else 14)
	cord(start,bow,end,fade(col,vis),6,0,act)
	for j in 5:
		var q:=j/4.0
		var p:=curve3(start,bow,end,q)
		ball(p,6*s if j%4==0 else 2*s,fade(SUN if q<=act else PAPER,vis))
	var ball0:=curve3(start,bow,end,act)
	ball(ball0,9*s,col,1.8,IVORY)
	ring(ball0,18*s,fade(ICE,s*.83),1.5)
	if tail:
		var shield:=smoothstep(-1,9,dt)
		var p:=end+v(27,-7-13*shield)
		at(p,.13,s*shield)
		poly([v(-14,-13),v(0,-18),v(14,-13),v(12,5),v(0,17),v(-12,5)],BLUE,1.8,PALE)
		strip([v(-7,-2),v(-1,5),v(8,-6)],IVORY,2.34)
		xf()
	else:
		radiate(start,stroke_time(.27),39,8,SUN)

func playfield(layer:int):
	keep_stamp(layer)
	match id:
		&"combo",&"double_note":peck_pair(layer)
		&"finger_switch",&"chord_snap",&"mmmmmmm":keys_play(layer)
		&"touch_device_mod":touch_marks(layer)
		&"fingerlock":blocked_key(layer)
		&"wait_for_approach":closing_ring(layer)
		&"stream_attack":stream_lane(layer)
		&"off_beat":shifted_pulse(layer)
		&"follow_points":point_chain(layer)
		&"slider_tick",&"slider_tail":short_slider(layer)
