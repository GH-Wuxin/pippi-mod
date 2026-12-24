extends "res://Pippi/scenes/creature_visuals/performer/playfield.gd"

# Red lines, double bars, score tokens. The bounty and genome show only
# an objective. Victory rewards continue to use the game's real result UI.
func double_bar(layer:int):
	if layer!=0:return
	var end:=v(181,-148)
	var q:=stroke_time(.4)
	var open:=smoothstep(-18,-2,dt)
	for j in 5:
		var off:=v(0,14*j-28)
		var line0:=end+off
		var from:=line0-v(100*open,0)
		line(from,line0,fade(PAPER,s*.45*(1-q)),1.4)
		if beat<0:
			ball(from.lerp(line0,clampf(open*.98-j*.03,0,1)),s*(3+j%2),SUN)
	for j in 2:
		var pos:=end+v(j*9+q*24,0)
		var extent:=v(0,open*(35-5*j+q*28))
		glow_line(pos-extent,pos+extent,fade(PINK if j else SUN,s*(1-q)),2.1+j*2.2)
	if beat>=0:
		var p:=imprint
		bloom(p,39,SUN,s*hit)
		radiate(p,q,75,19,HONEY,0,31)
		for i in range(-2,3):
			var axis:=Vector2.from_angle(i*.29)
			line(p+axis*7,p+axis*(6+61*q),fade(IVORY,s*(1-q)),3.1-2*q)

func split_shield(layer:int):
	if layer!=0:return
	var p:=v(132,-171)
	var q:=stroke_time(.41)
	# The signature variant for Pen Pry is the amount actually removed.
	if a.play.variant<=0:
		if light and beat>=0:radiate(imprint,q,40,7,SUN)
		return
	var cut:=smoothstep(-4,3,dt)
	for side:float in [-1,1]:
		var delta:=v(side*(34*q+2*cut),-21*q+74*q*q+side*11*q)
		xf(p+delta,side*.68*q,v(side,1)*maxf(.004,s*(1-q*q)))
		poly([v(0,-34),v(30,-26),v(27,5),v(20,20),v(0,35),v(-4,12),v(6,0),v(-1,-10),v(4,-19)],INK_BLUE,2.3,ICE)
		poly([v(7,-26),v(23,-20),v(21,4),v(15,16),v(6,22),v(10,8),v(15,-2)],BLUE)
		line(v(11,-15),v(18,-13),ICE,1.45)
		xf()
	var start:=p+v(-14,45)
	var finish:=p+v(18,-54)
	glow_line(start,start.lerp(finish,cut),fade(SUN,s*(1-q)),2.41)
	radiate(p,q,67,13,AQUA,-.23,37)
	for j in 6:
		var pos:=p+v(43*cos(4.2*j)*q,-(25+j*6)*q+q*q*91)
		prism(pos,s*22*sin(q*PI),5,q*PI+j,s)

func track_begin(layer:int):
	if layer!=0:return
	var wide:=id==&"full_screen_jump"
	var q:=stroke_time(.31)
	var cycle:=progress if beat>=0 else smoothstep(-21,0,dt)
	var root:Vector2=a.get_parent().position
	var base:=v(3,-9)-root
	if wide:
		# The actor root travels too, so leave visible takeoff and landing pads.
		for j in 2:
			var pad:=base+v(2+96*j,-3*j)
			var power:=s*(1-q*.56)
			var col:=PINK if j==0 else AQUA
			for i in 3:
				oval_arc(pad,v(40,9)*(1.0-i*.22),.0,0,TAU,fade(col if i!=1 else IVORY,power),1.75)
			for m in range(-2,3):
				var h0:float=10+32*absf(sin(age*8+m*2.03+j))
				var foot:=pad+v(10*m,0)
				line(foot,foot-v(0,h0),fade(col,power*.65),1.4)
		for j in 9:
			var k0:=clampf((float(j)+cycle*.45)/9,0,1)
			var p:=curve3(v(-12,-13),v(35,-270),v(103,-12),k0)-root
			star(p,s*(2+1.9*sin(k0*PI)),fade(IVORY,s*.8),4,k0)
		if beat>=0:radiate(imprint,q,52,13,SUN,.3)
	else:
		var side:=1 if maxi(beat,0)%2==0 else -1
		for m:float in [-1,1]:
			var hue:=PINK if m<0 else AQUA
			var power:=s*(.37+.63*float(m==side))
			for j in 3:
				var p:=v(m*(72+15*j+9*hit),-91-8*cos(cycle*PI))
				strip([p-v(11*m,13),p,p-v(11*m,-13)],fade(hue,power*(1-.18*j)),3.62)
			oval_arc(v(m*65,-6),v(38+q*15,7),0,0,TAU,fade(hue,power),2.8)
		glow_line(v(-66,-8),v(66,-8),fade(IVORY,s*.48),1.1)

func pp_token(p:Vector2,r:float,turn:float,opacity:float):
	if r<.02:return
	xf(p,-.21,v(maxf(.12,absf(cos(turn))),1))
	ball(v(0,1.9),r,fade(HONEY,opacity),1.45,fade(INK,opacity))
	ball(v(0,0),r,fade(SUN,opacity),1.78,fade(PALE,opacity))
	ring(v(0,0),r*.77,fade(HONEY,opacity),1.4)
	for j in 2:
		var pin:=v(-.41+j*.48,.0)*r
		line(pin-v(0,.28*r),pin+v(0,.47*r),fade(INK_BLUE,opacity),1.7)
		ring(pin+v(.17,-.11)*r,r*.175,fade(INK_BLUE,opacity),1.6)
	xf()

func pay_day(layer:int):
	if layer!=0:return
	var bounty:=id==&"map_bounty"
	var q:=stroke_time(.47)
	if bounty:
		var p:=v(144,-137)
		at(p,.13-.26*smoothstep(-12,4,dt),s*(1-q*.62))
		panel(-28,-36,56,72,TAN,2.4,4)
		panel(-25,-33,50,66,Color("ffdb9e"),.9,2,TAN)
		line(v(-17,-24),v(17,-24),TAN,2.7)
		line(v(-17,22),v(17,22),TAN,2)
		beat_circle(v(0,-2),14,HONEY,1,1)
		for j in 4:
			var axis:=Vector2.from_angle(j*PI*.5)
			line(axis*10-v(0,2),axis*21-v(0,2),TAN,1.8)
		xf()
		pp_token(p+v(23,-27),13*s,age*3,s)
		if beat>=0:
			glow_line(p+v(-28,31),p+v(36,-25),fade(RED,s*(1-q)),3.72)
			radiate(p,q,58,9,HONEY)
	else:
		for j in 3:
			var x:=smoothstep(-11+j*3,16+j*3,dt)
			var loc:=curve3(v(184,-137),v(131+j*13,-266),v(76,-135),x)
			var glow:=s*sin(PI*x)
			pp_token(loc,16*glow,x*PI*2-j*.26,glow)
			star(loc+v(-8,-9),glow*6,IVORY,4,x*2)
		radiate(f+v(12,-3),q,40,10,SUN)

func repeat_tap(layer:int):
	if layer!=0:return
	var p:=v(160,-146)
	var q:=stroke_time(.31)
	var phase:=progress*PI+age*2
	for i in 2:
		var hue:=PINK if i==0 else AQUA
		var start:=phase+i*PI
		var circle:=v(44,28)*(.47+.53*s)
		oval_arc(p,circle,-.46,start,start+2.66,fade(hue,s),3.42)
		var pt:=orbit_pt(p,circle,start+2.66,-.46)
		var axis:=(pt-orbit_pt(p,circle,start+2.42,-.46)).normalized()
		poly([pt+axis*8,pt+axis.orthogonal()*6-axis*3,pt-axis.orthogonal()*6-axis*3],fade(hue,s))
	at(p,.0,s*(1.0+.14*hit))
	for j in [-1,1]:line(v(-16,j*5),v(-6,-j*5),PALE,2.4)
	digits(v(6,-1),2,SUN,2.12)
	xf()
	flash_ring(p,q,54,PALE,.3)

func chromosome(layer:int):
	if layer!=0:return
	var q:=stroke_time(.41)
	var p:=v(137,-181)
	var prev:=[Vector2.ZERO,Vector2.ZERO]
	for j in 17:
		var x:=j/16.0
		var tint:=s*band(x,.0,.12,.9,1.0)*(1-q*q)
		var y:=56-123*x+17*(1-k)-q*31
		var phase:=x*TAU*1.37-5.2*age
		var pin:=p+v(-y*.24,y)
		var r:=cos(phase)*(21+q*41)
		if j%2!=0:line(pin-v(r,0),pin+v(r,0),fade(IVORY,tint*.76),1.88)
		for m in 2:
			var side:=1 if m==1 else -1
			var hue:=HONEY if m==1 else MINT
			var pt:=pin+v(side*r,0)
			if j>0:line(prev[m],pt,fade(hue,tint),2.51)
			if j%2:ball(pt,tint*(3.94+side*1.23*sin(phase)),fade(hue.lightened(.24),tint))
			prev[m]=pt
	radiate(p,q,69,14,MINT,.29,-47)

func stop_band(layer:int):
	if layer!=0:return
	var p:=v(163,-131)
	var q:=stroke_time(.29)
	for j in 2:
		var x:=p+v(10*j+q*13,0)
		var height:=v(0,24+12*k)
		glow_line(x-height,x+height,fade(PINK if light else ICE,s*(1-q)),4.1)
	for j in 5:
		var end:=p+v(-5,(j-2)*12)
		var from:=end-v(40+23*sin(j*4.42),0)
		line(from,from.lerp(end,k),fade(AQUA,s*(1-q)),1.85)
	if beat>=0:
		radiate(imprint,q,32,11,PINK if light else AQUA)
		oval_arc(imprint,v(9+10*q,37*q+9),.0,0,TAU,fade(SUN,s*(1-q)),2.4)

func tempo_flags(layer:int):
	if layer!=0:return
	var p:=v(90,-123)
	var q:=stroke_time(.39)
	var start:=v(82,-106)
	var end:=v(220,-190)
	for i in 12:
		var x:=i/11.0
		var m:=start.lerp(end,1-(1-x)*(1-x))
		var tick:=v(0,6+9*float(i%3==0))
		line(m-tick,m+tick,fade(ICE,s*.57),1.38)
	glow_line(start,end,fade(RED,s),2.0)
	p=start.lerp(end,smoothstep(-17,13,dt))
	glow_line(p-v(0,39),p+v(0,23),fade(RED,s),3.1)
	poly([p+v(-1,-39),p+v(27,-39),p+v(16,-28),p+v(-1,-28)],fade(RED,s))
	star(p,s*10,IVORY,4,.31)
	radiate(p,q,38,8,RED)

func upload_echo(layer:int):
	if layer!=0:return
	var p:=v(145,-139)
	var q:=stroke_time(.35)
	for j in 3:
		var x:=fposmod(age*1.42+j*.33,1)
		var pos:=p+v((j-1)*21,53-x*120)
		ticket(pos,MAUVE,-.11+.11*j,s*sin(x*PI)*.87,0,cos(PI*(x-.48)))
	oval_arc(p+v(0,39),v(51,12),-.03,0,TAU,fade(LILAC,s),2)
	var arrow:=p-v(0,63+12*k+19*q)
	strip([arrow+v(-15,14),arrow,arrow+v(15,14)],fade(ICE,s),4.5)
	glow_line(arrow,arrow+v(0,26),fade(AQUA,s),3)
	radiate(arrow,q,46,7,MAUVE,0,-19)

func orbit_fetch(layer:int):
	if layer!=0:return
	var center0:=v(137,-150)
	var spin:=smoothstep(-22,7,dt)
	var take:=smoothstep(3,23,dt)
	for j in 3:
		var angle:float=spin*TAU+TAU*j/3
		var tint:Color=[PINK,SUN,AQUA][j]
		var r:float=47+7*sin(angle)-18*take
		arc(center0,r,angle-1.84,angle,fade(tint,s),2.9)
		beat_circle(center0+Vector2.from_angle(angle)*r,8,tint,spin,s)
	var point:=curve3(center0,center0+v(-34,-87),n,take)
	ticket(point,MAUVE,take-.32,s*spin*(1-take),0,cos(PI*take))
	flash_ring(center0,stroke_time(.39),63,ICE)

func measures(layer:int):
	match id:
		&"ending_spike":double_bar(layer)
		&"pen_pry":split_shield(layer)
		&"full_screen_jump",&"side_to_side":track_begin(layer)
		&"farm_pp",&"map_bounty":pay_day(layer)
		&"combo_x2":repeat_tap(layer)
		&"daidai_genome":chromosome(layer)
		&"snap_stop":stop_band(layer)
		&"accelerando":tempo_flags(layer)
		&"reupload":upload_echo(layer)
		&"circles":orbit_fetch(layer)
