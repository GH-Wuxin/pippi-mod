extends "res://Pippi/scenes/vfx/folio/brush.gd"
# Skill designs are keyed by the actual card, never by a sentiment, role or palette lookup.
const LIME := Color("b4fa68")
const MINT := Color("5cffcc")
const ROSE := Color("ff9cc0")
const CORAL := Color("ff6244")
const INK := Color("100b22")
const ICE := Color("c6f3ff")
const RED := Color("ff2449")
const SKY := Color("a8dcff")

func slip(p: Vector2,h: float,ang: float,tint: Color,crest: int=0) -> void:
	if h < 0.8 or tint.a < 0.002: return
	var dy := v(ang+PI/2,h)
	var dx := v(ang,h*0.71)
	var rim := PackedVector2Array([p-dx-dy,p+dx-dy,p+dx+dy,p-dx+dy,p-dx-dy])
	poly([rim[0],rim[1],rim[2],rim[3]],ink(INK,tint.a*0.84))
	beam(rim,tint,maxf(1.5,h*0.063),0.47)
	seg(p-dx*0.65+dy*0.48,p+dx*0.65+dy*0.48,ink(tint,0.77),1.6)
	seg(p-dx*0.65+dy*0.68,p+dx*0.2+dy*0.68,ink(tint,0.53),1.2)
	var q := p-dy*0.22
	match crest%3:
		0:
			diamond(q,h*0.35,tint,ang,1.9)
			disc(q,h*0.1,ink(W,tint.a))
		1:
			ring(q,h*0.31,tint,2.3)
			spark(q,h*0.19,h*0.19,ink(W,tint.a),ang)
		2:
			poly([q-dx*0.27-dy*0.3,q+dx*0.42,q-dx*0.27+dy*0.3],tint)

func plate(p: Vector2,r: float,col: Color,tilt: float=0.0) -> void:
	if r < 0.3: return
	var path := PackedVector2Array()
	for point: Vector2 in [Vector2(0,-1),Vector2(0.86,-0.75),Vector2(0.72,0.39),Vector2(0,1),Vector2(-0.72,0.39),Vector2(-0.86,-0.75)]:
		path.append(p+point.rotated(tilt)*r)
	poly(path,ink(col,0.22))
	path.append(path[0])
	beam(path,col,3.3,0.76)
	beam([path[1],p,path[5]],ink(W,col.a*0.56),1.75)
	seg(p,path[3],ink(W,col.a*0.56),1.75)

func chevron(p: Vector2,s: float,col: Color,ang: float=0.0) -> void:
	var dx := v(ang,s)
	var dy := dx.orthogonal()
	beam([p-dx+dy,p,p-dx-dy],col,maxf(1.8,s*0.31),0.61)

func paint(id: String,t: float,src: Vector2,_beats: int,flags: int) -> void:
	var a := env(t,0.09,0.58)
	var f := out3(t)
	var d := src.limit_length(330.0)
	match id:
		"song_change":
			var p := Vector2(66 + 43 * f, -114 - 20 * f)
			plate(p, 26.0 * f, ink(C,a))
			for j in 2:
				var tip := p + Vector2(43+j*18,0)
				chevron(tip,10.0,ink(W if j==1 else C,a),0.0)
			ring(p, 40*f, ink(SKY,a),2, t*TAU, PI*1.45,0.6)
		"defend_pippi":
			# Two palms visibly meet around a curved rose screen, deflecting a streak.
			for i in 2:
				var center := Vector2(46.0+i*4,0)
				var radius := 68.0+27.0*f+9*i
				ring(center,radius,ink(ROSE if i else W,a),4.0-i*2,-1.38,2.76*f,0.69)
				disc(center+v(-1.38+2.76*f,radius),5.0,ink(P,a),0.9)
			plate(Vector2(91.0*f,0),47*f,ink(P,a),0.11)
			var point := Vector2(135,-12)
			trail(Vector2(201,-76),point+Vector2(34,-19),point,t*3.3,ink(W,a),6)
			spark(point,40.0,53.0,ink(W,env(k(t,0.19,0.86))),0.12)
			burst(point,k(t,0.2,1.0),ROSE,8,77)
		"hand_speed":
			# Two pads are pressed out of phase. Their small up arrows turn into a block.
			for i in 2:
				var p := Vector2(-56+112*i,54.0)
				var press := pow(0.5+0.5*cos(6.0*PI*t+i*PI),2.0)
				var head := p+Vector2(0,-14.0+14.0*press)
				var col := C if i==0 else ROSE
				ellipse(p,45.0,19.0,ink(col,a),5)
				ellipse(head,41.0,16.0,ink(W,a),3.5)
				haze(head,42,24,ink(col,a))
				for j in 3:
					var u := fposmod(t*1.7+j/3.0+i*0.17,1.0)
					chevron(head+Vector2(0,-20.0-104*u),12.0,ink(col,a*(1.0-u)),-PI*0.5)
			plate(Vector2(0,-21),29.0*f,ink(V,a))
		"warmup":
			# Morning light rolls over a screen and lifts a fresh card out of it.
			var p := Vector2(-13,22)
			for i in 13:
				var ang := -PI+PI*i/12.0
				tick(p,43.0+18*t,ang,(18.0+19.0*(i%2))*f,ink(Y,a),3.1)
			ring(p,40.0,ink(Y,a),8.0,-PI,PI,0.79)
			haze(p,147,32,ink(CORAL,a*0.77))
			seg(p+Vector2(-111,0),p+Vector2(123,0),ink(W,a),2.6)
			seg(p+Vector2(0,0),p+Vector2(0,42),ink(ROSE,a),8)
			seg(p+Vector2(-44,42),p+Vector2(44,42),ink(ROSE,a),4.5)
			slip(quad(p,Vector2(41,-118),Vector2(102,-48),f),31.0*f,0.36*f,ink(ROSE,a),1)
		"speed_change":
			# A sparsely spaced blue timeline becomes an amber double-density section.
			var rail := Vector2(-146,-50)
			seg(rail,rail+Vector2(294,0),ink(W,a*0.73),2.4)
			var split := Vector2(-21,-50)
			seg(split+Vector2(0,-31),split+Vector2(0,39),ink(W,a),3.7,0.61)
			for i in 10:
				var q := rail+Vector2(i*42+17 if i<3 else 143.0+(i-3)*23.0,0)
				note(q,12.0 if i<3 else 10.0,ink(C if i<3 else Y,a),i+1 if i<3 else i-2)
			var u := t*0.69 if t<0.55 else 0.38+(t-0.55)*1.38
			var head := rail+Vector2(u*294,0)
			seg(head+Vector2(0,-21),head+Vector2(0,28),ink(W,a),3.4,0.91)
			plate(Vector2(28,34),41.0*f,ink(C.lerp(Y,u),a))
			chevron(Vector2(-11,33),13,ink(W,a))
			chevron(Vector2(70,33),13,ink(W,a))
		"replay":
			# Recover an old card by threading it backwards across three recorded notes.
			var p := Vector2(-93,55)
			var q := Vector2(91,-40)
			var bend := Vector2(6,-97)
			seg(p,q,ink(V,a*0.46),2.4)
			for i in 3:
				note(p.lerp(q,i*0.5),18.0,ink(V,a),i+1)
			trail(q,bend,p,t*1.26,ink(C,a),6,0.56)
			if not (flags&8):
				slip(quad(q,bend,p,smoothstep(0.0,0.83,t)),30.0,-0.42+0.8*t,ink(ROSE,a),2)
			for i in 2:
				var x := Vector2(25+i*22,53)
				poly([x+Vector2(0,-13),x+Vector2(-19,0),x+Vector2(0,13)],ink(C,a))
		"miss":
			# A deliberate miss tears open the selected slip. Existing card selection remains authoritative.
			if t<0.59:
				slip(O,52.0,-0.14,ink(W,a*(1.0-k(t,0.19,0.59))),1)
			for i in 2:
				var vec := v(PI/4+i*PI/2,52.0*f)
				seg(-vec,vec,ink(RED,a),16.5,0.94)
				seg(-vec,vec,ink(W,a),7,0.67)
			for i in 9:
				var ang := 0.3+i*TAU/9.0
				var p := v(ang,143.0*out3(k(t,0.19,0.94)))+Vector2(0,36.0*t*t)
				diamond(p,9.0,ink(ROSE,env(k(t,0.2,1.0))),t*3.0+i)
			burst(O,t,RED,12,148)
		"stack":
			# A green stack visibly settles with a different landing time per plate.
			for i in 5:
				var u := k(t,i*0.072,0.54+i*0.072)
				var p := Vector2(-22.0+i*9.0,59.0-16.0*i-132.0*(1.0-out3(u)))
				var r := 52.0-i*3.2
				ellipse(p,r,0.44*r,ink(MINT,a*u),4.0,-0.04)
				ellipse(p,r-7,0.44*r-3,ink(W,a*u*0.7),1.6,-0.04)
				haze(p,r,19.0,ink(LIME,a*u*0.39))
			note(Vector2(13,-19),27.0*f,ink(LIME,a),1,36.0*(1.0-f))
		"box_select":
			if flags & 4:
				if flags & 1024:
					for j in mini(10,_beats):
						var loc := Vector2((j-(_beats-1)*0.5)*18,-76)
						trail(loc,loc+Vector2(54,21),Vector2(18,26),f,ink(ROSE,a),5,0.47)
					plate(Vector2(12,24),54*f,ink(C,a))
					label(Vector2(12,24),"×"+str(_beats),31,ink(W,a))
				else:
					var half := Vector2(107,52)*f
					var corner := Vector2(half.x,-half.y)
					if f>0.02:
						beam([-half,corner,half,-corner,-half],ink(SKY,a),3,0.7)
					spark(half,12,21,ink(W,a))
				return
			# The cursor encloses 1–3; a grey fourth is deliberately outside the box.
			var p := Vector2(-139,-58)
			var q := p+Vector2(185.0,99.0)*f
			for i in 4:
				var pos := Vector2(-112+52*i+(45 if i==3 else 0),-10.0+16.0*sin(i*0.97))
				note(pos,18.5,ink(C if i!=3 else Color("8586a3"),a),i+1)
			var h := Vector2(q.x,p.y)
			var l := Vector2(p.x,q.y)
			if f>0.01:
				poly([p,h,q,l],ink(B,a*0.24))
				beam([p,h,q,l,p],ink(C,a),2.4,0.58)
				for point: Vector2 in [p,h,q,l]:
					diamond(point,5.4,ink(W,a),PI*0.25)
			poly([q,q+Vector2(5,30),q+Vector2(27,16)],ink(W,a))
		"pen_defense":
			# A graphite-barrel tablet pen catches three separate deflections.
			var shaft := v(-0.51+0.22*(1.0-f),123)
			seg(-shaft,shaft,ink(INK,a),20)
			seg(-shaft+Vector2(-2,-4),shaft+Vector2(-2,-4),ink(SKY,a),4.3)
			poly([shaft-shaft.orthogonal()*0.082,shaft*1.19,shaft+shaft.orthogonal()*0.082],ink(W,a))
			for i in 3:
				var u := k(t,0.115*i,0.71+0.11*i)
				var p := shaft*(-0.55+0.62*i)
				var q := p+Vector2(45,-77)
				trail(q,p+Vector2(11,-46),p,u*2.2,ink(Y,a),3.2,0.7)
				burst(p,k(u,0.33,1.0),Y,6,51)
			plate(Vector2(5,38),28*f,ink(C,a))
		"flow":
			var path := PackedVector2Array()
			for i in 30:
				var u := i/29.0
				path.append(Vector2(-140+280*u,51.0*sin(u*TAU+0.3*t*PI)-16.0))
			beam(path,ink(SKY,a*0.65),4.2,0.58)
			for i in 8:
				var q := path[roundi(29.0*i/7.0)]
				var color := Y.lerp(B,i/7.0)
				note(q,14.5,ink(color,a),8-i,44.0*absf(i/7.0-t))
			var cursor := path[roundi(t*29.0)]
			ring(cursor,28.0,ink(W,a),3.3,0,TAU,0.87)
			slip(Vector2(87,65-18*t),23.0*f,0.23,ink(C,a),1)
		"bonus_pp":
			for i in range(2,-1,-1):
				var p := Vector2((i-1)*52.0*f,-14-i*10.0*f)
				var tint := Y if i==1 else C
				slip(p,43.0,(i-1.0)*0.26,ink(tint,a),i)
				label(p+Vector2(0,-9),"S" if i==1 else "A",22,ink(W,a))
			var q := Vector2(0,70-20*f)
			haze(q,113,34,ink(LIME,a*0.67))
			label(q,"+PP",27,ink(W,a))
			for i in 5:
				spark(Vector2(-96+i*48,-74-29.0*sin(i+3*t)),6,11,ink(Y,a),t)
		"low_ar":
			# Several slow yellow approach circles overlap, drifting out of phase around the enemy.
			for i in 5:
				var p := Vector2(-59.0+28*i,19.0*sin(1.17*i+t))
				ring(p,32.0+(1.0-k(t,0.09*i,1.0))*(38+9*i),ink(Y,a*(0.51+i*0.08)),2.7)
				disc(p,9.0,ink(B if i%2 else RED,a),0.51)
			chevron(Vector2(0,63+24*t),21,ink(SKY,a),PI/2)
			if d.length()>12:
				trail(O,d*0.5+Vector2(0,75),d,t*1.23,ink(SKY,a),4,0.38)
		"break_section":
			# Sunset blinds and a steaming cup. Two short bars resolve into a rest.
			haze(O,160.0,110.0,ink(CORAL,a*0.51))
			for i in 6:
				var p := Vector2(-80.0,-80+i*26.0)
				seg(p,p+Vector2(176.0*f,-28.0),ink(Y,a*0.41),7.0)
			var q := Vector2(-23,25)
			ring(q+Vector2(34,9),17.0,ink(W,a),4.7,-1.68,3.29)
			poly([q+Vector2(-36,-9),q+Vector2(36,-9),q+Vector2(25,33),q+Vector2(-25,33)],ink(Color("fff2cf"),a))
			ellipse(q+Vector2(0,-10),35.0,9.0,ink(W,a),4.7)
			ellipse(q+Vector2(0,38),56,9,ink(ROSE,a),3.2)
			for i in 2:
				var pts := PackedVector2Array()
				for j in 12:
					pts.append(q+Vector2(-13+23*i+6*sin(j*0.58+t*7.0+i),-29-j*5.0))
				beam(pts,ink(W,a*0.69),2.1)
				seg(Vector2(54+i*19,-17),Vector2(54+i*19,14),ink(Y,a),8.3,0.79)
		"delete_beatmap":
			# The selected red menu entry is wiped left-to-right and breaks into square pixels.
			for i in 4:
				var p := Vector2(-116.0,-61+36*i)
				var q := p+Vector2(226.0,0)
				var u := k(t,0.14+0.067*i,0.88+0.03*i)
				var color := RED if i<3 else Color("7b778e")
				seg(p.lerp(q,u),q,ink(color,a*0.83),28.0)
				if u<0.29:
					seg(p+Vector2(16,0),q-Vector2(37,0),ink(W,a*(1-u*3.3)),3.3)
				for j in 4:
					var s := p.lerp(q,u)+Vector2(-4.0-j*13.0*u,19.0*cos(j*17+i)*u)
					diamond(s,6.0-j,ink(ROSE,a*u),PI*0.25)
			var q := Vector2(-112.0+221.0*f,0.0)
			seg(q+Vector2(0,-95),q+Vector2(0,85),ink(W,a),2.5,0.84)
		"bookmark":
			# Open the dark book on the target. The red ribbon remains after its pages close.
			for side: float in [-1.0,1.0]:
				var edge := Vector2(85.0*side*f,-45.0-11.0*t)
				var p := Vector2(0,-41)
				var drop := Vector2(0,99)
				var rim := PackedVector2Array([p,edge,edge+drop,p+drop,p])
				if f>0.01:
					poly([p,edge,edge+drop,p+drop],ink(INK,a*0.86))
					beam(rim,ink(SKY,a),2.7)
				for i in 4:
					var q := Vector2(12.0*side,-20.0+17.0*i)
					seg(q,edge*0.8+Vector2(0,19.0+i*17.0),ink(SKY,a*0.56),1.7)
			var y := -74.0+96.0*out3(k(t,0.08,0.66))
			var x := 23.0*f
			var ribbon_end := Vector2(x,y)
			seg(Vector2(x,-88),ribbon_end,ink(RED,a),25.0)
			poly([ribbon_end+Vector2(-12.5,-1),ribbon_end+Vector2(-12.5,19),ribbon_end+Vector2(0,-1)],ink(RED,a))
			poly([ribbon_end+Vector2(0,-1),ribbon_end+Vector2(12.5,19),ribbon_end+Vector2(12.5,-1)],ink(RED,a))
			burst(ribbon_end,t,Y,7,74)
		"doubletap":
			# Left and right inputs fire in rapid succession. The twin outlines overlap into a guard.
			for i in 2:
				var u := k(t,0.15*i,0.72+0.15*i)
				var p := Vector2(-48+88*i,25-43*i)
				note(p,31,ink(MINT,a),i+1,51.0*(1.0-out3(u)))
				ellipse(p,72.0*out3(u),71.0*out3(u),ink(ICE,a*(1.0-u)),3.0)
				var q := Vector2(112,41.0*i-21)
				diamond(q,25,ink(Y,a*0.87),PI/4)
				label(q,"K"+str(i+1),14,ink(INK,a),0.0)
				spark(p+Vector2(17,-22),13.0,23.0,ink(W,a*env(u)),0.41)
		"ez_power":
			# Lift one choice from three very different stacks. A mint candy turns in the middle.
			var colors := [B,V,CORAL]
			for i in 3:
				var p := Vector2(-100.0+100.0*i,42.0+25.0*sin(i*PI*0.5))
				for j in 2:
					slip(p+Vector2(j*6,7.0-j*7),22,0.08*(i-1),ink(colors[i],a),i)
				trail(p,p*0.58+Vector2(0,-75),Vector2(0,-44),t*1.23-i*0.06,ink(colors[i],a),4)
			var top := Vector2(0,-40.0*f)
			for side: float in [-1.0,1.0]:
				var r := top+Vector2(45.0*side,0)
				poly([r,r+Vector2(31.0*side,-21),r+Vector2(31.0*side,21)],ink(LIME,a*0.94))
			haze(top,82,47,ink(MINT,a))
			label(top,"EZ",35,ink(W,a))
		"song_select":
			for i in 5:
				var p := Vector2(-119.0+(0 if i==2 else 33.0),-71.0+i*35.5)
				var col := P if i==2 else SKY
				var u := k(t,i*0.037,0.4+i*0.037)
				p.x += 63.0*(1.0-out3(u))
				seg(p,p+Vector2(184,0),ink(INK,a*0.85),29.0)
				seg(p,p+Vector2(0,9),ink(col,a*u),5.0)
				disc(p+Vector2(21,0),8.4,ink(col,a*u),0.83)
				seg(p+Vector2(38,-4),p+Vector2(116-17.0*sin(i*12.6),-4),ink(W,a*u),2.4)
				for j in (i+3):
					diamond(p+Vector2(41.0+9*j,5),3.3,ink(Y,a*u))
			slip(Vector2(91.0,18.0-55.0*f),37,0.23,ink(P,a),2)
		"add_to_collection":
			var p := Vector2(-81.0,11)
			var folder := PackedVector2Array([p+Vector2(0,-53),p+Vector2(41,-53),p+Vector2(59,-33),p+Vector2(153,-33),
				p+Vector2(153,42),p+Vector2(0,42)])
			poly(folder,ink(INK,a*0.93))
			beam(folder,ink(LIME,a),2.6)
			for i in 3:
				var q := Vector2(-46+46.0*i,-105.0+101.0*out3(k(t,i*0.08,0.72+i*0.08)))
				slip(q,33.0,0.14*(i-1),ink([C,V,P][i],a),i)
			var flap := PackedVector2Array([p+Vector2(-5,-10),p+Vector2(162,-10),p+Vector2(152,53),p+Vector2(0,53)])
			poly(flap,ink(Color("245130"),a*0.93))
			beam(flap,ink(LIME,a),2.2)
			var q := Vector2(2,29)
			seg(q-Vector2(0,14),q+Vector2(0,14),ink(W,a),4.5)
			seg(q-Vector2(14,0),q+Vector2(14,0),ink(W,a),4.5)
		"salvage_combo":
			if flags & 4 and flags & 1024:
				for sign_x in [-1,1]:
					plate(Vector2(sign_x*83*(1-f),-13),64,ink(MINT,a),sign_x*0.34*(1-f))
				label(O,"×2",43,ink(W,a*f))
				return
			# The weak 100/50 judgements are stitched back together instead of announcing a miss.
			var left := Vector2(-125.0+78.0*f,-67.0+31*f)
			var right := Vector2(123.0-74.0*f,-29)
			label(left,"100",29,ink(LIME,a))
			label(right,"50",28,ink(Y,a))
			var p := Vector2(0,30)
			plate(p,51*f,ink(C,a))
			for i in 6:
				var q := p+Vector2(0,-28.0+10.0*i)
				seg(q+Vector2(-11,4),q+Vector2(11,-4),ink(W,a*float(f>i*0.16)),2.7)
			trail(left,Vector2(-104,27),p,t*1.37,ink(LIME,a),4.5)
			trail(right,Vector2(107,23),p,t*1.37,ink(Y,a),4.5)
		"skip_intro":
			# Jump past the intro line, pulling a card with it. Only the funded branch gets a gold zero.
			var p := Vector2(-136,52)
			seg(p,p+Vector2(274,0),ink(SKY,a*0.47),4.7)
			seg(p,p+Vector2(264*f,0),ink(ROSE,a),6.2)
			seg(Vector2(70,36),Vector2(70,68),ink(W,a),4.9)
			for i in 3:
				var q := Vector2(-97+43*i+94*f,-24)
				poly([q+Vector2(-26,-26),q+Vector2(4,0),q+Vector2(-26,26)],ink(Y.lerp(ROSE,i/2.0),a))
			var target := Vector2(115,-5)
			slip(target,44.0*f,0.23,ink(SKY,a),2)
			if not (flags&2) and not (flags&4):
				disc(target+Vector2(-25,-41),17,ink(Y,a),0.74)
				label(target+Vector2(-25,-41),"0",19,ink(INK,a),0.0)
		"camp_overtime":
			var p := Vector2(-35,36)
			haze(p,135,63,ink(CORAL,a*0.72))
			for i in 2:
				var dir := v(0.26*(1-2*i),66)
				seg(p-dir,p+dir,ink(Color("8c493f"),a),13.0)
				seg(p-dir,p+dir,ink(Y,a*0.74),2.3)
			for i in 5:
				var x := float(i-2)*13.5
				var height := 49.0+20.0*cos(17*t+i)+31.0*(1-absf(x)*0.031)
				var q := p+Vector2(x-8.0*sin(t*9+i),-height*f)
				var r := p+Vector2(x,0)
				poly([r+Vector2(-17,0),q,r+Vector2(16,0)],ink(CORAL.lerp(Y,i%3*0.36),a))
				disc(q+Vector2(x,-49*t),2.45,ink(Y,a),1.0)
			var q := Vector2(73,-14-25*f)
			seg(q+Vector2(-33,5),q+Vector2(33,-5),ink(Y,a),42.0)
			label(q,"−pp",20,ink(INK,a),0.0)
		"hit_three_hundred":
			# The judgement explicitly blooms cyan, with the faint, receding second note from the cover.
			note(Vector2(86,-66-22*t),20,ink(B,a*0.69),2,21.0*t)
			haze(O,141.0,62.0,ink(C,a*0.88))
			var size := roundi(26.0+49.0*f-17.0*t)
			label(O,"300",size+5,ink(C,a),0.54)
			label(O,"300",size,ink(W,a),0.0)
			for i in 2:
				var dir := Vector2(1.0-2*i,0)
				spark(dir*118.0*f,19,10,ink(W,a),i+2*t)
			plate(Vector2(0,63),22*f,ink(SKY,a))
		"cycle_hit":
			# Chalk diamond, spinning ball, red stitches: the mark is NOT a claim the proc succeeded.
			diamond(O,86*f,ink(W,a*0.76),0,3.0)
			for i in 4:
				diamond(v(i*PI/2,86.0*f),7.0,ink(W,a),PI/4)
			var q := v(-PI/2+TAU*f,83.0*(1.0-0.63*t))
			disc(q,23.0,ink(W,a),0.81)
			for side: float in [-1.0,1.0]:
				var path := PackedVector2Array()
				for i in 11:
					var r := Vector2(side*(6.0+9.0*pow((i-5)/5.0,2.0)),i*3.1-15.5).rotated(t*4.0)
					path.append(q+r)
					if i%2==0:
						seg(q+r-v(t*4.0,3.0),q+r+v(t*4.0,3.0),ink(RED,a),1.3)
				beam(path,ink(RED,a),1.5)
			ring(O,54,ink(Y,a),3.2,t*TAU,4.56,0.82)
			chevron(v(TAU*t+4.56,54),12,ink(Y,a),TAU*t+6.1)
		"save_me":
			# Reaching lines climb out of a charcoal pit toward a single break in the clouds.
			var p := Vector2(0,-93)
			for i in 6:
				var q := Vector2(-105.0+i*42.0,75+15*sin(i+t))
				var dest := p+Vector2(-18.0+i*7.0,0)
				poly([q+Vector2(-21,0),dest,q+Vector2(22,0)],ink(SKY,a*0.08))
				trail(q,q*0.57+Vector2(7.0*cos(2*i),-30.0),dest,t*1.23-i*0.058,ink(SKY,a),2.5)
			for i in 6:
				haze(Vector2(-115.0+i*44,76+12*sin(i*2+t)),76,46,ink(INK,a))
			haze(p,99,38,ink(ROSE,a*0.79))
			spark(p,79,26,ink(W,a))
			plate(Vector2(0,37-50*f),51.0*f,ink(ICE,a))
		"double_time_mod":
			# The compressed purple run rushes into a physical key, then pops a card from its far side.
			var pad := Vector2(39.0,31.0+13.0*sin(t*PI*4))
			diamond(pad,53.0,ink(INK,a*0.93),PI*0.25)
			diamond(pad,53.0,ink(V,a),PI*0.25,5.5)
			for i in 8:
				var u := fposmod(t*1.7+i*0.125,1.0)
				var p := Vector2(-157.0+196.0*u,-50.0-32.0*sin(u*PI)+82.0*u*u)
				note(p,13.0,ink(V,a),i+1)
			chevron(pad+Vector2(-7,0),12.0,ink(W,a))
			chevron(pad+Vector2(12,0),12.0,ink(W,a))
			slip(Vector2(108,-37*f),26.5*f,0.37,ink(ROSE,a),2)
		"relax_mod":
			# One relaxed cursor lets the ordered chart play itself, left to right.
			var from := Vector2(-126.0,16.0)
			var to := Vector2(123.0,-26.0)
			var bend := Vector2(-68,-85)
			for i in 4:
				var p := quad(from,bend,to,i/3.0)
				var pass_by := 1.0-k(absf(t-i*0.25),0.0,0.21)
				note(p,21.0+pass_by*6.0,ink(P,a),i+1,pass_by*22.0)
			trail(from,bend,to,1.23*t,ink(ROSE,a),5.6,0.47)
			for i in 3:
				var p := Vector2(-63.0+42*i,61.0-15*sin(i+t*2))
				chevron(p,14.0,ink(SKY,a*0.76))
		"auto_mod":
			# Four piles enter one crank mechanism; the visible slots pass beneath a moving carriage.
			var colors := [C,P,V,Y]
			for i in 4:
				var theta := (i+0.5)*PI/2
				var p := v(theta,151.0)*Vector2(1.13,0.78)
				slip(p,29,-0.16+i*0.11,ink(colors[i],a),i)
				trail(p,0.61*p+v(theta+PI*0.5,37),O,t*1.56-0.097*i,ink(colors[i],a),5.6,0.64)
			disc(O,55,ink(INK,a*0.88))
			ring(O,50.0,ink(ICE,a),4.2)
			for i in 12:
				tick(O,49,TAU*i/12.0+t*4.6,11.0,ink(C,a),8.0)
			seg(Vector2(-79,0),Vector2(79,0),ink(B,a),16)
			var q := Vector2(74.0*sin(TAU*t),0)
			seg(q-Vector2(0,15),q+Vector2(0,15),ink(W,a),4.6,0.76)
			label(Vector2(0,-24),"AUTO",16,ink(W,a))
		"furioso_melodia":
			# Thin corona, dark disc, a vertical lightning filament, then the encore.
			haze(O,194.0,28.0,ink(CORAL,a*0.73))
			var p := Vector2(-28,0)
			halo(p,114.0,ink(CORAL,a))
			disc(p,55.0*f,ink(INK,a))
			ring(p,56.0*f,ink(Y,a),4.7,t*3.2,5.8,0.91)
			ring(p,61.0*f,ink(W,a),1.9,1.61-t,3.0)
			for i in 15:
				var ang := TAU*i/15.0+t*0.83
				var q := p+v(ang,62.0*f)
				trail(q,q+v(ang+0.58,66.0),q+v(ang+1.7,45.0),0.28+fmod(t+i*0.26,1.0),ink(CORAL,a),2.4,0.54)
			beam([p+Vector2(0,52),p+Vector2(-8,83),p+Vector2(3,77),p+Vector2(0,128)],ink(Y,a),2.6,0.92)
			if not (flags&8):
				for i in 2:
					slip(Vector2(71.0+23.0*i,-22.0+33.0*i)*f,37.0*f,0.22*i,ink(CORAL if i else SKY,a),2)
		"community_rhythm_game":
			# Five distinct gifts form a fan. Two ribbons weave around the selection, not a forced pick.
			for i in 5:
				var ang := -PI/2+(i-2.0)*0.47*f
				var p := Vector2(0,43)+v(ang,127)
				slip(p,31.0*f,ang+PI*0.5,ink([CORAL,Y,MINT,C,V][i],a),i)
				spark(p+Vector2(0,-33),8,9,ink(Y,a),t)
			for i in 2:
				var pts := PackedVector2Array()
				for j in 24:
					pts.append(Vector2(-142.0+12*j,35.0+18.0*sin(j*0.43+t*4.0+i*PI)))
				ribbon(pts,ink(ROSE if i else C,a),7.0)
			disc(Vector2(0,35),20.0,ink(Y,a),0.64)
			label(Vector2(0,35),"0",22,ink(INK,a),0.0)
		"cinema_mod":
			# Open a tiny proscenium, then keep its balcony rail as armour.
			var rim := PackedVector2Array([Vector2(-117,-68),Vector2(117,-68),Vector2(117,65),Vector2(-117,65),Vector2(-117,-68)])
			haze(O,135,93,ink(ROSE,a*0.52))
			disc(Vector2(-10,11),30,ink(Y,a*0.78))
			seg(Vector2(-117,19),Vector2(117,19),ink(V,a),2.2)
			for side: float in [-1.0,1.0]:
				for i in 5:
					var x := side*(104.0-i*(21.0-15.0*f))
					seg(Vector2(x,-63),Vector2(x+side*(7.0+i*3.0)*f,58),ink(Color("8b497e").lerp(ROSE,0.23*(i%3)),a),20.0-11.3*f)
				ring(Vector2(side*56,-71),51*f,ink(W,a*0.82),3.3,0,PI)
			beam(rim,ink(Y,a),3.0)
			for i in 6:
				var p := Vector2(-100.0+i*40,62)
				seg(p-Vector2(0,14),p+Vector2(0,11),ink(W,a),2.3)
			plate(Vector2(0,47),39.0*f,ink(SKY,a))
		"no_fail_mod":
			# Interlacing threads catch one heart. The card's actual rescue remains the native cue.
			var q := Vector2(0,-101.0+122.0*smoothstep(0.0,0.5,t)-42.0*sin(k(t,0.5,1.0)*PI))
			for i in 5:
				var points := PackedVector2Array()
				for j in 17:
					var x := j/8.0-1
					points.append(Vector2(139.0*x,-11+i*10.0+(1.0-x*x)*(49.0+17.0*sin(PI*t))))
				beam(points,ink(C,a*(0.89-i*0.13)),2.6)
			for i in 9:
				var x := i/4.0-1
				var p := Vector2(139.0*x,-11+(1.0-x*x)*(49.0+17.0*sin(PI*t)))
				seg(p,p+Vector2(0,40),ink(W,a*0.7),1.46)
			disc(q+Vector2(-11,-9),15,ink(P,a))
			disc(q+Vector2(11,-9),15,ink(P,a))
			poly([q+Vector2(-25,-5),q+Vector2(25,-5),q+Vector2(0,26)],ink(P,a))
			label(q,"1",18,ink(W,a))
			burst(q,k(t,0.47,1.0),SKY,8,78)
		"score_v2_mod":
			# The palm is consumed into a seven-segment counter and a clock rolls forward.
			for i in 5:
				var u := out3(k(t,0.05*i,0.54+0.05*i))
				slip(Vector2(-110.0+55*i,87.0).lerp(Vector2(0,-28),u),31.0*(1-u),-0.4+0.2*i+u,ink(Y,a),i)
			var p := Vector2(0,-31)
			seg(p-Vector2(125,0),p+Vector2(125,0),ink(INK,a*0.86),43.0)
			label(p,"0 1 0 0 0 0 0 0",23,ink(W,a))
			var q := Vector2(0,51)
			ring(q,40.0*f,ink(Y,a),3.5,-0.72,5.32,0.75)
			chevron(q+v(4.6,40),12.0,ink(ROSE,a),0.0)
			seg(q,q+v(-PI/2+TAU*f,28),ink(W,a),4.1)
			label(q+Vector2(63,0),"+1",25,ink(Y,a))
		"disco_prince":
			# A tiny rolling globe catches a travelling rainbow. The healing cross is separate from draw.
			var p := Vector2(-10,25)
			var colors := [RED,CORAL,Y,LIME,C,B,V]
			for i in 7:
				ring(p,106.0-i*5.0,ink(colors[i],a),3.9,PI,PI*f,0.31)
			disc(p,40.0*f,ink(LIME,a*0.65))
			ring(p,42.0*f,ink(ICE,a),3.4)
			for i in 6:
				var theta := TAU*i/6.0-4*t
				diamond(p+v(theta,37.0*f),9.0,ink(colors[i],a),theta+PI*0.25)
			seg(p-Vector2(17,0),p+Vector2(17,0),ink(W,a),9)
			seg(p-Vector2(0,17),p+Vector2(0,17),ink(W,a),9)
			slip(Vector2(103,33-44*f),26*f,0.26,ink(Y,a),1)
		"my_love":
			# Retro record label: the horizontal grooves fold into three protective red bands.
			haze(O,155,88,ink(RED,a*0.69))
			for i in 3:
				var u := out3(k(t,0.074*i,0.65+0.074*i))
				var r := (43.0+i*19.0)*u
				ring(O,r,ink(W,a),2.9,-PI*0.5,TAU*u)
				ring(O,r+5.0,ink(INK,a),3.3,-PI*0.5,TAU*u)
				for s: float in [-1.0,1.0]:
					var q := Vector2(s*(64.0+9*i),-12.0+i*12.0)
					seg(q,q+Vector2(s*59*f,0),ink(W,a),2.85)
			disc(O,27.0,ink(INK,a))
			disc(O,12.0,ink(RED,a))
			disc(O,5.0,ink(W,a))
		"sidetracked_day":
			# One sunset, two horizons, a small artifact seal when the light meets the water.
			haze(O,175,104,ink(Color("eb945f"),a*0.76))
			disc(Vector2(0,-31*f),28,ink(Y,a))
			for side: float in [-1,1]:
				for i in 6:
					var x := 114.0+35.0*cos(i*11.3+t)
					var y := side*(13.0+12*i)
					var p := Vector2(-x,y+7*sin(i+7*t))
					var q := Vector2(x,y-3*cos(i+4*t))
					seg(p,p.lerp(q,out3(k(t,i*0.028,0.75))),ink(SKY.lerp(Y,1.0-i/6.0),a*(0.93-0.11*i)),3.04)
			if flags & 4:
				plate(O,51*f,ink(SKY,a))
				if flags & (1<<18):
					slip(Vector2(59,-127*f),32,0.17,ink(Y,a),1)
				return
			plate(Vector2(-65,0),42*f,ink(SKY,a),-0.25)
			plate(Vector2(65,0),42*out3(k(t,0.19,0.79)),ink(ROSE,a),0.25)
			diamond(O,23.0*f,ink(Y,a),PI*0.25,3.3)
			spark(O,35,56,ink(W,a),0.0)
		"tsukinami":
			# Gold paper rises through a field of sun pillars. The twin ritual marks stay above the horizon.
			for i in 8:
				var p := Vector2(-122+i*35,59)
				var q := p+Vector2(21.0,-148.0-41.0*cos(i*3.4))
				poly([p-Vector2(14,0),p+Vector2(14,0),q],ink(Y,a*(0.12+0.22*absf(sin(i+3*t)))))
				var slip_at := p.lerp(q,fposmod(t+i*0.28,1.0))
				diamond(slip_at,7.7,ink(W,a),t*4.6+i)
			haze(Vector2(0,50),178,24,ink(Y,a))
			for i in 2:
				var p := Vector2(-39.0+i*78.0,48-94.0*f)
				diamond(p,26,ink(W,a),0,2.7)
				chevron(p+Vector2(0,-10),13,ink(Y,a),-PI/2)
			spark(Vector2(0,31.0),119,27,ink(W,a),0)
		"the_unforgiving":
			# Dark green stained glass locks across the turn, two panels at a time.
			var emerald := Color("32d196")
			halo(O,174,ink(emerald,a*0.68))
			for side: float in [-1.0,1.0]:
				for i in 4:
					var u := out3(k(t,0.04*i,0.5+0.05*i))
					var q := Vector2(side*(151.0-120.0*u+24*i),-43.0+25*i)
					var y := Vector2(side*27,62.0-i*5)
					var x := Vector2(side*22,-11)
					poly([q-y,q+x,q+y,q-x],ink(INK.lerp(emerald,i*0.17),a*0.91))
					beam([q-y,q+x,q+y,q-x,q-y],ink(emerald,a),2.4)
			plate(O,83.0*f,ink(CORAL,a))
			for i in 2:
				seg(Vector2(-11+22*i,-32),Vector2(-11+22*i,31),ink(RED,a),10,0.86)
			var thorn := Vector2(-120,98)
			seg(thorn,thorn.lerp(-thorn,f),ink(Y,a),2.3,0.77)
