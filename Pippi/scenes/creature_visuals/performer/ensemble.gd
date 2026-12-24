extends "res://Pippi/scenes/creature_visuals/performer/cardpaths.gd"

# A local score can run in a lobby of any size. Never index colors or
# screen coordinates by a player id. Use a compact counter beyond six seats.
func lens_hood(layer:int):
	if layer!=0:return
	var pos:=v(136,-189)
	var zoom:=smoothstep(-14,5,dt)
	var tint:=AQUA
	var r:=s*47
	beat_circle(pos,r*.65,BLUE,zoom,s)
	for i in 6:
		var rot:=TAU*i/6+zoom*.58
		var next:=rot+TAU/6
		var near0:=r*(.18+.33*zoom)
		var p1:=pos+Vector2.from_angle(rot)*r
		var p2:=pos+Vector2.from_angle(next)*r
		var q1:=pos+Vector2.from_angle(rot+.41)*near0
		var q2:=pos+Vector2.from_angle(next+.41)*near0
		poly([p1,p2,q2,q1],fade(INK_BLUE,.92*s),1.03,fade(LILAC,s))
	arc(pos,r*1.04,.01,TAU,fade(tint,s),1.86)
	arc(pos,r*1.08,age*3.5,age*3.5+1.5,fade(IVORY,s),2.44)
	for side:float in [-1,1]:
		var corner:=pos+v(side,side)*r*.89
		strip([corner-v(12*side,0),corner,corner-v(0,12*side)],fade(IVORY,s),1.57)
	for j in 4:
		var q:=clampf((dt+3-j*4)*.072,0,1)
		var tip:=curve3(pos,h+v(67,81),n,q)
		star(tip,6*s*sin(PI*q),SUN,4,PI*q)
	glint(pos+v(-12,-16),5*s*zoom,ICE)

func duet(layer:int):
	if layer!=0:return
	var open:=smoothstep(-16,1,dt)
	var p:=v(119,-168)
	for j in 2:
		var side:float=-1.0 if j==0 else 1.0
		var hue:=AQUA if j==0 else PINK
		var own:=p+v(31*side*open,0)
		var other:=p-v(31*side*open,0)
		var arc0:=p+v(0,61*side)
		cord(own,arc0,other,fade(hue,.75*s),1.9)
		var phase:=fposmod(age*1.35+j*.49,1)
		glint(curve3(own,arc0,other,phase),s*6.3,hue)
		prism(own,39*s,23,.15*side,open*s,hue.lightened(.36))
		seal(own,23*s,s,hue,9,side*age*1.74)
	var closing:=band(dt,-4,3,11,25)
	bloom(p,18,IVORY,closing*s)
	star(p,closing*s*8,SUN,4,.27)

func passing(layer:int):
	if layer!=0:return
	var seats:int=maxi(1,a.play.participants)
	var count:=mini(6,seats)
	var hub:=v(127,-173)
	var ready0:=id==&"ready"
	var attack0:=id==&"multiplayer"
	var join:=smoothstep(-23,-2,dt)
	var phase:=smoothstep(-20,12,dt)
	var close:=smoothstep(0,21,dt)
	var r:=v(64,43)*s
	var spin:=phase*TAU if not ready0 else 0.0
	if not ready0:
		oval_arc(hub,r,-.19,0,TAU,fade(IVORY,s*.73),1.56)
		oval_arc(hub,r,-.19,spin-.91,spin,fade(SUN,s),3.26)
		for j in 4:
			var at0:=orbit_pt(hub,r,spin-.079*j,-.19)
			ball(at0,(5-j)*s,fade(HONEY,s))
	for i in count:
		var ratio:float=float(i)/count
		var tint:Color=PALETTE[i%PALETTE.size()]
		var theta:=ratio*TAU-PI*.5
		var loc:=orbit_pt(hub,r,theta,-.19) if not ready0 else hub+v(23*(i-(count-1)*.5),7*sin(i*.95))
		var travel:=smoothstep(-14+ratio*12,3+ratio*12,dt)
		var point:=hub.lerp(loc,join)
		if ready0:
			var lift:=sin(PI*travel)*14
			var rear:=point-v(0,14+lift)
			beat_circle(rear,9.6*s,tint,1,s)
			oval_arc(point+v(0,9),v(10.3,4.8)*s,0,0,TAU,fade(tint,s),2.1)
			glow_line(point+v(0,9),rear,fade(tint,travel*s),1.39)
		else:
			var size:=s*(8+6.0*maxf(.0,cos(theta-spin))**8)
			beat_circle(point,size,tint,1,s)
			if attack0:glow_line(point,hub,fade(tint,s*travel),1.4)
	if ready0:
		glow_line(hub+v(-15*count,23),hub+v(15*count,23),fade(AQUA,s*join),1.76)
	elif attack0:
		radiate(hub,close,75,14,SUN)
		jewel(SAPPHIRE,hub,(22+close*27)*s,spin*.31,s)
	else:
		var baton:=orbit_pt(hub,r,spin,-.19)
		line(baton+v(-4,12),baton+v(4,-12),fade(SUN,s),4.3)
		glint(baton+v(4,-12),s*6,IVORY)
	if seats>6:
		at(hub+v(0,58),0,s)
		panel(-19,-10,38,20,INK_BLUE,1.41,4,ICE)
		digits(Vector2.ZERO,seats,IVORY,1.13)
		xf()

func toss_crown(layer:int):
	if layer!=0:return
	var q:=smoothstep(-8,13,dt)
	for i in 5:
		var t0:=clampf(q*1.4-i*.099,.0,1.0)
		var pt:=curve3(n+v(0,-6),v(130,-236),v(201,-175),t0)
		star(pt,s*sin(PI*t0)*(7-i),SUN,4,age+i)

func ensemble(layer:int):
	match id:
		&"spectate":lens_hood(layer)
		&"mutual":duet(layer)
		&"tag_co_op",&"multiplayer",&"ready":passing(layer)
		&"host_rotate":toss_crown(layer)
