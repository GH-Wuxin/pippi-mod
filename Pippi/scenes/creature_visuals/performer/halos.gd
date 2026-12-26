extends "res://Pippi/scenes/creature_visuals/performer/stagecraft.gd"

# Light is assembled in two depth passes. A point passing behind the actor
# is drawn once, not doubled at the seam.
func impeccable(layer:int):
	var p:=v(122,-183)
	var q:=smoothstep(-22,1,dt)
	var cool:=smoothstep(5,22,dt)
	if layer==0:
		var tip:=p+Vector2.from_angle(-1.4+TAU*q)*34
		arc(p,34,-1.4,-1.4+maxf(.001,TAU*q),fade(HONEY,.29*s),8)
		arc(p,34,-1.4,-1.4+maxf(.001,TAU*q),fade(IVORY,s),2.4)
		if q<.99:
			cord(a.d.indexTip,v(92,-205),tip,fade(SUN,s*.64),1.3)
			glint(tip,s*9,IVORY)
		var full:=smoothstep(-2,4,dt)
		if full>.001:
			var finish:=s*full
			badge_on(4,p,-.25*(1-full),41+sin(cool*PI)*5,finish)
			flash_ring(p,smoothstep(-1,18,dt),58,SUN)
			radiate(p,smoothstep(0,26,dt),75,19,SUN,.25,14)
			for side:float in [-1.0,1.0]:
				for j in 8:
					var grow:=smoothstep(-2+j*.9,6+j*.96,dt)
					var th:=PI*.5-side*(.26+j*.212)
					var pt:=p+Vector2.from_angle(th)*42
					var stem:=Vector2.from_angle(th-side*1.26)*9*grow
					var axis:=stem.orthogonal()*.39
					if grow>.01:
						poly([pt-stem*.31,pt+axis,pt+stem,pt-axis],fade(SUN,finish))
						line(pt-axis*.71,pt+stem,fade(IVORY,finish),1)
			jewel(SAPPHIRE,p+v(0,-47),21*full,0,finish)
	if layer==2 and q>.85:
		glint(f+v(6,-8),7*s*sin(PI*cool),SUN)

func life_thread(layer:int):
	var lethal:=id==&"sudden_death_mod"
	var stone:=id==&"the_unforgiving"
	var p:=v(116,-175)
	var hue:=RED if lethal else (ICE if stone else MINT)
	var fill:=smoothstep(-17,0,dt)
	var spark:=smoothstep(-1,20,dt)
	if layer==0:
		if stone:
			for j in 9:
				var q:=smoothstep(-20+j*1.31,-3+j*.58,dt)
				var loc:=hip+v(-81+21*j,102-118*q+abs(j-4)*7)
				prism(loc,(172-abs(j-4)*14)*q,30,(j-4)*.166,.75*s,Color("a9b8ec"))
			oval_arc(hip+v(0,84),v(103,27)*s,0,PI,TAU,fade(ICE,s),1.8)
			return
		var left:=p+v(-56,19)
		var right:=p+v(62,19)
		var trace:=PackedVector2Array()
		for i in 67:
			var z:=i/66.0
			var x:=z*118-59
			var y:=0.0
			for peak:float in [-.15,.11]:
				var l:=z-.5-peak
				y-=maxf(0,1-absf(l)*25.0)*19
				y+=maxf(0,1-absf(l-.052)*29.0)*11
			trace.append(p+v(x,23+y*(1-fill if lethal else fill)))
		strip(trace,fade(hue,.21*s),6.4)
		strip(trace,fade(hue,s),1.8)
		for pt in [left,right]:ball(pt,2.6*s,IVORY)
		if lethal:
			var dist:=36-24*fill
			for side:float in [-1.0,1.0]:
				var tooth:=p+v(side*dist,-5)
				xf(tooth,side*.15*(1-fill),v(side,1)*s)
				poly([v(0,-25),v(16,-20),v(22,8),v(5,15),v(-3,3),v(5,-5),v(-3,-12)],INK_BLUE,1.7,RED)
				strip([v(4,-21),v(13,-16),v(19,6)],PINK,1.32)
				xf()
			glow_line(p-v(0,37),p+v(0,60),fade(RED,s*fill),1.9)
			var rise:=sin(PI*spark)
			for side:float in [-1.0,1.0]:
				var at0:=p+v(15*side,-3)
				strip([at0+v(-4,7),at0+v(3,0),at0+v(-4,-7)],fade(IVORY,s*fill),2.7)
			glint(p+v(0,23),rise*13,RED)
			radiate(p,spark,59,12,RED)
		else:
			# A single last heart stops just above the bottom of its gauge.
			var heart_at:=p+v(0,-13-12*absf(sin(dt*.16))*(1-fill))
			accent_heart(heart_at,42,age*9)
			arc(heart_at,33,PI*(1-fill),PI*fill,fade(MINT,s),3)
			for side:float in [-1.0,1.0]:
				feather_fan(heart_at+v(21*side,0),side,fill,35,-1.57+side*1.12,s)
			flash_ring(heart_at,spark,54,MINT)
	elif layer==2 and stone:
		for j in 4:
			var q:=smoothstep(-12+j*2,6+j*2,dt)
			var th:=(-.09+j*.055)
			oval_arc(hip+v(0,71-j*27),v(100,24)*q,th,0,PI,fade(ICE,s*.49),1.3)
			glint(hip+v((j-1.5)*41,85-27*j),5*q*s,ICE)

func zenith_map(layer:int):
	var p:=v(117,-202)
	var q:=smoothstep(-26,1,dt)
	var open:=smoothstep(-7,6,dt)
	var stars:=[v(-64,44),v(-39,-9),v(-24,12),v(0,-39),v(17,-4),v(51,-53),v(65,22)]
	if layer==0:
		bloom(p,112*s,Color("264fea"),.83*s)
		for row in 3:
			var curve:=PackedVector2Array()
			for i in 34:
				var x:=i/33.0
				curve.append(p+v(-197+x*310,44*row+32*sin(4.3*x+age*1.33+row)-81+55*x))
			strip(curve,fade(Color("598cff"),.084*s),17)
			strip(curve,fade(AQUA,s*.4),1.1)
		var last:=f
		for j in stars.size():
			var at0:Vector2=p+stars[j]
			var z:=clampf(q*7-j,0.0,1)
			if z>0:
				glow_line(last,last.lerp(at0,z),fade(ICE,.76*s),1.12)
				jewel(SAPPHIRE,at0,(19 if j%2 else 11)*z,age*.32,z*s)
				if z<1:glint(last.lerp(at0,z),8*s,PALE)
			last=at0
		seal(p,70,s*open,BLUE,24,age*.32)
		var plate:=p+v(0,32)
		# The score's 727 motif is a constellation, never a pp award.
		for j in 3:
			var pos:=plate+v((j-1)*27,-4 if j==1 else 0)
			if open>.01:
				digits(pos,2 if j==1 else 7,fade(IVORY,s*open),2.42)
		radiate(p,smoothstep(0,24,dt),102,19,BLUE)
	for i in 14:
		var ph:=i*TAU/14+age*1.83
		if (layer==0 and sin(ph)>0) or (layer==2 and sin(ph)<0) or layer==1:continue
		var pos:=orbit_pt(hip+v(8,0),v(128,36),ph,-.31)
		star(pos,(2.6+sin(i+age*6))*s,ICE)

func night_tide(layer:int):
	var lift:=smoothstep(-24,4,dt)
	var moon:=v(105,-119-112*lift)
	if layer==0:
		bloom(moon,77*s,Color("ffcb91"),.58*s)
		jewel(CRESCENT,moon,91*s,-.61-.38*(1-lift),s)
		for i in 26:
			var pos:=v(-82+fposmod(i*29.5,283),-269+fposmod(i*7.823,126))
			star(pos,(1.7+1.34*sin(age*3+i))*s,IVORY)
		var wobble:=cos(age*5)
		for j in 6:
			var y:=j*6.55
			var r:=s*(4+23*lift)*(1-j*.139)
			var mid:=moon.x+wobble*3.2+sin(j*2.3+age*5)*6
			glow_line(v(mid-r,-68+y),v(mid+r,-68+y),fade(IVORY,s*(.66-.089*j)),1.38)
		ripples(v(69,-57),v(149,22),age*.5,AQUA,s,.02)
	elif layer==2:
		for j in 8:
			var z:=fposmod(age*.69+j*.164,1.0)
			var pt:=v(-85+j*32+15*cos(j+age*3),-66-z*121)
			star(pt,4*s*sin(z*PI),SUN,4,z)

func seraph(layer:int):
	var spread0:=smoothstep(-27,2,dt)
	var fly:=smoothstep(3,30,dt)
	if layer==0:
		var halo:=h+v(0,-98+18*(1-spread0))
		oval_arc(halo,v(39,7)*s,-.06,0,TAU,fade(SUN,s),2)
		oval_arc(halo,v(35,5)*s,-.06,0,TAU,fade(IVORY,s),1)
		glint(halo+v(35,0),5*s,IVORY)
		for sign_x:float in [-1.0,1.0]:
			var root:=hip+v(sign_x*9,-28)
			var tilt:float=-PI*.5+sign_x*lerpf(.34,1.18,spread0)-sign_x*.24*fly
			feather_fan(root,sign_x,spread0,113,tilt,s)
			feather_fan(root+v(sign_x*12,7),sign_x,spread0,70,tilt+sign_x*.83,s)
			oval_arc(root,v(85,28)*spread0,tilt,PI*1.45,TAU,fade(IVORY,.84*s),2.1)
		ripples(hip+v(0,92),v(105,23),age*.62,SUN,s)
	elif layer==2:
		for j in 11:
			var q:=clampf((dt+4-j*.86)/31.0,0,1)
			var side:float=-1 if j%2==1 else 1
			var pos:=hip+v(side*(84+sin(j*1.3+age*4)*33),-68+153*q+j*4)
			jewel(PLUME,pos,17+12*absf(cos(j)),q*(2+j*.3)+j,s*sin(q*PI))

func steady_breath(layer:int):
	var exhale:=smoothstep(-12,11,dt)
	var p:=hip+v(1,-17)
	if layer==0:
		for j in 4:
			var z:=fposmod(age*.36+j*.25,1)
			var r:=(126-49*exhale)*(.35+.65*z)
			oval_arc(p+v(0,-24+84*z),v(r,r*.29),-.13,0,TAU,fade(MINT,s*sin(z*PI)*.77),1.74)
		for i in 8:
			var q:=smoothstep(-35+2*i,7+i,dt)
			var loc:=p+Vector2.from_angle(i*TAU/8+q*.68)*116*(1-q)
			prism(loc,26*s,12,i*.76+age*.53,s*(1-q),MINT)
		if light:flash_ring(p,smoothstep(0,23,dt),117,AQUA)
	elif layer==2:
		for i in 8:
			var pulse0:=fposmod(age*.51+i*.125,1.0)
			var b:=p+v((i-3.5)*15+7*cos(age+i),127-125*pulse0)
			glint(b,4.8*s*sin(pulse0*PI),MINT)

func halos(layer:int):
	match id:
		&"perfect_mod":impeccable(layer)
		&"no_fail_mod",&"sudden_death_mod",&"the_unforgiving":life_thread(layer)
		&"blue_zenith":zenith_map(layer)
		&"tsukinami":
			if not light:night_tide(layer)
		&"ange_du_blanc_pur":seraph(layer)
		&"composure":steady_breath(layer)
