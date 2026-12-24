extends "res://Pippi/scenes/creature_visuals/performer/prop_ink.gd"
# Screen, keyboard and raised objects occupy distinct planes.
func desktop(layer:int):
	var monitor:=v(144,-188)
	var rise:=smoothstep(-17,7,dt)
	var tip:=v(0,0)
	if id==&"box_select":
		if layer==0:
			at(v(95,-169),0,s)
			for i in 6:
				var p:=v(37+(i%3)*34,-29+49*floorf(i/3.0))
				ball(p,12.5,DARK,1.9,PALETTE[i%5])
				digits(p,i+1,PALE,1.24)
			var start:=v(13,-52)
			var end:=v(13+116*rise,-52+97*rise)
			box(13,-52,116*rise,97*rise,fade(AQUA,.21),1.45,AQUA)
			for pt in [start,v(end.x,start.y),v(start.x,end.y),end]:box(pt.x-3,pt.y-3,6,6,PALE)
			poly([end,end+v(6,18),end+v(9,11),end+v(17,10)],PALE,1.6)
			xf()
			line(f+v(11,0),v(95,-169)+end*s,fade(AQUA,.7*s),1.3)
		return
	if id==&"song_select":
		if layer==0:
			for i in range(5):
				var y:=float(i)-2+(1.0-rise)*1.15
				var p:=v(149+8*y*y-14*rise*float(i in [1,2]),-173+26*y)
				var active:=i in [1,2] and rise>.45
				at(p,-.05*y,s)
				panel(-47,-11,94,23,PALETTE[i] if active else DARK,1.2,5,PALETTE[i])
				ball(v(-34,0),8,INK,1,PAPER)
				ball(v(-34,0),3,PALETTE[i])
				line(v(-19,-3),v(17+i*5,-3),INK if active else PAPER,2.4)
				for j in range(2+i):star(v(-17+j*7,4),3,SUN if not active else DARK,5)
				xf()
			for i in 2:
				var pull:=smoothstep(.12+i*.26,.67+i*.29,rise)
				card(v(117,-197+25*i).lerp(f+v(12+20*i,-6),pull),PALETTE[i],-.17+i*.46,s*pull)
		return
	if layer==0:
		at(monitor,0,s)
		panel(-21,42,49,6,INK,1)
		box(-6,25,13,18,DARK,2)
		panel(-59,-38,118,74,DARK,2.1,6)
		box(-54,-33,108,61,Color("15203b"),1.4,MAUVE)
		box(-53,-32,106,6,Color("514671"))
		for i in 3:ball(v(-49+i*5,-29),1.3,PALETTE[i])
		line(v(42,32),v(48,32),MINT,1.2)
		if id==&"song_select":
			var scroll:=fposmod(age*115,17.0)*(1.0-rise)
			for i in 3:
				var y:float=-18+i*17+scroll*.38
				var c:Color=PALETTE[(i+1)%5]
				var pick:=i>=1 and rise>.48
				panel(-38-9*int(pick),y-6,82,14,DARK if not pick else c,1.1,2,c)
				box(-35-9*int(pick),y-4,8,9,c if not pick else INK)
				line(v(-21,y-2),v(17+i*6,y-2),PALE,1.45)
				line(v(-21,y+2),v(-8+7*i,y+2),PAPER,1)
		else:
			if id==&"map_editor" or id==&"box_select":
				for i in range(-4,5):line(v(i*11,-26),v(i*11,25),Color("2a3957"),.72)
				for i in range(-2,3):line(v(-53,i*10),v(53,i*10),Color("2a3957"),.72)
			if id==&"map_editor":
				var e:=v(-9+25*rise,-10-31*sin(rise*PI))
				var path:=PackedVector2Array()
				for i in 23:path.append(v(-40,12).bezier_interpolate(v(-28,4),e,v(36,-7),i/22.0))
				strip(path,PALE,9)
				strip(path,MAUVE,6)
				strip([path[0],e,path[-1]],fade(AQUA,.74),1)
				box(e.x-2,e.y-2,4,4,PINK)
				cap(path[0],PINK)
				cap(path[-1],MINT)
				tip=path[12]
				if extra>.05:
					strip([v(25,12),v(32,19),v(43,6)],fade(MINT,extra),3)
			elif id==&"box_select":
				for i in 4:cap([v(-31,-11),v(-13,6),v(13,-10),v(34,9)][i],PALETTE[i])
				tip=v(-43+89*rise,-21+42*rise)
				box(-43,-21,89*rise,42*rise,fade(AQUA,.24),1.25,ICE)
				for pt in [v(-43,-21),v(tip.x,-21),v(-43,tip.y),tip]:box(pt.x-1.6,pt.y-1.6,3.2,3.2,PALE)
			else:
				var points:=[v(-36,7),v(-13,-13),v(10,2),v(36,-12)]
				strip(points,MAUVE,2)
				for i in 4:
					cap(points[i],PINK if i<2 else AQUA)
					digits(points[i],i+1,INK,.55)
				var x:=38-78*rise
				line(v(-47,20),v(46,20),PAPER,2)
				line(v(-47,20),v(x,20),PINK,3)
				ball(v(x,20),3.9,PALE)
				for i in 2:
					var p:=v(-36+8*i,-17)
					poly([p+v(-7,0),p+v(0,-4),p+v(0,4)],SUN)
				tip=v(x,20)
			poly([tip,tip+v(3,10),tip+v(5,6),tip+v(10,5)],PALE,.8)
		xf()
		if id in [&"replay",&"song_select"] and rise>.2:
			for i in (1 if id==&"replay" else 2):
				var z:=smoothstep(.2+.28*i,.89+.1*i,rise)
				var pos:=monitor.lerp(f+v(23,-7)+v(-8+i*17,-i*7),z)-v(0,33*sin(PI*z))
				card(pos,PALETTE[i],.26-.42*i,s*z*(1.0-.61*extra))
	if layer==1:
		at(v(82,-130),0,s)
		poly([v(-75,3),v(-61,-10),v(101,-10),v(83,4),v(83,10),v(-75,10)],DARK,2)
		line(v(-74,4),v(83,4),MAUVE,1.3)
		for i in 9:
			for j in 2:
				box(-30+i*7-j*2,-6+4*j,5.3,2.8,AQUA if (i+j+int(age*15))%9==0 else PAPER)
		xf()
		if id!=&"box_select":ball(n+v(5,3),7,DARK,1.4)

func shredder(layer:int):
	var slot:=v(88,-153)
	if layer!=0:return
	card(v(76,-213).lerp(slot+v(0,13),k),PINK,.42*(k-1),1.31*s)
	at(slot,0,s)
	panel(-29,-4,58,37,DARK,2,5)
	box(-23,-2,46,4,INK)
	line(v(-21,5),v(21,5),AQUA,2.5)
	for j in range(-1,2):
		line(v(j*10-3,13),v(j*10+3,21),RED,2.1)
		line(v(j*10+3,13),v(j*10-3,21),RED,2.1)
	for i in 8:
		var r:=smoothstep(.15+.07*i,.76+.03*i,k)
		var start:=v(-20+i*5.4,29)
		var stop:=start+v(sin(i*6.7+age*7)*7, r*(20+float((3*i)%11)))
		line(start,stop,PINK if i%2==0 else PAPER,3.4)
	xf()
	for i in (3 if plus and light else 2):
		var d:=smoothstep(-5+i*4,11+i*4,dt)
		card(slot+v(8+39*d,-8-47*d+i*19),AQUA if i%2==0 else SUN,.6*d,s*d)

# Share the exact arc of the leading counter with the gaze controller.
const COST_SLOTS:=[3,2,0,1]
const COST_ARCS:=[-47.0,47.0,-12.0,12.0]

func cost_marker(j:int,origin:Vector2)->Vector2:
	var swap:=smoothstep(-16,0,dt)
	var fan:=smoothstep(-26,-16,dt)
	var scatter:=smoothstep(12,33,dt)
	var x:=lerpf(j,COST_SLOTS[j],swap)-1.5
	var arc:float=COST_ARCS[j]*sin(PI*swap)
	var to:=v(124+34*x,-154+arc-7*absf(x))
	return origin.lerp(to,fan)+v(x*10*scatter,-43*scatter*(1.4+.3*j))

func shuffle(layer:int):
	if layer!=1:return
	# Deal four counters, exchange their slots, then lift them away.
	var swap:=smoothstep(-16,0,dt)
	var fan:=smoothstep(-26,-16,dt)
	var scatter:=smoothstep(12,33,dt)
	for j in 4:
		var point:=cost_marker(j,center)
		var size:=s*(.4+.6*fan)*(1.0-.38*scatter)
		var rot:float=.13*(lerpf(j,COST_SLOTS[j],swap)-1.5)+.009*COST_ARCS[j]*sin(PI*swap)
		var color:Color=PALETTE[j]
		bloom(point,25*size,color,.58*hit)
		at(point,rot,size)
		panel(-14,-19,28,38,DARK,1.75,4,color)
		panel(-11.5,-16,23,32,color.darkened(.58),.8,3,color)
		ball(v(0,0),10.4,color,1.45)
		digits(v(0,0),j,INK,1.25)
		line(v(-8,-13),v(-3,-13),PALE,1.1)
		xf()

func pages(layer:int):
	if layer!=1:return
	var closed:=smoothstep(0,16,dt)
	var book:=center+v(1,3)
	if id==&"add_to_collection":
		at(book,0,s)
		panel(-31,-19,62,40,HONEY)
		panel(-30,-23,25,8,SUN)
		xf()
		for i in 3:
			var put:=smoothstep(-18+6*i,4+5*i,dt)
			card(book+v((i-1)*11+40*(1-put),-56+50*put),PALETTE[i],.6*(1-put),s*put+(.8*s)*(1-put))
		at(book,0,s)
		panel(-32,-7-9*closed,64,27+9*closed,SUN)
		star(v(0,5),9,RED,5,-PI*.5)
		xf()
	else:
		at(book,0,s)
		for side in [-1,1]:
			poly([v(0,-14),v(side*33,-21),v(side*31,16),v(0,23)],PINK if id==&"bookmark" else BLUE,2)
			poly([v(0,-16),v(side*30,-23),v(side*28,11),v(0,19)],PALE,1.2)
			for j in 4:
				line(v(side*4,-11+6*j),v(side*24,-16+6*j),MAUVE if j%2 else DARK,1.3)
		if id==&"bookmark":
			var l:=44*k
			poly([v(9,-60+l),v(17,-62+l),v(17,-24+l),v(13,-28+l),v(9,-22+l)],RED,1.3)
		else:
			var j:=int(t/7)%4
			line(v(-23,-16+j*6),v(-3,-11+j*6),AQUA,2.7)
			ball(v(14+9*wave,-15+j*6),2.4,PINK)
		xf()

func sleeve(layer:int):
	if layer!=1:return
	record(f+v(-6,11),19*s,age*5,MAUVE)
	at(n+v(22,-2),-.08,s)
	panel(-24,-22,48,45,PALE)
	box(-18,-16,36,32,Color("eef0fc"),1.1,PAPER)
	ring(v(0,0),6,PAPER)
	xf()

func dj(layer:int):
	if layer==1:
		at(hip+v(28,3),0,s)
		panel(-65,-12,137,38,DARK,2,4)
		box(-62,15,131,9,INK)
		for j in 10:box(-58+12*j,18,7,3,PALETTE[(j+int(4*age))%5])
		for side in [-1,1]:
			var p:=v(35*side,0)
			record(p,22,5*age if side>0 else 2.1*sin(age*22),PINK if side<0 else AQUA)
		for j in 3:
			var x:float=-7+7*j
			line(v(x,-10),v(x,12),INK,3.4)
			box(x-2,-2+5*sin(j+age*13),5,4.6,PALETTE[j])
		xf()
	if layer==2:
		var ear:=h+v(-20,-19).rotated(head)
		at(ear,head,s)
		arc(v(23,-4),29,PI,1.95*PI,DARK,4.5)
		panel(-7,-12,16,27,DARK,1.6,5)
		box(-5,-4,6,13,AQUA)
		xf()

const MONITOR=preload("res://Pippi/images/vfx/performance/monitor.png")
static var petals:=PackedVector2Array()
static var tones:=PackedColorArray()

func automatic_disc(layer:int):
	if layer!=0:return
	var p:=v(151,-164+(1-s)*31)
	var charge:=smoothstep(14,26,t)*(1-smoothstep(69,76,t))
	var phase:=maxf(t-14.0,0.0)
	var angle:float=(minf(phase,23)*minf(phase,23)*.0039+maxf(0,phase-23)*.179)
	var size:=.165*s
	bloom(p,110*s,Color("702856"),s*.53)
	at(p,0,size)
	a.draw_texture_rect(MONITOR,Rect2(-596,-545,1254,1254),false,Color(1,1,1,s))
	xf()
	if charge<.005:return
	var r:=40.5*s*charge
	# The screen has its own projected coordinate frame. The motor ramps up
	# over 23 ticks, then the orbiting indicator runs at a different speed.
	if petals.is_empty():
		for j in range(33):
			var x:=j/32.0
			petals.append(Vector2.from_angle(-1.80*x)*x*.89)
			tones.append(Color("23fff8").lerp(Color("0085fc"),x*x*x))
		for j in range(1,13):
			petals.append(Vector2.from_angle(-1.80+PI/4*j/12.0)*.89)
			tones.append(Color("0085fc"))
		for j in range(31,0,-1):
			var x:=j/32.0
			petals.append(Vector2.from_angle(-1.80*x+PI/4)*x*.89)
			tones.append(Color("23fff8").lerp(Color("0085fc"),x*x*x))
	var screen:=Transform2D(.026,v(0,0)).scaled(v(.955,1)*r)
	screen.origin=p
	var rotor:=screen*Transform2D(angle,v(0,0))
	bloom(p,r*1.39,Color("0d8ef4"),.41*charge)
	for i in 4:
		a.draw_set_transform_matrix(rotor)
		a.draw_polygon(petals,tones)
		rotor=rotor*Transform2D(PI*.5,v(0,0))
	xf()
	var light:=Vector2.from_angle(1.74*angle)
	xf(p,.026,v(.955,1))
	ring(Vector2.ZERO,r,Color("126cb88a"),4.6)
	ring(Vector2.ZERO,r,Color("70fdff"),1.6)
	arc(Vector2.ZERO,r,light.angle()-.7,light.angle(),PALE,2.4)
	glint(light*r,4.8,ICE)
	xf()
	bloom(p+v(0,86*s),44*s,AQUA,.24*charge*(.86+.14*sin(angle*2)))

func desk(layer:int):
	match id:
		&"box_select",&"replay",&"map_editor",&"song_select":desktop(layer)
		&"delete_beatmap":shredder(layer)
		&"pp_rework":shuffle(layer)
		&"sight_read",&"bookmark",&"add_to_collection":pages(layer)
		&"no_title":sleeve(layer)
		&"true_dj_mag":dj(layer)
		&"spun_out_mod":automatic_disc(layer)
