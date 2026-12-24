extends "res://Pippi/scenes/creature_visuals/performer/everyday.gd"

func press_keys(layer:int):
	if layer!=0:return
	var vibro:=id==&"vibro"
	var pair:=id==&"doubletap"
	var pad:Vector2=v(74,-123)
	if vibro:pad=(Vector2(a.d.indexTip)+Vector2(a.d.middleTip))*.5+v(0,2)
	var b:float=clampf(a.inputs.travel,0,1)
	at(pad,0,s)
	var step:=19 if not vibro else 10
	if pair:
		panel(-44,0,90,17,DARK,1.8,4)
		for i in range(-1,2):
			var p:=v(i*5,8)
			ring(p,4,AQUA if i!=0 else SUN,1.35)
	for i in 2:
		var x:=(-1 if i==0 else 1)*step
		var press:float=b if a.inputs.action==i else .0
		if vibro:press=.5+.5*sin(age*49+i*PI)
		var y:float=press*5
		var c:=AQUA if i else PINK
		if pair:c=SUN
		var r:=8 if vibro else 13
		panel(x-r-2,2,2*r+4,11,DARK,1.6,2)
		panel(x-r,y-5,2*r,12-press*4,c.darkened(.36),1.5,1)
		poly([v(x-r,y-4),v(x-r+4,y-8),v(x+r,y-8),v(x+r-2,y)],c,1.3)
		if press>.25:glint(v(x,-3),7*press,PALE)
	xf()

func tape(layer:int):
	if layer!=1:return
	var bar:Vector2=a.d.nib-a.d.tail
	var span:=minf(bar.length()*.37,n.distance_to(f))
	at(n,bar.angle())
	for j in 8:
		var x:=6+span*j/9
		var r:=smoothstep(j*.074, .23+j*.074,u)
		if r<.01:continue
		poly([v(x-4,-6),v(x,-6),v(x+6,6),v(x+1,6)],fade(PINK if j%2 else RED,r*s),.7,fade(PALE,r*s))
	var z:=TAU*u*2
	var p:=v(6+span*minf(.94,u*1.2),12+sin(z)*10)
	line(p,v(p.x+4,0),fade(PINK,s),4)
	ball(p,9*s,RED,1.1)
	ball(p,5*s,PAPER,1.2)
	xf()

func stacking(layer:int):
	if layer!=0:return
	var count:=7
	var place:=v(125,-95)
	for i in count:
		var d:=smoothstep(i*.094,.18+i*.094,u)
		if d<.01:continue
		var p:=place+v(0,-18*i-41*(1-d))
		at(p,0,s*d)

		var r:=34-i*2
		panel(-r,-8,r*2,21,ICE,1.9)
		for j in [-1,0,1]:box(-3+r*j*.54,-2,6,12,BLUE)
		panel(-r-3,-10,2*r+6,5,SUN,1.1,1)
		if i==6:
			line(v(0,-10),v(0,-39),PALE,2)
			poly([v(0,-39),v(23,-31),v(0,-23)],PINK,1.3)
		xf()

const NEON=[Color("fc4286"),Color("45d9ff"),Color("a4fc56"),Color("ffaf4e")]
func groove(q:float,channel:float)->Vector2:
	var x:=145+50*sin(q*TAU*1.16)*sin(q*PI)+56*q
	var y:=-107-q*155
	var spread:=channel*sin(q*PI)*cos(5.4*q+age*4.5)
	return v(x+spread,y+.21*spread)

func stream_black(layer:int):
	if layer==1:return
	var pos:=v(145,-107)
	var pulse:=hit*s
	var life:=s*(1.0-smoothstep(1,21,dt))
	var now:float=progress
	if layer==0:
		for channel in 4:
			var strand:=PackedVector2Array()
			for j in 43:
				strand.append(groove(j/42.0,(channel-1.5)*17))
			strip(strand,fade(NEON[channel],.1*life),6.4)
			strip(strand,fade(NEON[channel],.86*life),1.45)
		# A single advancing queue for the entire volley. Already-played
		# notes are removed. A repeated hit never resets the lead-in.
		var head:=maxf(0.0,now-1.0)
		var first:=int(floor(head))
		var count:int=a.play.total
		for j in range(6,-1,-1):
			var note:=first+j
			if note>=count:continue
			var travel:float=(note-head)/6.0
			if travel<0:continue
			var q:=groove(travel,(note%4-1.5)*17)
			var size:=life*(1.0-.43*travel)
			var col:Color=NEON[note%4]
			ball(q,11*size,INK,1.7*size,col)
			ball(q,2.5*size,PALE)
			arc(q,7.5*size,-age*6,3.8-age*6,col,1.6*size)
		var spin:=age*5.9+now*.65
		bloom(pos,72*s,NEON[maxi(beat,0)%4],pulse)
		xf(pos+v(0,4),0,v(1,.45)*s)
		ball(v(0,0),54,Color("161321"),2.2,Color("79768a"))
		xf(pos,0,v(1,.45)*s)
		record(v(0,0),53,spin,PINK)
		for i in 6:
			var angle:=spin+i*1.048
			arc(v(0,0),47.5,angle,angle+.58,NEON[i%4],2.2)
		xf()
		for j in 2:
			var k:=v(62+20*j,-93+4*hit*float(beat%2==j))
			Art.stamp(a,&"KeyX" if j else &"KeyZ",k,v(22,19)*s,0.0,s)
		return
	if beat<0:return
	var color:Color=NEON[beat%4]
	var f0:=1.0-hit
	xf(pos,0,v(1,.55))
	ring(Vector2.ZERO,14+51*f0,fade(color,pulse),2.8)
	xf()
	for j in 6:
		var q:=pos+Vector2.from_angle(beat*.52+j*1.047)*f0*38
		glint(q,5*pulse,color)
	var end:=smoothstep(0,3,dt)*(1.0-smoothstep(3,19,dt))
	if end>.01:
		for i in 4:
			var strike:=PackedVector2Array()
			for j in 24:
				var k:=j/23.0
				strike.append(pos+v((dt*11+66)*k,-k*(12+21*i)+sin(k*PI)*29*cos(age*13+i)))
			strip(strike,fade(NEON[i],end),3.4*end)
		glint(pos,26*end,PALE)

func lock_on(layer:int):
	if layer!=0:return
	var p:=v(166,-181)
	for i in 3:
		var d:=smoothstep(-18+i*4,-6+i*3,dt)
		var point:=p+Vector2.from_angle(TAU*i/3+age*4)*33*(1-d)
		ring(point,14+i*9+13*(1-d),fade(PALETTE[i],s),2.45)
	for i in 4:
		var axis:=Vector2.from_angle(i*PI*.5)
		line(p+axis*27,p+axis*42,fade(PALE,s),2.3)
	glint(p,(7+11*hit)*s,SUN)

func dive(layer:int):
	if layer!=0:return
	for j in 5:
		var ribbon:=PackedVector2Array()
		for i in 20:
			var w:=i/19.0
			ribbon.append(hip+v(-11-(87-9*j)*w,12+5*j+102*w*w))
		strip(ribbon,fade(PALETTE[j],s*.81),5.2)
	at(v(121,-209+28*(1-k)),.06-.14*k,s)
	panel(-47,-23,94,46,DARK,2,9,SUN)
	digits(v(0,0),222,SUN,2.93)
	xf()

func rest(layer:int):
	if layer!=0:return
	var p:Vector2=n.lerp(f,.46)+v(0,15)
	var cord:=PackedVector2Array()
	for j in 32:
		var q:=j/31.0*2-1
		cord.append(p+v(q*110,-52*q*q))
	strip(cord,fade(PALE,s),14)
	strip(cord,fade(BLUE,s),10)
	for j in [0,31]:ball(cord[j],10*s,AQUA,1.9)
	ball(cord[int((.5+.48*sin(age*4))*31)],8*s,SUN,1.7)

func curtain(layer:int):
	if layer!=0:return
	for side in [-1,1]:
		for j in 4:
			var pos:=v(31+side*(j*19+76*k),-270)
			var drop:=s*(159-15*j)
			var cloth:Color=Color("912956") if j%2==0 else RED
			poly([pos+v(-12,0),pos+v(12,0),pos+v(12,drop),pos+v(-12,drop+10)],fade(cloth,s),1.6,fade(INK,s))
			line(pos+v(-12,drop+7),pos+v(12,drop),fade(SUN,s),3.1)
	for j in 5:
		var stage:=v(-35+33*j,-271)
		glint(stage,s*9*smoothstep(-21+j*4,-12+j*4,dt),SUN)

func result(layer:int):
	if layer!=0:return
	var miss:=id==&"miss"
	var p:=v(158,-186)
	if miss:
		var slip:=smoothstep(-7,1,dt)
		ball(p+v(0,extra*74),21*s,fade(RED,.34*s),1.9,fade(PALE,s))
		at(p,-.15,s*slip)
		for j in [-1,1]:
			line(v(-15,15*j),v(15,-15*j),INK,11)
			line(v(-15,15*j),v(15,-15*j),RED,7.4)
		xf()
	else:
		at(p,-.14,s*(.87+.22*hit))
		ball(v(0,0),37,DARK,2.8,AQUA)
		ring(v(0,0),29,BLUE,1.8)
		digits(v(0,0),300,ICE,2.31)
		xf()
		confetti()

func played(layer:int):
	match id:
		&"hand_speed",&"doubletap",&"vibro":press_keys(layer)
		&"grip_tape":tape(layer)
		&"tower_of_heaven":stacking(layer)
		&"the_big_black":stream_black(layer)
		&"aim_lock":lock_on(layer)
		&"freedom_dive":dive(layer)
		&"rest_slider":rest(layer)
		&"opener":curtain(layer)
		&"miss",&"hit_three_hundred":result(layer)

func draw(node,layer:int):
	anchor(node)
	desk(layer)
	showpiece(layer)
	everyday(layer)
	played(layer)
	xf()
