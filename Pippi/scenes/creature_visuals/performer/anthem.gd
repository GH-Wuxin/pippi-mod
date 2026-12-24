extends "res://Pippi/scenes/creature_visuals/performer/measures.gd"

# Beatmap features. Long volleys resample a bounded number of elements per
# attack. No timers, process callbacks, or scene nodes survive the last pose.
func dark_bloom(p:Vector2,hue:Color,tilt:float,scale0:float):
	if scale0<.02:return
	at(p,tilt,scale0)
	for j in 6:
		var th:=j*PI/3
		var axis:=Vector2.from_angle(th)
		var side:=axis.orthogonal()
		poly([axis*2,axis*8-side*4,axis*17-side*5,axis*13,axis*9+side*3],hue.darkened(.21*float(j%2)),.78,NIGHT)
		var pt:=axis*21+side*3
		cord(axis*2,axis*16+side*8,pt,IVORY,.71)
		ball(pt,1.17,SUN)
	ball(Vector2.ZERO,2.6,INK_BLUE)
	xf()

func underworld(layer:int):
	var q:=stroke_time(.41)
	if layer==0:
		var p:=v(32,-141)
		var draw:=smoothstep(-14,0,dt)
		var start:=2.81+draw*1.96+.59*q
		var size:=v(166,79)
		for i in 6:
			var scale0:=size*(1.0-.034*i)
			var begin:=start-2.61-.14*sin(8*i)
			var end:=start+.94+.12*cos(4.1*i)
			var tone:=NIGHT if i<4 else BERRY if i==4 else RED
			oval_arc(p,scale0,-.58,begin,end,fade(tone,s*(1-q*.57)),6.5 if i<4 else 2.5)
		for j in 16:
			var theta:=start-.68+j*.099
			var pos:=orbit_pt(p,size,theta,-.58)+v(12*sin(5.0*j),9*cos(3.3*j)+29*q*q)
			ball(pos,s*(1.2+2.5*absf(sin(j*22))),fade(RED if j%2 else NIGHT,s))
		for j in 3:
			var pos:Vector2=v(-41+55*j,-21-j*6)-a.get_parent().position
			cord(pos+v(2,22),pos-v(9,2),pos-v(8,12),fade(NIGHT,s),2)
			dark_bloom(pos-v(8,10),RED,j+age*.3,s*(.75+.25*j))
		return
	if layer==2 and beat>=0:
		for i in 7:
			var pos:=imprint+v((40+i*12)*sin(i*1.29)*q,-38*q+94*q*q+i*6*q)
			var axis:=Vector2.from_angle(i*3.64+q*6)
			var r:=s*sin(PI*q)
			if r<.018:continue
			poly([pos-axis*8*r,pos+axis.orthogonal()*4*r,pos+axis*9*r,pos+axis*.4-axis.orthogonal()*2*r],fade(RED,r),.0)

func kiai_lights(layer:int):
	var q:=stroke_time(.46)
	var blast:=smoothstep(-11,0,dt)
	if layer==0:
		for i in 6:
			var side:=1 if i>2 else -1
			var lamp:=v(side*(53+i%3*20),-8)
			var axis:=Vector2.from_angle(-PI*.5+side*(.43*(1-blast)+.1*(i%3-1)+.13*sin(age*5+i*.8)))
			var tint:Color=[PINK,SUN,AQUA][i%3]
			var spread:=axis.orthogonal()*(7+19*blast)
			var end:=lamp+axis*284
			poly([lamp-v(4,0),lamp+v(4,0),end-spread,end+spread],fade(tint,s*(.08+.12*hit)))
			line(lamp,end,fade(tint,s*.39),1.52)
			oval_arc(lamp,v(11,4),0,0,TAU,fade(tint,s),3.4)
		var p:Vector2=imprint if beat>=0 else a.d.nib
		bloom(p,67,HONEY,s*(.4+.53*hit))
		star(p,26*s*(1-q),IVORY,8,u)
		for j in 3:
			var x:=clampf(q*1.39-.15*j,0,1)
			radiate(p,x,77-j*8,13,[PINK,SUN,AQUA][j],.14*j,51)
	elif layer==2:
		for i in 13:
			var m:=v(-92+22*i,-239+55*sin(i*14.94)+q*q*94)
			var pin:=Vector2.from_angle(i+q*6.2)
			line(m,m+pin*9,fade(PALETTE[i%5],s*sin(PI*q)),3)

func descending(layer:int):
	if layer!=0:return
	var q:=stroke_time(.31)
	for i in 2:
		var struck:=i==maxi(beat,0)%2
		var hue:=PINK if not light else BLUE
		var alpha:=s*(1.0 if struck else .43)
		var x:=120+i*47
		var y:float=-211+(90*k+71*q if struck else 21*k)
		var p:=v(x,y)
		glow_line(v(x,-222),p,fade(hue,alpha*.72),2.9)
		for j in 3:
			var m:=p-v(0,j*14)
			strip([m-v(15,11),m,m+v(15,-11)],fade(IVORY if j==0 else hue,alpha),4.74-j)
		var end:=v(x,-43)
		oval_arc(end,v(30,8)*(.52+q),0,0,TAU,fade(hue,alpha),2.12)
		if struck:radiate(end,q,42,9,IVORY)

func windmill(layer:int):
	if layer!=0:return
	var p:=v(157,-173)
	var q:=stroke_time(.41)
	var power:=s*(.57+.37*k)
	for i in 5:
		var angle:float=TAU*i/5.0-age*6.51-progress*.62
		at(p,angle,power)
		poly([v(8,-1),v(26,-11),v(41,-6),v(47,8),v(41,18),v(27,7),v(7,4)],Color("89e7ff"),1.5,INK_BLUE)
		strip([v(12,1),v(33,-2),v(41,5)],PALE,1.82)
		xf()
	arc(p,53*power,age*3,age*3+TAU,fade(INK_BLUE,s),6)
	ring(p,54*power,fade(ICE,s),2.4)
	cogs(p,31*power,age*3,s)
	for i in 6:
		var x:=fposmod(age*1.9+i*.31,1.0)
		var start:=p+v(-17,i*17-41)
		var end:=start+v(-194,sin(i*2.6)*36-17)
		var bow:=start+v(-110,-41+29*cos(i*6.7))
		cord(start,bow,end,fade(ICE,s*sin(x*PI)),1.1+q,maxf(x-.4,0),x)
		if i%2==0:
			var pos:=curve3(start,bow,end,x)
			sprite_piece(PLUME,pos,v(26,24),-.9+x*3,s*sin(PI*x))

func heraldry(layer:int):
	if layer!=0:return
	# Reversing the block order in Light also reverses the entrance.
	var guard:=band(t,24,40,48,64) if light else band(t,6,15,25,41)
	var q:=stroke_time(.39)
	var p:=v(101+34*(1-guard),-152-6*guard)
	var show:=s*guard
	if show>.02:
		for j in 13:
			var angle:=j*TAU/13-PI*.5
			var axis:=Vector2.from_angle(angle)
			var side:=axis.orthogonal()
			var reach:=show*(43+7*sin(4*j+age*4))
			poly([p+axis*12*show,p+axis*28*show+side*12*show,p+axis*reach,p+axis*28*show-side*8*show],fade(HONEY if j%2==0 else SUN,show))
		at(p,-.08,show)
		poly([v(0,-32),v(31,-20),v(26,12),v(15,29),v(0,40),v(-15,29),v(-26,12),v(-31,-20)],INK_BLUE,3.4,SUN)
		strip([v(-25,-15),v(0,-25),v(25,-15)],IVORY,1.93)
		strip([v(-18,17),v(0,32),v(18,17)],HONEY,2.06)
		xf()
		jewel(RUBY,p,48*show,-.1,show)
		glint(p+v(-12,-11),9*show,IVORY)
	if beat>=0:radiate(imprint,q,70,15,SUN,.23)
func thunderheads(layer:int):
	var q:=stroke_time(.39)
	var wind:=smoothstep(-18,0,dt)
	var col:=Color("8ff3ff")
	if layer==0:
		for j in 5:
			var p:=v(-89+52*j,-59+5*sin(age*6.4+j))
			var pivot:=p+v(-24,-74)
			oval_arc(pivot,v(77+j*4,19),-.18,2.1+age*4.4+j,5.53+age*4.4+j,fade(BLUE,s*.52),2.5)
		for i in 23:
			var y:=fposmod(age*(1.3+.15*(i%3))+i*.592,1)
			var drop:=v(-86+fposmod(i*1.682,1)*292-y*48,-299+284*y)
			line(drop,drop+v(-4,16+5*(i%4)),fade(ICE,s*sin(y*PI)*.7),1.2)
		var top:=v(188,-292)
		var spot:=v(118,-33) if beat<0 else imprint
		for j in 3:
			var base:=top+v(19*j-48,20*j)
			var extent:=wind*(1-q)
			if extent<.02:continue
			var chain:=PackedVector2Array()
			for i in 10:
				var x:=i/9.0
				var pt:=base.lerp(spot,x*wind)
				pt+=v(19*sin(i*9+j*4.7+beat*3.63)*sin(x*PI),0)
				chain.append(pt)
			strip(chain,fade(BLUE,extent*s*.31),8.7)
			strip(chain,fade(col,extent*s),2.86)
			strip(chain,fade(IVORY,extent*s),1.2)
		if beat>=0:radiate(imprint,q,61,12,col,.31,48)
	elif layer==2:
		for j in 3:
			var theta:=age*6.42+j*2.18
			oval_arc(v(20,-74+j*11),v(120-j*7,17),-.18,theta,theta+1.7,fade(col,s*.56),1.6)

func stage_kick(layer:int):
	if layer!=0:return
	var p:=v(27,-114)
	var q:=stroke_time(.35)
	var hit0:=smoothstep(-9,1,dt)
	for i in 6:
		var axis:=Vector2.from_angle(-1.21+.46*i)
		var edge:=axis.orthogonal()
		var from:=p+axis*(34+q*90)
		var tip:=from+axis*(29+(61+17*sin(i*27))*hit0)
		poly([from,from+edge*14,tip+edge*4,tip-axis*21,tip-edge*8,from-edge*9],fade(RED if i%2 else NIGHT,s*(1-q)))
		line(from+edge*7,tip+edge*3,fade(IVORY,s*(1-q)),1.8)
	for i in 4:
		var th:float=age*1.74+i*1.57
		var pt:=orbit_pt(p,v(108,97),th,.41)
		star(pt,14*s,fade(INK,s),5,th)
		star(pt,10*s,fade(SUN,s),5,th)
	var toe:Vector2=a.d.toeF
	for j in 3:
		var pt:=toe-v(0,4+j*8)
		glow_line(pt-v(34+12*j,0),pt,fade(PINK,s*hit0*(1-q)),2)

func singing(layer:int):
	if layer!=0:return
	var q:=stroke_time(.51)
	var bloom0:=smoothstep(-23,1,dt)
	var p:=v(111,-203)
	for j in 4:
		var low:=v(-86,-93+j*8)
		var bow:=v(106,-62+j*13+27*wave)
		var high:=v(201,-264+j*8)
		cord(low,bow,high,fade(IVORY if j%2 else PINK,s*.69),1.47,0,bloom0)
		for m in 2:
			var x:float=fposmod(.29*age+.28*j+.5*m,1.0)
			if x>bloom0:continue
			var pin:=curve3(low,bow,high,x)
			glint(pin,s*(3+3.3*sin(PI*x)),IVORY)
	for i in 6:
		var x:=fposmod(age*.46+i*.164,1.0)
		var pos:=p+v(45*cos(TAU*x)+38*x,-73+154*x)
		var axis:=Vector2.from_angle(i+6*x)
		var r:=s*sin(PI*x)
		if r<.03:continue
		xf(pos,axis.angle(),v(.85,.6)*r)
		poly([v(-11,0),v(0,-7),v(10,-4),v(6,0),v(11,4),v(0,7)],PINK if i%2 else PALE)
		xf()
	for j in 3:
		var x:=clampf(q*1.4-j*.16,0,1)
		if x<=0:continue
		arc(p,19+79*x,-.78,.61,fade(IVORY,s*(1-x)),2.96-j*.64)

func speaker_fall(layer:int):
	var q:=stroke_time(.47)
	var drop:=smoothstep(-16,0,dt)
	var floor0:Vector2=-a.get_parent().position
	if layer==0:
		for z:float in [-1,1]:
			var p:=v(z*87+31,-182+91*drop+15*hit+6*wave)+floor0
			# The cone, cabinet and floor ripple recoil at different rates.
			var th:float=z*.14*(1+hit)
			at(p,th,s)
			panel(-34,-52,68,104,INK_BLUE,2.2,8,INK)
			panel(-31,-49,62,98,NIGHT,1.52,6,MAUVE if z<0 else AQUA)
			for i in [-1,1]:
				for j in [-1,1]:ball(v(i*26,j*43),1.7,PAPER)
			ring(v(0,-28),13,MAUVE,2.2)
			ball(v(0,-28),6,ICE)
			xf()
			var hub:=p+v(0,15).rotated(th)
			jewel(CONE,hub,s*(57+14*hit),th,s)
			ripples(v(p.x,floor0.y-8),v(71,12),q,AQUA,s*drop)
			if beat>=0:flash_ring(hub,q,62,MAUVE)
		for i in 21:
			var foot:=floor0+v(-106+i*13,-4)
			var power:=sin(PI*q)*s
			var len0:=absf(sin(i*42.1+age*22))*(31+31*power)
			line(foot,foot-v(0,len0),fade(PINK if i%3 else ICE,power),5.4)
	elif layer==2 and beat>=0:
		for j in 3:
			var x:=clampf(q*1.29-.14*j,0,1)
			oval_arc(floor0+v(31,-12),v(172,22)*x,0,.01,PI,fade(MAUVE if j%2 else AQUA,s*(1-x)),3.21-j*.39)

func rebound(layer:int):
	if layer!=0:return
	var q:=stroke_time(.51)
	var y:=v(131,-83)
	var from:=v(86,-192)
	var launch:=smoothstep(-18,0,dt)
	var p:=curve3(from,v(152,-217),y,launch)
	if beat>=0:p=curve3(y,v(179,-310),v(217,-109),q)
	var flat:=band(dt,-3,0,1.5,6)
	var depth:=6+flat*11
	for j in range(-2,3):
		var base:=y+v(j*12,13)
		var end:=base+v(0,29)
		var pts:=PackedVector2Array()
		for i in 11:
			var pt:=base.lerp(end,i/10.0)+v(3*sin(i*2.36),depth*(1-i/10.0))
			pts.append(pt)
		strip(pts,fade(PAPER,s),1.44)
	at(y+v(0,depth),0,s)
	panel(-37,-3,74,9,PINK,1.8,4,NIGHT)
	xf()
	xf(p,age*5,v(1+flat*.41,1-flat*.39)*s)
	ball(Vector2.ZERO,17,SUN,1.72,INK)
	star(Vector2.ZERO,12,PINK,5,.5)
	ball(v(-6,-8),3,IVORY)
	xf()
	radiate(y,q,57,10,MINT)

func materialize(layer:int):
	if layer!=0:return
	var p:=v(142,-154)
	var spots:=[v(-35,-39),v(35,-39),v(35,39),v(-35,39)]
	var active_corner:=maxi(0,beat)%4
	var q:=stroke_time(.28)
	for j in 4:
		var pin:Vector2=spots[j]
		var at0:=p+pin*(.72+.28*k)
		var axis:=pin.sign()
		var chosen:=active_corner==j
		var col:Color=[AQUA,MAUVE,PINK,SUN][j]
		var amt:=s*(.42+.58*float(j<=beat))
		var end:Vector2=p+spots[(j+1)%4]*(.72+.28*k)
		strip([at0-v(15*axis.x,0),at0,at0-v(0,15*axis.y)],fade(col,s),3.6)
		line(at0,end,fade(IVORY,.63*amt),1.46)
		if j<=beat or beat<0:
			var drift:=v(15*axis.x,-15*axis.y)*(1-k)
			var center0:=at0.lerp(p,.32)+drift
			prism(center0,34+7*hit*float(chosen),13,pin.angle()+PI/2,amt,col.lightened(.23))
		if chosen:
			flash_ring(at0,q,29,col)
			radiate(at0,q,44,9,IVORY,float(j))
	for j in 4:
		var pin:=p+v((j-1.5)*5*hit,sin(age*8+j)*4)
		star(pin,11*s,fade([PINK,ICE,AQUA,PALE][j],s*.71),4,.27)

func summit(layer:int):
	if layer!=0:return
	var q:=stroke_time(.36)
	var tilt:=.25*sin(.87*maxi(0,beat))
	var p:=v(134,-252)
	var end:=v(117,-44)
	var lane:=maxi(0,beat)
	for j in 3:
		var r:=v(67-11*j,14-1.2*j)
		var turn:=age*3.6+j*TAU/3
		oval_arc(p,r,tilt,turn,turn+5.52,fade(ICE if j%2 else MAUVE,s),1.72)
		var at0:=orbit_pt(p,r,turn,tilt)
		glint(at0,s*(6+j),IVORY)
	for j in 5:
		var start:=p+v((j-2)*24,4*sin(j))
		var stop:=end+v((j-2)*21+24*sin(lane*.82),-13*j)
		var x:=smoothstep(-18+j*2,1+j*2,dt)
		if beat>=0:
			x=clampf(.87-.083*absf(j-lane%5)+.49*q,0,1)
		var point:=start.lerp(stop,x*x)
		var trail0:=start.lerp(point,.37)
		var glow:=s*minf(1.0,1.26-q)
		glow_line(trail0,point,fade(AQUA if j%2 else MAUVE,glow*.68),1.73)
		prism(point,37+hit*13,9,(stop-start).angle()-PI*.5,glow)
		star(point+v(0,15),7*glow,fade(IVORY,glow),4,0)
	if beat>=0:
		flash_ring(imprint,q,51,MAUVE)
		radiate(imprint,q,79,12,ICE,tilt,41)

func anthem(layer:int):
	match id:
		&"yomi_yori":underworld(layer)
		&"kiai_time":kiai_lights(layer)
		&"down":descending(layer)
		&"cant_defeat_airman":windmill(layer)
		&"lionheart":heraldry(layer)
		&"first_storm":thunderheads(layer)
		&"kyouran_hey_kids":stage_kick(layer)
		&"uta":singing(layer)
		&"bassdrop_freaks":speaker_fall(layer)
		&"gumbarlzo":rebound(layer)
		&"image_material":materialize(layer)
		&"operation_zenithfall":summit(layer)
