extends "res://Pippi/scenes/creature_visuals/performer/vignettes.gd"
const IMPROVISED=[
	&"hard_rock_mod",&"touch_device_mod",&"daidai_genome",&"break_section",&"camp_overtime",
	&"galaxy_collapse",&"harumachi_clover",&"cross_screen",&"grip_tape",&"reupload",
	&"hit_sound",&"circles",&"kyu_kurarin",&"padoru",&"down",
	&"lionheart",&"no_title",&"genryuu_kaiko",&"rule_cut",&"gumbarlzo",
	&"mmmmmmm",&"sound_chimera",&"capriccio_in_blue",&"through_the_fire_and_flames"
]

func instruments(layer:int):
	if layer!=0:return
	var c:=v(112,-148)
	var q:=smoothstep(-14,0,dt)
	var after:=smoothstep(-2,24,dt)
	var scale0:=1-.045*hit
	c+=v(6*hit,2*wave)
	var r:=57*s*scale0
	Silk.wash(a,Silk.SOFT,c,104,92,0,HONEY,.72*s)
	Silk.wash(a,Silk.DISC,c,r*.88,r,0,Color("311b20"),s)
	for j in 7:
		var z:=1.0-.094*j
		var hue:=Color("fff9ad") if j%3==0 else HONEY
		Silk.wash(a,Silk.RIM,c,r*.87*z,r*z,-.07,hue,s*(.37 if j>1 else .95))
		Silk.sheen(a,c,v(r*.87,r)*z,-.07,-2.84+j*.05+after,-2.12+j*.04+after,hue,.7*s,3.2)
	Silk.wash(a,Silk.GLASS,c,r*.36,r*.42,0,TAN,s)
	Silk.wash(a,Silk.SURFACE,c,r*.34,r*.41,0,SUN,s)
	for i in 5:
		var theta:=TAU*i/5.0+age*.47
		var pos:=c+v(cos(theta)*34,sin(theta)*40)*s
		Art.stamp(a,&"Leaf",pos,v(20,11)*s,theta+1.4,.82*s)
	var mallet:=n+v(99,0).rotated((c-n).angle()-.84*(1-q)-.61*after)
	line(n,mallet,fade(INK,s),6.3*s)
	line(n,mallet,fade(HONEY,s),3.7*s)
	ball(mallet,10*s,fade(BERRY,s),1.4,fade(SUN,s))
	Silk.glimmer(a,mallet,IVORY,1.24,hit*s)
	for j in 2:
		var x:=clampf(after*1.32-.29*j,0,1)
		Silk.wash(a,Silk.RIM,c,57+35*x,65+29*x,-.12,SUN,s*sin(PI*x)*.77)
	Silk.sheen(a,c,v(68,86)*s,0,-1.3,1.3,SUN,s*after,3.5)

func four_leaf(layer:int):
	if layer!=0:return
	var base:=f+v(4,-3)
	var pt:=base+v(12+6*wave,-42*k-8)
	Silk.wash(a,Silk.SOFT,pt,80,73,0,Color("b1dda1"),s*.72)
	cord(base,base+v(-4,-23),pt,fade(MINT,s),3.2)
	for j in 4:
		var frac:=smoothstep(-18+j*4,-4+j*4,dt)
		var rot:=j*PI*.5+.77+.17*wave
		var end:=pt+Vector2.from_angle(rot)*16*s*frac
		var hue:=Color("65b660") if j%2 else MOSS
		Silk.wash(a,Silk.SOFT,end,24,24,0,IVORY,s*frac*.59)
		at(end,rot+PI*.5,s*frac)
		if frac>.03:
			heart(Vector2.ZERO,14,hue)
			line(v(0,12),v(0,-6),IVORY,1.24)
			for side:float in [-1,1]:
				line(v(0,1),v(7*side,-5),PAPER,1.1)
		xf()
	mote(pt,5,SUN,s*k)
	var drop:=smoothstep(1,20,dt)
	for j in 2:
		var pos:=pt+v(48+13*j+drop*15,14-18*j)
		ticket(pos,MINT if j==0 else SUN,.2*j-.08,.78*s*drop,0)
		Art.stamp(a,&"Leaf",pt+v(33*j+25*drop,58*drop),v(14,17)*s,drop*3+j,s*drop)

func rest_light(layer:int):
	if id==&"break_section":
		if layer==0:
			Silk.wash(a,Silk.SOFT,h+v(-7,35),98,140,0,Color("faa568"),.53*s)
			var pad:=center+v(0,15)
			Silk.wash(a,Silk.GLASS,pad,31*s,6*s,0,TAN,s)
			Silk.sheen(a,pad,v(32,6)*s,0,0,PI,SUN,s,1.74)
			Silk.wash(a,Silk.SURFACE,pad,74,79,0,HONEY,s*k*.29)
			Silk.sheen(a,pad,v(75,79),0,-1.12,1.08,IVORY,s*k,1.72)
			for j in 11:
				var drift:=fposmod(age*.51+j*.107,1.0)
				mote(pad+v(sin(j*5.7)*78,-90*drift),2.6,SUN,s*drift*(1-drift)*2)
		tea(layer)
		return
	if layer==0:
		var p:=v(103,-62)
		Silk.wash(a,Silk.SOFT,p-v(16,63),146,89,-.18,Color("d46f75"),s*.68)
		var ridge:=PackedVector2Array()
		for j in 14:ridge.append(p+v(-92+j*15,-59-17*sin(1.32*j)-8*cos(j*2.17)))
		ridge.append(p+v(104,-24))
		ridge.append(p+v(-93,-24))
		poly(ridge,fade(INK_BLUE,s*.61))
		Silk.wash(a,Silk.SOFT,p,114,120,0,HONEY,.87*s)
		for j in 19:
			var drift:=fposmod(age*(.68+j*.016)+j*.31,1)
			var pt:=p+v(24*sin(j*7.43+age*3)+drift*31,-100*drift)
			mote(pt,3.4-1.2*drift,SUN,s*(1-drift))
		for j in 2:
			var q:=smoothstep(-11+6*j,13+6*j,dt)
			ticket(curve3(p,v(163,-180),f+v(6,-13),q),HONEY,.37-j*.5,s*sin(PI*q)*.75,0)
	fire(layer)
	if layer==1:
		at(n+v(10,-8),-.34,s)
		panel(-4,-9,34,16,HONEY,1,2,IVORY)
		star(v(17,-1),6,IVORY,5)
		xf()

static var echo_uv:=PackedVector2Array()

func fever(layer:int):
	if layer!=0:return
	# Reuse the actor's deformed hair mesh with the original closed-eye pose.
	if echo_uv.is_empty():
		for pt in a.face_points:
			echo_uv.append((pt/a.SCALE+a.ORIGIN)/a.BLINK.get_size())
	var m:=Color("75cbbd")
	for j in range(2,-1,-1):
		var q:=clampf((t-6-j*4)/12,0,1)
		var fade0:=s*q*(1-extra*.66)*(.53-j*.098)
		var delta:=v((35+32*j)*q,-6+sin(age*5-j*.83)*6)
		var tilt:=.11*(j-1)
		var hue:=m.lerp(PINK,.48 if j==1 else .0)
		var top:=h+delta
		var mid:=hip+delta
		var body0:=fade(hue,fade0*.67)
		for side in ["N","F"]:
			var shoulder:Vector2=a.d["shoulder"+side]+delta
			var elbow:Vector2=a.d["elbow"+side]+delta
			var palm:Vector2=a.d["hand"+side]+delta+v(-4*j,6*sin(age*6-j))
			line(shoulder,elbow,body0,14)
			line(elbow,palm,body0,10)
			ball(elbow,5,body0)
			ball(palm,6,body0)
			var knee:Vector2=a.d["knee"+side]+delta
			var heel:Vector2=a.d["ankle"+side]+delta
			line(a.d["hip"+side]+delta,knee,body0,18)
			line(knee,heel,body0,13)
			var end0:Vector2=a.d["toe"+side]+delta
			Silk.wash(a,Silk.DISC,heel.lerp(end0,.64),15,7,.18,INK_BLUE,fade0)
		poly([top+v(-19,1),top+v(19,1),mid+v(16,3),mid-v(15,0)],fade(hue.lightened(.44),fade0))
		poly([mid+v(-18,-3),mid+v(17,-3),mid+v(40,42),mid+v(7,51),mid+v(-38,45)],fade(hue.darkened(.39),fade0))
		poly([top,top+v(6,20),top+v(-3,27),top+v(-7,21)],fade(INK_BLUE,fade0))
		at(top,head+tilt)
		RenderingServer.canvas_item_add_triangle_array(a.get_canvas_item(),a.face_indices,a.face_vertices,PackedColorArray([fade(hue.lightened(.36),fade0*1.21)]),echo_uv,PackedInt32Array(),PackedFloat32Array(),a.BLINK.get_rid())
		xf()
		var take:=smoothstep(1+j*4,16+j*4,dt)
		ticket((mid+v(20,-2)).lerp(n,take),hue,tilt,s*sin(take*PI)*.82,0)
	var alarm0:=v(155,-129)
	var shake:=.21*sin(age*29)
	Silk.wash(a,Silk.DISC,alarm0,20*s,20*s,0,PAPER,s)
	at(alarm0,shake,s)
	ring(Vector2.ZERO,19,BERRY,2.8)
	line(v(0,-12),v(0,0),INK,2.15)
	line(v(0,0),v(11,3),INK,2.15)
	for x in [-1,1]:ball(v(15*x,-16),6,PINK,1.1)
	xf()

func snow_lane(layer:int):
	if layer==0:
		for j in 24:
			var phase:=fposmod(age*.66+j*.081,1)
			var p:=v(8+sin(j*3.63)*124+26*phase,-254+211*phase)
			mote(p,2.3+.65*(j%3),ICE,s*sin(PI*phase))
		var p:=v(94,-93)
		for j in 2:
			var pt:=p+v(56*j+19*wave,0)
			Silk.streak(a,pt-v(79,11),pt+v(24,3),6,BLUE,.82*s)
			Silk.glimmer(a,pt,ICE,.91,s)
	present(layer)

func blue_castle(p:Vector2):
	Silk.wash(a,Silk.SOFT,p,147,132,0,BLUE,s*.65)
	for j in 5:
		var w:=10.0+4*sin(2.4*j)
		var rise:=smoothstep(-25+2*j,-4+2*j,dt)
		var q:=p+v(29*(j-2),4)
		var peak:=(52+15*cos(2.37*j)+(45 if j==2 else 0))*rise+6
		var wall:=Color("647dc2").lerp(ICE,.14*j)
		at(q,0,s)
		box(-w,-peak,2*w,peak,wall)
		box(-w,-peak,w*.71,peak,Color("486690"))
		poly([v(-w-4,-peak),v(0,-peak-w*2),v(w+4,-peak)],INK_BLUE,1,AQUA)
		for i in 3:box(-1,-peak*.8+peak*.23*i,3,5,SUN)
		xf()
		Silk.streak(a,q+v(-12,6+j),q+v(17,7+j),4,ICE,.71*s)
	for j in 12:
		var root:=p+v(54*cos(j*2.11)*1.46,-4-7*sin(j))
		Silk.wash(a,Silk.GLASS,root,12*s,17*s,0,MOSS.lerp(INK_BLUE,.16*(j%5)),s)
	Silk.wash(a,Silk.SURFACE,p+v(4,7),87,13,0,ICE,s*.73)

func ember_valley(layer:int):
	if layer!=0:return
	var roar:=id==&"through_the_fire_and_flames"
	var p:=v(133,-51) if roar else v(117,-88)
	var flame:=.29+.71*smoothstep(-15,2,dt)
	var h0:=137.0 if roar else 87.0
	var crown0:=p-v(0,h0)
	var dark:=Color("311e33")
	Silk.wash(a,Silk.SOFT,crown0,138,128,0,dark,.83*s)
	Silk.wash(a,Silk.SOFT,p,115,h0,0,Color("ff4f24"),.78*flame*s)
	for side:float in [-1,1]:
		for j in 9:
			var high0:=13+j*6+sin(j*3.77+side)*9
			var loc:=p+v(side*(13+8*j),-high0*.43)
			Silk.wash(a,Silk.SOFT,loc,21,high0*.95,-side*.19,dark,s*(1-j*.082))
			Silk.streak(a,loc+v(-5*side,7),loc+v(0,-high0*.34),3,HONEY,s*(.4-j*.04))
		if not roar:continue
		var flap:=sin(age*6+.41*side)
		var root:=crown0+v(8*side,11)
		var joint:=root+v(33*side,-18-13*flap)
		var wing:=joint+v(63*side,-16-17*flap)
		for i in 8:
			var pt:=joint.lerp(wing,i/8.0)
			var vec:=(pt-root).normalized()
			var tip:=pt+vec*(12+11*flame)+v(0,43-2*i+sin(i*3)*6+10*flap)
			poly([root,pt,tip],fade(dark,s*.71))
		line(root,joint,fade(INK,s),5)
		line(joint,wing,fade(INK,s),3)
		Silk.streak(a,joint,wing,2.3,HONEY,.68*s)
	if roar:
		for i in 5:
			var pt:=crown0+v(6*sin(age*3+i*.91),8*i)
			Silk.wash(a,Silk.GLASS,pt,16-i,11,0,dark,s)
		for side:float in [-1,1]:
			var pt:=crown0+v(6*sin(age*3)+6*side,-2)
			Silk.wash(a,Silk.DISC,pt,4,1.7,-.32*side,SUN,s)
			poly([pt+v(0,-5),pt+v(8*side,-4),pt+v(14*side,-25)],fade(INK,s))
	for j in 21:
		var ph:=fposmod(age*(.94+.37*sin(j))+j*.117,1)
		var pt:=p+v((1.0-ph)*sin(j*5.2)*34+6*sin(j+age*4),-h0*.77*ph)
		var c:=HONEY if j%3==1 else SUN
		Silk.wash(a,Silk.SOFT,pt,(12+7*cos(j))*flame,(17+9*sin(j))*flame,-.25*sin(j+age*9),c,s*(1-ph))
		if j%3==0:mote(pt,3.41,IVORY,s*sin(PI*ph))
	Silk.streak(a,crown0+v(0,22),p,10,IVORY,s*flame)
	if roar:burning_pages(layer)
	else:heraldry(layer)

func open_eyes(layer:int):
	if layer!=0:return
	var pulse:=smoothstep(6,19,t)*(1-smoothstep(42,65,t))
	var p:=h+v(-1,-14)
	Silk.wash(a,Silk.SOFT,p,203,127,0,Color("0d0a16"),pulse*s*.94)
	for side:float in [-1,1]:
		var pt:=p+v(side*(67+31*k),-3+7*wave)
		var open:=pulse*(.65+.35*k)
		Silk.wash(a,Silk.SOFT,pt,50,31,0,Color("000009"),pulse*s)
		Silk.wash(a,Silk.SOFT,pt,30,11,-.29*side,PALE,.47*s*pulse)
		if open>.005:
			at(pt,-.27*side,s)
			poly([v(-22,0),v(-6,-5*open),v(7,-6*open),v(22,0),v(6,6*open),v(-6,5*open)],fade(IVORY,pulse))
			xf()
	chimera(layer)

func solar_flare(layer:int):
	collapse(layer)
	if layer!=0:return
	var p:=center+v(22,0)
	var path:=smoothstep(-24,0,dt)
	for j in 2:
		var r:=v(105+21*j,33+11*j)*s
		var theta:=-3.2+2.57*path+j*PI
		Silk.sheen(a,p,r,-.51,theta-2.44,theta,RED,s*.76,7.2)
		Silk.sheen(a,p,r,-.51,theta-1.52,theta,IVORY,s,2.4)
		mote(orbit_pt(p,r,theta,-.51),5,SUN,s)
		var take:=smoothstep(1+j*3,18+j*3,dt)
		var pos:=curve3(p,p+v(72,-98),v(160+31*j,-169),take)
		if j==0:
			ticket(pos,BLUE,.25*take,.84*s*take,0)
		else:
			mote(pos,14,SUN,take*s)
			Silk.glimmer(a,pos,IVORY,1.01,take*s)

func shrine(layer:int):
	if layer!=0:return
	var p:=v(135,-133)
	var rise:=smoothstep(-17,0,dt)
	Silk.wash(a,Silk.SOFT,p,135,113,-.27,BERRY,s*.55)
	at(p,-.17,s*(.75+.25*rise))
	for side:float in [-1,1]:
		var x:=43*side
		panel(x-6,-62,12,116,RED,1.3,2)
		box(x-6,29,12,24,INK)
		box(x-4,-51,3,78,HONEY)
		box(x-9,-52,18,6,INK)
		line(v(x*.59,-35),v(x*.59,-16),TAN,2.36)
		ball(v(x*.59,-13),9,BERRY,1.5,HONEY)
		box(x*.59-6,-24,12,4,INK)
		box(x*.59-6,-5,12,3,SUN)
	panel(-64,-42,128,8,RED,1.23,3)
	poly([v(-71,-65),v(-34,-59),v(34,-59),v(71,-65),v(67,-54),v(37,-50),v(-37,-50),v(-67,-54)],RED,1.23)
	strip([v(-71,-66),v(-34,-60),v(34,-60),v(71,-66)],INK,4.3)
	panel(-8,-57,16,23,INK,1,1,SUN)
	star(v(0,-46),4,SUN,5)
	xf()
	for j in 8:
		var fall:=fposmod(j*.17+age*.6,1)
		var q:=p+v(64*sin(j+age*2),139*fall-91)
		at(q,age+j,.29*s*(.52+fall))
		panel(-9,-17,18,34,IVORY,1.4)
		box(-4,-12,8,7,RED)
		box(-4,-1,8,12,TAN)
		xf()
	ticket(curve3(p+v(2,31),p-v(25,62),f,k),PINK,.41-.77*k,.78*s*rise,2)
	if light:mote(p,11,SUN,s*hit)

func extras(layer:int):
	match id:
		&"hard_rock_mod":
			if layer!=0:return
			var after:=stroke_time(.42)
			var spot:Vector2=imprint
			for j in 2:
				var pos:=spot+v(9+17*j,-54*j)
				Silk.note(a,pos,(16+6*hit)*s,RED,1+j,s*(1-after),.37*(1-k))
			ticket(curve3(spot,v(197,-224),f,after),RED,-.24+after*.31,s*.84*sin(PI*after),1)
		&"touch_device_mod":
			if layer!=2:return
			var i:int=maxi(0,beat+a.play.step_offset)%2
			for j in 2:
				var pt:Vector2=a.inputs.TOUCH[j]+v(0,-3)
				var q:=stroke_time(.21) if i==j else .86
				Silk.note(a,pt,(11.4+3*hit)*s,MINT if i==j else SURF,1+j,(1-q*.62)*s,.18*(1-q))
			touch_marks(layer)
		&"daidai_genome":
			if layer!=0:return
			var p:=v(139,-154)
			Silk.wash(a,Silk.SOFT,p,73,101,0,SURF,.47*s)
			chromosome(layer)
			var after:=stroke_time(.39)
			ticket(p+v(0,22-57*after),HONEY,.14*wave,s*.84*sin(PI*after),0,cos(TAU*after))
			Silk.glimmer(a,p+v(13,-29),SUN,.73,s*after)
		&"grip_tape":
			if layer!=1:return
			tape(layer)
			var bar:Vector2=a.d.nib-a.d.tail
			var span:=minf(bar.length()*.37,n.distance_to(f))
			var start:=n+bar.normalized()*5
			var stop:=start+bar.normalized()*span*smoothstep(.0,.68,u)
			for i in 2:
				var d:=bar.normalized().orthogonal()*(-3+4*i)
				Silk.streak(a,start+d,stop+d,2,PINK if i else IVORY,s*.81)
			Silk.glimmer(a,stop,IVORY,.67,s*k)
		&"circles":
			if layer!=0:return
			var p:=v(137,-149)
			for j in 2:Silk.wash(a,Silk.SOFT,p+v(0,-33+64*j),111,83,0,BLUE if j==0 else HONEY,.58*s)
			for i in 32:
				var loc:=p+v(17*(i%8)-56,-44+25*floorf(i/8.0)-9*wave)
				var hue:=ICE if i<16 else IVORY
				poly([loc+v(-8,9),loc+v(8,9),loc+v(0,-5)],fade(hue,s*(.12+.08*sin(6*age+i))))
			orbit_fetch(layer)
		&"genryuu_kaiko":
			if layer!=0:return
			var p:=v(121,-144)
			Silk.wash(a,Silk.SOFT,p,122,99,0,MAUVE,s*.62)
			for side:float in [-1,1]:
				var dir:=PI if side<0 else .0
				feather_fan(p-v(0,13),side,k,67,dir-.82*side,s)
				var theta:=.72*side-PI/2
				Silk.sheen(a,p,v(71,76)*s,.0,theta-.56,theta+.56,MAUVE,k*s,8.2)
			retrieve_card(layer)
		&"rule_cut":
			if layer!=0:return
			var p:=v(124,-168)
			for side:float in [-1,1]:
				var col:=RED if side<0 else BLUE
				var off:=v(16*side,-16*side)*k
				Silk.wash(a,Silk.SOFT,p+off,77,45,-.77,col,s*.88)
				for j in 4:
					var loc:=p+off+v(-36+25*j,-32*side+8*sin(age*8+j))
					Silk.streak(a,loc,loc+v(13,-15),4,col,s)
			split_cut(layer)
		&"mmmmmmm":
			if layer!=0:return
			var active:int=a.inputs.action
			for j in 2:
				var pt:Vector2=a.inputs.PADS[j]
				var tint:=MAUVE if j==0 else SUN
				var y:float=a.inputs.travel if active==j else .0
				at(pt+v(0,3+y*3),.0,s)
				panel(-17,-5,34,18,tint.darkened(.38),1.5,4)
				panel(-15,-7,30,9,tint,1,3,IVORY)
				xf()
				for i in 6:
					var z:=fposmod(.20*progress+.55*age+i*.16,1)
					var loc:=pt+v(91*z,-85*z+14*sin(6*z+j*PI))
					mote(loc,2.5+3*z,tint,s*(1-z*.53))
				Silk.streak(a,pt,pt+v(20,-37),5,tint,y*s)

func solo_cues(layer:int):
	match id:
		&"cross_screen",&"reupload",&"down",&"no_title":vignettes(layer)
		&"hit_sound":instruments(layer)
		&"harumachi_clover":four_leaf(layer)
		&"break_section",&"camp_overtime":rest_light(layer)
		&"kyu_kurarin":fever(layer)
		&"padoru":snow_lane(layer)
		&"capriccio_in_blue":
			if layer==0:blue_castle(v(143,-130))
			conduct(layer)
		&"through_the_fire_and_flames",&"lionheart":ember_valley(layer)
		&"sound_chimera":open_eyes(layer)
		&"galaxy_collapse":solar_flare(layer)
		&"gumbarlzo":shrine(layer)
		_:extras(layer)
