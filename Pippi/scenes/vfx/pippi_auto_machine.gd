extends RefCounted

# Auto's entire surface is in the performer's local space. A point on the
# drawing area, the nib and its reflection share the same transform, even
# while the user is choosing a target or the battlefield is mirrored.
const CENTER:=Vector2(150,-103)
const SLANT:=.67
const RIM:=Color("241d31")
const BLUE:=Color("87ecfa")
const PINK:=Color("ff99c3")
const SHELL:=Color("424052")
const GLASS:=Color("262b40")

static func project_point(x:float,y:float)->Vector2:
	return CENTER+Vector2(x-SLANT*y,y)

# Two swift arcs and a wider return stroke. Age is deliberately independent
# of the held body pose. There is no modulo jump at the end of a phrase.
static func pen_path(age:float)->Vector2:
	var u:=(age-.33)*4.92
	var x:=-10.0+39.0*sin(u)+5.8*sin(2.6*u+.15)
	var y:=10.6*sin(2.0*u+.31)+2.45*cos(1.4*u)
	return project_point(x,y)

static func writing(t:float)->float:
	return smoothstep(20,22,t)*(1.0-smoothstep(42,44,t))

static func hands_up(t:float)->float:
	return smoothstep(13,30,t)*(1.0-smoothstep(39,56,t))

static func joy(age:float,t:float)->float:
	# The illustration's smile on the first phrase. Keep watching the tip
	# on longer chains, and look up again before the barrel comes back.
	var smile:=smoothstep(.39,.495,age)*(1.0-smoothstep(1.19,1.34,age))
	return smile*(1.0-smoothstep(39,45,t))

static func spread_arms(p,t:float,age:float):
	var u:=hands_up(t)
	if u<=0:return
	var d:Dictionary=p.data
	p.palms=u
	var lift:=sin(age*4.4)
	var drift:=sin(age*3.2+.38)
	# The near hand sweeps below the elbow on its way out. Interpolating
	# the hand positions directly would collapse the forearm mid-swing.
	var arc:=sin(u*PI)
	var near:Vector2=d.shoulderN+Vector2(-32.0,14.5+2.5*lift)
	var far:Vector2=d.shoulderF+Vector2(33.3,15.5-2.1*drift)
	var initial:Vector2=d.handN-d.elbowN
	d.elbowN=Vector2(d.elbowN).lerp(near,u)+Vector2(-4,11)*arc
	d.elbowF=Vector2(d.elbowF).lerp(far,u)
	var raised:=Vector2(-19.8+2.4*drift,-33.8-1.9*lift)
	var sweep:=lerpf(initial.angle(),raised.angle()+TAU,u)
	var reach:=lerpf(initial.length(),raised.length(),u)-9.5*arc
	d.handN=d.elbowN+Vector2.from_angle(sweep)*reach
	d.handF=Vector2(d.handF).lerp(far+Vector2(10.8+2.2*lift,-37.8+1.5*drift),u)
	for side in ["N","F"]:
		var h:Vector2=d["hand"+side]
		var elbow:Vector2=d["elbow"+side]
		var shoulder:Vector2=d["shoulder"+side]
		for i in 3:
			elbow=shoulder+(elbow-shoulder).limit_length(36.3)
			elbow=h+(elbow-h).limit_length(41.5)
		d["elbow"+side]=elbow
		var fore:=h-elbow
		var angle:=(-1.93+.065*drift) if side=="N" else (-1.32+.065*lift)
		var axis:=Vector2.from_angle(lerp_angle(fore.angle(),angle,smoothstep(.5,1,u)))
		d["wrist"+side]=Vector2(d["wrist"+side]).lerp(h-axis*minf(8.9,fore.length()*.5),smoothstep(0,.38,u))
	p.digits()

static func plate(a,lo:Vector2,hi:Vector2,fill:Color,border:Color,width:float):
	var p:=PackedVector2Array([project_point(lo.x,lo.y),project_point(hi.x,lo.y),
		project_point(hi.x,hi.y),project_point(lo.x,hi.y)])
	a.draw_colored_polygon(p,fill)
	p.append(p[0])
	a.draw_polyline(p,border,width,true)

static func draw(a):
	var state=a.play
	var tick:float=state.tick
	var amount:=smoothstep(8,18,tick)*(1.0-smoothstep(49,62,tick))
	if amount<.003:return
	var down:=Vector2(0,5.2)
	var top_left:=project_point(-89,-27)
	var corner:=project_point(-89,27)
	var right:=project_point(89,27)
	var top_right:=project_point(89,-27)
	var scale:=Vector2(.68+.32*amount,.32+.68*amount)
	a.draw_set_transform(CENTER*(Vector2.ONE-scale)+Vector2(0,26*(1-amount)),0,scale)
	a.draw_colored_polygon([top_left+down,top_right+down,right+down,corner+down],Color("101426",amount*.67))
	a.draw_colored_polygon([corner,right,top_right,top_right+down,right+down,corner+down],Color("15192c",amount))
	plate(a,Vector2(-89,-27),Vector2(89,27),Color(SHELL,amount),Color(RIM,amount),2.5)
	a.draw_line(top_left,top_right,Color("a4adc5",amount*.79),1.15,true)
	a.draw_line(corner,right,Color("878fa8",amount*.65),1.04,true)
	a.draw_line(right,top_right,Color("9399b6",amount*.76),1.04,true)
	plate(a,Vector2(-82,-22),Vector2(61,22),Color(GLASS,amount),Color("191628",amount),1.7)
	for x in [-1,1]:
		for y in [-1,1]:
			var at:=project_point(-10+x*65.0,y*18.0)
			a.draw_polyline([at+Vector2(-7*x,0),at,at+Vector2(SLANT*y*3,-3*y)],Color("bfcbe3",.60*amount),.85,true)
	var accent:=BLUE if state.auto_cards%2==0 else PINK
	var pulse:float=1.0-smoothstep(.04,.27,state.impact_age)
	for i in 5:
		var y:=-17.4+i*8.75
		var glow:=pulse if i==posmod(state.auto_cards-1,5) else 0.0
		plate(a,Vector2(66,y-2.9),Vector2(82,y+2.9),Color(Color("202236").lerp(accent,glow),amount),Color("10131d",amount),.96)
		a.draw_line(project_point(68,y-2.45),project_point(80,y-2.45),Color("a1b1d4",.57*amount),.85,true)
	a.draw_line(project_point(-81,24.7),project_point(-71,24.7),Color(BLUE,amount),1.28,true)
	a.draw_set_transform(Vector2.ZERO)
	var strength:=writing(tick)
	if strength<=.01:return
	var tip:=pen_path(state.age)
	# A short translucent stroke lives on the glass, not on the character.
	var prev:=tip
	for i in range(1,18):
		var older:=pen_path(state.age-i*.014)
		var fade:=strength*pow(1.0-i/18.0,1.7)
		a.draw_line(prev,older,Color(accent,fade*.22),4.2,true)
		a.draw_line(prev,older,Color(accent.lightened(.45),fade*.97),1.3,true)
		prev=older
	a.draw_set_transform(tip,0,Vector2(1,.46))
	a.draw_circle(Vector2.ZERO,8.4+2.0*pulse,Color(accent,.18*strength))
	a.draw_arc(Vector2.ZERO,6.0+10*(1-pulse),0,TAU,24,Color(accent,strength*(.33+.65*pulse)),1.65,true)
	a.draw_circle(Vector2.ZERO,2.5,Color("ffffff",strength),true,-1,true)
	a.draw_set_transform(Vector2.ZERO)
