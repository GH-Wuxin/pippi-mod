extends "res://Pippi/scenes/creature_visuals/performer/anthem.gd"

# Soft edge with an interpolated strip on each side of the beam.
func fan_light(start:Vector2,finish:Vector2,width0:float,width1:float,col:Color,power:float):
	if start.distance_squared_to(finish)<1 or power<.01:return
	var axis:=(finish-start).normalized().orthogonal()
	for side:float in [-1,1]:
		var near0:=axis*side*width0
		var far0:=axis*side*width1
		a.draw_polygon(PackedVector2Array([start,start+near0,finish+far0,finish]),
			PackedColorArray([fade(col,power),fade(col,.0),fade(col,.0),fade(col,.28*power)]))

func searchlight(layer:int):
	var power:=smoothstep(-11,0,dt)*(1.0-smoothstep(12,26,dt))
	var angle:=lerpf(-.74,.031,k)-.36*extra
	var origin:=n+v(35,0).rotated(angle)*s
	var dir:=Vector2.from_angle(angle)
	var target:=origin+dir*151*s
	var charge:=s*power
	if layer==0 and charge>.012:
		fan_light(origin,target,13,57,SUN,.68*charge)
		fan_light(origin,target,8,44,IVORY,.68*charge)
		for i in 15:
			var q:=fposmod(age*.97+.723*i,1)
			var pos:=origin.lerp(target,q)+dir.orthogonal()*q*36*sin(6.9*i+age*1.3)
			ball(pos,(.68+1.1*sin(q*PI))*s,fade(IVORY,charge*sin(PI*q)))
		for i in 6:
			var x:=i/6.0
			oval_arc(target,v(15,48)*(1.0-.14*i),angle,0,TAU,fade(SUN,.094*charge),6)
		for i in 3:
			var phase:=age*5.5+i*TAU/3
			var p:=orbit_pt(target,v(25,37),phase,angle-.35)
			star(p,(8+2*sin(phase))*charge,fade(IVORY,charge),5,phase)
		oval_arc(target,v(25,37),angle-.35,0,TAU,fade(SUN,.43*charge),1.61)
		bloom(origin,37,SUN,.82*charge)
	if layer==1:
		at(n,angle,s)
		panel(-17,-7,43,15,DARK,1.8)
		for j in 3:line(v(-12+4*j,-6),v(-12+4*j,6),INK,1.3)
		poly([v(15,-7),v(26,-15),v(34,-15),v(36,14),v(26,14),v(15,7)],DARK,2)
		line(v(18,-7),v(26,-12),PAPER,1.17)
		box(4,-9,8,3,RED.lerp(MINT,power))
		xf(origin,angle,v(.52,1)*s)
		ball(v(0,0),14,ICE.lerp(PALE,power),1.9)
		ball(v(0,0),24*power,fade(SUN,.25))
		glint(v(0,0),14*power,SUN)
		xf()
		glow_line(origin-v(13,0)*power,origin+v(28,0)*power,fade(IVORY,charge),1.31)

func relic_mechanism(layer:int):
	var p:=v(133,-165-28*k+4*wave)
	var th:=progress*.5+age*.76
	var lift:=smoothstep(-19,0,dt)
	if layer==0:
		bloom(p,80,MAUVE,.64*s)
		jewel(GEAR,p,72*s,-th,s)
		ball(p,24*s,fade(NIGHT,s))
		for j in 3:
			var axis:=Vector2.from_angle(th+TAU*j/3)
			var point:=p+axis*(12+21*lift)
			cogs(point,24*s,th*3.5,s)
		glow_part(BEZEL,p,v(93,93)*s,th*.43,s)
		jewel(SAPPHIRE,p,(37+9*hit)*s,-th*.45,s)
		for j in 8:
			var rot:=th+j*PI*.25
			var axis:=Vector2.from_angle(rot)
			var loc:=p+axis*(36+25*lift+11*hit)
			var tint:=MAUVE if j%2 else ICE
			glow_line(p+axis*36,loc,fade(tint,.59*s),1.11)
			prism(loc,s*(19+13*float(j%2)+6*hit),8,rot+PI*.5,s,tint)
			if j==maxi(0,beat)%8:glint(loc,s*(4+9*hit),SUN)
		radiate(p,stroke_time(.35),86,14,ICE)
	if layer==2:
		var radii:=v(74,16)*s
		oval_arc(p,radii,.31,0,PI,fade(IVORY,s*.86),1.38)
		star(orbit_pt(p,radii,PI*fposmod(age*1.4,1),.31),6*s,SUN)

func heavens_gate(layer:int):
	var p:=v(123,-198)
	var q:=smoothstep(-21,0,dt)
	var open:=smoothstep(-9,5,dt)
	if layer==0:
		var sz:=s*(.64+.36*q)
		var loc:=p+v(0,22*(1-q))
		at(loc,0,sz)
		poly([v(-36,65),v(-36,-17),v(-28,-31),v(-1,-54),v(28,-31),v(36,-17),v(36,65)],Color("3e5ba1").lerp(Color("ffeeb1"),open))
		for side:float in [-1,1]:
			if open>.995:continue
			var a0:=v(side*34,-19)
			var z:=v(side*open*34,63)
			poly([a0,v(z.x,-52+open*32),z,v(side*34,63)],INK_BLUE,1.5,SUN)
		xf()
		var dest:=loc+v(-71,142)
		fan_light(loc,dest,18,94,IVORY,open*s*.97)
		glow_part(ARCH,loc,v(113,151)*sz,0,s)
		jewel(SAPPHIRE,loc-v(0,17),33*s*open,age*.6,s)
		for j in 9:
			var appear:=smoothstep(-23+j*1.96,-10+j*1.65,dt)
			if appear<.01:continue
			var point:=v(-28+18*j,-13-14*j+18*(1-appear))
			var r:float=48-j*2.52
			at(point,0,s*appear)
			poly([v(-r,0),v(-r+15,-9),v(r+15,-9),v(r,0)],ICE,1.36,IVORY)
			box(-r,0,2*r,5.2,BLUE,1.24,IVORY)
			line(v(-r,0),v(r,0),SUN,2.6)
			xf()
			var light0:=fposmod(age*.96-j/9.0,1)
			glint(point+v(-r*s*appear,0),s*appear*9*maxf(0,1-light0*4),SUN)
		bloom(loc,61,SUN,open*s*.74)
		for j in 2:
			var side:=1 if j else -1
			feather_fan(loc+v(side*31,8),side,q,52,-PI*.5+side*.96,s)
	if layer==2:
		for i in 9:
			var x:=fposmod(i*.11+age*(.24+.03*(i%4)),1)
			var where:=v(-90+fposmod(i*.362,1.0)*280+sin(5*x+i)*17,-19-x*255)
			var vis:=s*sin(PI*x)
			if where.y< -178 and absf(where.x-h.x)<45:continue
			sprite_piece(PLUME,where,v(18+i%3*4,23),x*PI*2+i,vis)
func mirror_room(layer:int):
	var p:=v(125+5*wave,-249+49*(1-s))
	if layer==0:
		line(p-v(0,78*s),p-v(0,27*s),fade(PALE,s),1.64)
		for j in 5:
			var x:=118*sin(age*3+j*1.27)
			var end:=p+v(x-71,240)
			fan_light(p,end,2.79,43,PALETTE[j],.56*s)
			oval_arc(end,v(32,5),0,0,TAU,fade(PALETTE[j],s*.52),2.2)
		for j in 9:
			var pos:=v(-95+31*j,-6)
			var tone:Color=PALETTE[(j+int(age*8))%5]
			var lift:float=4.8*maxf(.0,sin(age*8.9+j))
			poly([pos,pos+v(28,0),pos+v(35,-8),pos+v(8,-8)],fade(tone,s*.87))
			line(pos+v(1,-lift),pos+v(25,-lift),fade(tone,s),2.1)
		bloom(p,56,PINK,s*.76)
		glow_part(MIRRORS,p,v(68,68)*s,.035*sin(age*3),s)
		for j in 5:
			var turn:=fposmod(age*1.31+j*.234,1.0)
			var where:=p+v((turn*2-1)*21,j*9-19)*s
			glint(where,(8+3*(j%2))*sin(PI*turn)*s,IVORY)
	elif layer==2:
		for j in 13:
			var x:=fposmod(age*.48+j*.346,1)
			var pt:=v(221-318*x,-71+sin(j*3.3+age*3.1)*47)
			var axis:=Vector2.from_angle(PI*x+j)
			line(pt+axis*4,pt-axis*4,fade(PALETTE[j%5],sin(x*PI)*s),2.26)

func wish_lights(layer:int):
	if layer!=0:return
	for j in 8:
		var travel:=smoothstep(-25+j*3,18+j*2,dt)
		var from:=v(-94+j*41,-11)
		var point:=from+v(19*sin(4*travel+j),-201*travel)
		var show:=s*sin(travel*PI)
		bloom(point,12,HONEY,show*.8)
		star(point,show*4,SUN)
	for j in 3:
		var phase:=smoothstep(-23+9*j,9+10*j,dt)
		var pos:=curve3(v(63,-114),v(120+j*28,-130-j*11),v(76+59*j,-281+j*22),phase)
		var drift:=.12*sin(age*5+j)
		pos+=v(52*drift,5*wave)
		var glow:=s*smoothstep(.0,.31,phase)
		var scale0:=glow*(.91+.1*sin(age*11+j))
		var pt:=v(pos.x,-16)
		oval_arc(pt,v(22*glow,3.3),.0,.0,TAU,fade(HONEY,glow*.55),1.4)
		bloom(pos,51,HONEY,glow*.73)
		glow_part(LAMP,pos,v(40,51)*scale0,drift,glow)
		glint(pos-v(0,7),scale0*7,IVORY)
		if light:
			var after:=smoothstep(.41,.96,phase)
			ticket(pos+v(19,-15)*after,PINK,-.24,.53*glow*sin(after*PI),0)

func gift_heart(layer:int):
	var q:=smoothstep(-14,1,dt)
	var loc:=center+v(1,5)+v(86,-16)*extra*(.54 if light else 1.0)
	loc.y=maxf(loc.y,h.y+30)
	if layer==1:
		accent_heart(loc,s*(18+31*q),age*9,-.11+.12*wave)
		for j in 5:
			var where:=loc+Vector2.from_angle(TAU*j/5+age*1.31)*28
			glint(where,s*(3+1.84*sin(age*9+j)),SUN)
	if layer==0 and light:
		for side:float in [-1,1]:
			feather_fan(loc+v(19*side,6),side,q,36,-PI*.5+side*1.15,s)
		oval_arc(loc,v(31,26)*q,.0,.1,PI-.1,fade(AQUA,s),3.4)
	if layer==0 and not light:
		for j in 3:
			var d:=clampf(extra*1.25-.12*j,0,1)
			var pt:=curve3(loc,loc+v(54+19*j,-31),v(165+22*j,-211-j*14),d)
			var visible0:=s*sin(d*PI)
			jewel(RUBY,pt,(25-j*2)*visible0,j*.2,visible0)

func burning_pages(layer:int):
	if layer!=0:return
	var take:Vector2=a.d.nib
	var intake:=1.0-smoothstep(-21,-6,dt) if light else 1.0
	# Pages curl edge-on on arrival. Emitters are capped independent of deck size.
	for j in 5:
		var q:=fposmod(.2*j+(1.48 if light else .61)*age+.071*progress,1.0)
		var pos:=v(-75+32*j,-48)
		var elbow:=v(-55+39*j,-145-18*(j%2))
		var where:=curve3(pos,elbow,take,q)
		var visibility:=intake*s*band(q,.0,.15,.76,1)
		if visibility<.01:continue
		ticket(where,HONEY,-1.01+2.2*q,.81*visibility,1,cos(q*1.28))
		cord(pos,elbow,take,fade(HONEY,.63*visibility),1.72,maxf(.0,q-.24),q)
		for m in 3:
			var point:=where+v(-7+6*m,-6)
			var dx:=sin(21.4*age+j+m)*7
			var len0:float=(13.0+9*cos(age*17.2+m*4))*visibility
			if len0<.2:continue
			var end:=point+v(dx,-len0)
			cord(point,point+v(-dx,-len0*.48),end,fade(RED,visibility),5.2)
			cord(point,point+v(-dx,-len0*.48),end,fade(SUN,visibility),2.42,0,.72)
	var dir:Vector2=a.rig.pen_axis
	var normal:=dir.orthogonal()
	if light:
		# The flame tapers as it breaks up. Its root never leaves the nib.
		var heat:=s*(.65+.35*hit)
		for j in 7:
			var q:=fposmod(age*2.9+.371*j,1.0)
			var drift:=normal*(sin(5.0*j+18.0*age)*15.0*q)
			var tail:=take+dir*(q*(36.0+29.0*hit))+drift+v(0,-22*q*q)
			var top:=tail+dir*(15+11*hit)+v(0,-5*q)
			Silk.streak(a,tail,top,(1.0-q)*7.7,HONEY,heat*(1.0-q))
			Silk.streak(a,tail,top,(1.0-q)*3.1,SUN,heat*(1.0-q))
		Silk.wash(a,Silk.SOFT,take,43,36,0,HONEY,s*.81)
		Silk.glimmer(a,take,IVORY,1.0+hit,s)
		return
	for j in 4:
		var from:=take+normal*(j-1.5)*7
		var end:=take+dir*(42+21*sin(age*16+2*j))+normal*(j-1.5)*11
		var bend:=from+dir*28+normal*(13*sin(age*29+j))
		cord(from,bend,end,fade(RED,s*(.66+.26*hit)),7.5)
		cord(from,bend,end,fade(SUN,s),3.7,.0,.83)
	bloom(take,43,HONEY,s*.9)
	radiate(imprint,stroke_time(.33),81,16,HONEY,0,-39)

func limelight(layer:int):
	match id:
		&"flashlight_mod":searchlight(layer)
		&"ooparts":relic_mechanism(layer)
		&"ascension_to_heaven":heavens_gate(layer)
		&"disco_prince":mirror_room(layer)
		&"yuuaku_no_inori":wish_lights(layer)
		&"my_love":gift_heart(layer)
		&"through_the_fire_and_flames":burning_pages(layer)
