extends "res://Pippi/scenes/creature_visuals/performer/desk.gd"

func moon(p:Vector2,r:float):
	ball(p,r,Color("f3eadc"),1.45,Color("9183ac"))
	for i in 15:
		var w:=i*2.26
		var z:=p+Vector2.from_angle(w)*r*(.33+.41*sin(i*3.24))
		ball(z,r*(.05+.08*absf(sin(w))),Color("c1b6cd"),.68,PAPER)
	arc(p,r*.91,3.0,5.3,PALE,2.1)

# Clockwise from Hidden. These orbiting badges do not restrict the card pool.
const BADGES=[
	preload("res://Pippi/images/ui/challenge/selection-mod-hidden.png"),
	preload("res://Pippi/images/ui/hard_rock.png"),
	preload("res://Pippi/images/ui/challenge/selection-mod-doubletime.png"),
	preload("res://Pippi/images/ui/challenge/selection-mod-flashlight.png"),
	preload("res://Pippi/images/ui/challenge/selection-mod-perfect.png")]
const LIGHTS=[Color("ffcd54"),Color("ff4985"),Color("b484ff"),Color("d0e5ff"),Color("ff963f")]
func mod_icons(layer:int):
	if layer==1:return
	var rise:=smoothstep(11,31,t)*(1.0-smoothstep(64,83,t))
	if layer==0:
		var ground:=v(0,-10)
		xf(ground,0,v(1,.218)*s)
		bloom(v(0,0),92,MAUVE,.8)
		for i in 7:
			var phase:=age*(2.3 if i%2 else -1.3)+i*TAU/7
			var r:=74+12*sin(i*2.3)
			arc(v(0,0),r,phase,phase+.71,ICE if i%2 else MAUVE,2.8)
		xf()
		for i in 17:
			var z:=fposmod(i*.371+age*.84,1)
			var p:=ground+v(sin(i*3.9+age*1.3)*(63+16*z),-140*z)
			glint(p,sin(PI*z)*s*3.6,LIGHTS[i%LIGHTS.size()])
	var spin:=age*3.56+.87*smoothstep(-12,7,dt)
	for i in BADGES.size():
		var angle:=i*TAU/BADGES.size()+spin
		var depth:=sin(angle)
		if (layer==0)!=(depth<0):continue
		var scale_icon:=s*(.88+.23*depth)
		var loc:=hip+v(106*cos(angle),-37+78*depth+12*cos(angle))
		loc=loc.lerp(hip+v(22,-19),1-rise)
		var size:=44.0*scale_icon
		var c:Color=LIGHTS[i]
		bloom(loc,size*.91,c,.74*s)
		xf(loc,-.17*cos(angle),v(.49+.51*absf(depth),1))
		a.draw_texture_rect(BADGES[i],Rect2(v(-size,-size)*.5,v(size,size)),false,Color(1,1,1,s))
		xf()
		glint(loc+v(-.36,-.44)*size,scale_icon*(3+6*maxf(0,sin(angle*2.0+age*8))),c)

func crown(layer:int):
	if layer!=2:return
	var from:=h+v(-6,-56).rotated(head)
	var grab:=smoothstep(-20,-7,dt)
	var pass_to:=smoothstep(-6,19,dt)
	var point:Vector2=from.lerp(f+v(5,-15),grab).lerp(v(198,-166),pass_to)
	point-=v(0,55*sin(pass_to*PI)+21*sin(grab*PI))
	for i in 3:
		var r:=maxf(pass_to-.13*i,0)
		glint(from.lerp(point,.71+.09*i)+v(10*i,30+sin(i+age*11)*5),s*7*r,SUN)
	at(point,.11-.22*grab+pass_to*.38,s*(1.0-.42*pass_to))
	poly([v(-22,-15),v(-10,-5),v(-1,-23),v(10,-5),v(22,-15),v(17,9),v(-17,9)],SUN,2)
	panel(-19,4,38,8,HONEY,1.7,1)
	for p in [v(-22,-15),v(-1,-23),v(22,-15)]:ball(p,3.4,PALE,1.2)
	star(v(0,1),7,PINK)
	xf()

func baseball(layer:int):
	var snap:=smoothstep(-10,1,dt)
	var from:=n
	var angle:=lerpf(-1.92,.14,snap)+extra*.3
	if layer==1:
		at(from,angle,s)
		poly([v(-15,-4),v(19,-3),v(77,-8),v(94,-8),v(100,-5),v(100,5),v(94,8),v(77,8),v(19,3),v(-15,4)],Color("d39351"),1.8)
		line(v(19,-2),v(94,-5),Color("ffe8b3"),2.1)
		for j in 6:line(v(-10+4*j,-3),v(-8+4*j,3),TAN,2.3)
		line(v(-15,-6),v(-15,6),INK,3.9)
		xf()
	if layer==2:
		at(h+v(0,-38).rotated(head),head,s)
		var dome:=PackedVector2Array()
		for i in 27:dome.append(v(0,2)+Vector2.from_angle(PI+PI*i/26)*v(39,31))
		poly(dome,Color("272f4e"),1.8)
		arc(v(-1,5),31,3.66,4.65,Color("72749c"),3)
		poly([v(-17,2),v(8,-4),v(45,-1),v(55,4),v(41,9),v(13,5)],DARK,2)
		star(v(17,-13),9,PALE,5,-PI*.5)
		panel(-32,0,13,23,DARK,1.4,6)
		xf()
		var x:=clampf(-dt/18.0,0,1)
		var b:=clampf(dt/17.0,0,1)
		var p:=v(131+97*(x+b),-146-36*x-83*b)
		if b>0:line(p-v(46,-28),p,fade(SUN,.65*s),5)
		at(p,age*11,s*(1.0-b*.88))
		ball(v(0,0),10,PALE,1.5)
		for i in [-1,1]:arc(v(11*i,0),7.5,PI*(.68 if i>0 else -.32),PI*(1.32 if i>0 else .32),RED,1.5)
		xf()
		glint(p,20*maxf(0,1-absf(dt)/7),SUN)

func umbrella(layer:int):
	var lift:=smoothstep(-20,-6,dt)
	var peak:=n+v(-21,-149+31*(1-lift))
	var top:=peak+v(0,17)
	var width:=8+91*lift
	if layer==0:
		for i in 34:
			var x:=fposmod(53*i,275)-104
			var floor_y:=top.y+20 if absf(x-top.x)<width and lift>.33 else -25.0
			var y:=lerpf(-292.0,floor_y,fposmod(age*2.6+.261*i,1))
			line(v(x,y),v(x+2.5,y+11),fade(ICE,.64*s),1.36)
		for i in [-1,1]:
			var z:=fposmod(age*3,1)
			ball(top+v(i*(width+10*z),43+30*z*z),2.4*lift*s,AQUA)
		line(n+v(-4,-25),top,INK,4.3)
		line(n+v(-4,-25),top,ICE,1.7)
	if layer==1:
		line(n+v(-4,-27),n+v(0,5),INK,5)
		arc(n+v(7,4),7,0,PI,RED,4.7)
	if layer==2:
		xf(top,-.055,v(s,s))
		line(v(0,-7),v(0,4),INK,3.1)
		var rim:=43+38*(1-lift)
		for j in 5:
			var pts:=PackedVector2Array()
			var x:float=-width+2*width*j/5
			var y:float=-width+2*width*(j+1)/5
			for i in 11:
				var q:=lerpf(x,y,i/10.0)
				pts.append(v(q,rim*(1.0-sqrt(maxf(0,1.0-pow(q/width,2))))))
			for i in 11:
				var w:=i/10.0
				pts.append(v(lerpf(y,x,w),rim+2-6*sin(w*PI)))
			poly(pts,[Color("3056ab"),BLUE,Color("94eafa"),BLUE,Color("3056ab")][j],1.3)
		for i in range(1,5):
			var q:float=-width+2*width*i/5
			line(v(0,1),v(q,rim+1),fade(PALE,.56),1.4)
		xf()

const PARTS=preload("res://Pippi/images/vfx/performance/fragments.png")
const CLOCK=Rect2(.0,.0,.50,.499)
const FEATHER=Rect2(.505,.0,.494,.49)
const ICE_SHARD=Rect2(.0,.508,.485,.49)
const SMOKE=Rect2(.501,.508,.498,.49)

func part(uv:Rect2,loc:Vector2,size:Vector2,rotation:float,pivot:Vector2,alpha:float,tint:=Color.WHITE):
	if alpha<.012 or absf(size.x)<.5 or absf(size.y)<.5:return
	at(loc,rotation)
	var src:=uv
	src.position*=PARTS.get_size()
	src.size*=PARTS.get_size()
	a.draw_texture_rect_region(PARTS,Rect2(-size*pivot,size),src,Color(tint,alpha),false,true)
	xf()

func frost(layer:int):
	if layer!=0:return
	var clock:=v(137,-184)
	var freeze:=smoothstep(-8,8,dt)
	var crack:=smoothstep(4,13,dt)
	var fall:=smoothstep(12,32,dt)
	var intact:=s*(1-smoothstep(12,17,dt))
	var cold:=Color("96ecff")
	var stop:=minf(-6,dt)
	var scale_clock:=s*(1-.13*fall)
	bloom(clock,102*s,BLUE,s*(.55+.45*freeze))
	part(CLOCK,clock,v(132,132)*scale_clock,0,v(.507,.5),intact)
	if intact>.02:
		at(clock,0,scale_clock)
		var seconds:=Vector2.from_angle((stop+6)*.23-1.54)
		var hours:=Vector2.from_angle((stop+6)*.042+.73)
		line(-seconds*8,seconds*35,fade(SUN,intact),2.65)
		line(-hours*4,hours*26,fade(PALE,intact),3.5)
		ball(Vector2.ZERO,3.8,fade(SUN,intact))
		xf()
	# Ice grows from the near contact edge. Branches advance to different
	# endpoints before breaking into separately spinning falling prisms.
	for j in 3:
		var delta:=smoothstep(-1+j*2,8+j*2,dt)
		var q:=clock+v(-35+36*j,76+7*absf(j-1))
		card(q,PALETTE[j],.21*(j-1),s*.91)
		part(ICE_SHARD,q,v(56,53)*delta,.31-.39*j,v(.5,.5),delta*intact*.94)
	for i in 12:
		var axis:=Vector2.from_angle(i*PI/6)
		var tip:=clock+axis*49
		var fr:=smoothstep(-9+axis.x*5,5+axis.x*5,dt)
		if fr<.01:continue
		var energy:=fr*intact
		var tail:=clock.lerp(tip,fr)
		if intact>.01:
			var k:=Vector2(-axis.y,axis.x)
			var p1:=clock.lerp(tail,.35)+k*(4.6+1.65*sin(i*3))
			var p2:=clock.lerp(tail,.60)-k*2.8
			var line0:=PackedVector2Array([clock,p1,p2,tail])
			strip(line0,fade(BLUE,.39*energy),5.5)
			strip(line0,fade(ICE,energy),1.5)
			line(p2,p2+(axis*11-k*7)*crack,fade(PALE,energy),1.2)
		var travel:=clampf((dt-12-i%3)*.051,0,1)
		var force:=.65+fmod(i*1.71,.77)
		var offset:=axis*travel*58*force+v(0,travel*(travel*117-42))
		var length:=fr*force*49*(1.0-.45*travel)
		var turn:=axis.angle()+PI/4+travel*(i%5-2)*2.3
		part(ICE_SHARD,clock+axis*29+offset,v(.74,1)*length,turn,v(.36,.67),s*fr*(1-travel*travel))
		glint(tail+offset,3.6*s*fr*(1-travel),ICE)
		if travel>0:
			part(ICE_SHARD,tip+offset.rotated(.32)*1.38,v(19,13),-turn,v(.5,.5),s*(1-travel))
	for j in 4:
		var phase:=fposmod(age*1.22+j*.25,1)
		Art.stamp(a,&"Steam",clock+v(-59+j*39,-11-phase*60),v(36,59),.1*j-.2,.48*freeze*s*sin(PI*phase))
	var impact:=smoothstep(9,13,dt)*(1-smoothstep(13,21,dt))
	glint(clock,impact*34,cold)

func lunar(layer:int):
	if layer!=0:return
	var lift:=smoothstep(-16,-1,dt)
	var hub:=v(132,-115-80*lift)
	for i in 3:
		xf(v(81,-42+i*6),0,v(1,.16))
		ring(v(0,0),62+i*25+5*wave,fade(MAUVE,s*.74),2.1)
		xf()
	for i in 17:
		var angle:=i*2.44+age*.19
		glint(hub+Vector2.from_angle(angle)*(60+13*sin(7*i)),(1.7+.8*sin(age*7+i))*s,PALE)
	moon(hub,32*s)
	var phase:=progress*2.1+age*.77
	for i in 2:
		var pos:=hub+v(cos(phase+i*PI)*69,sin(phase+i*PI)*44)
		ball(pos,(10+5*i)*s,MAUVE if i==0 else AQUA,1.3)
		xf(pos,-.32,v(s,.25*s))
		ring(v(0,0),16+9*i,PALE,2.6)
		xf()
		if i==maxi(beat,0)%2:
			line(pos,pos+v((1-hit)*48,-22*(1-hit)),fade(SUN,hit),2.8)

const Galaxy=preload("res://Pippi/scenes/creature_visuals/performer/gravity.gd")
var galaxy:=Galaxy.new()

func collapse(layer:int):
	galaxy.draw(self,layer)

func chimera(layer:int):
	if layer!=0:return
	var root:=h+v(-5,24)
	var awake:=smoothstep(10,24,t)*(1-smoothstep(65,82,t))
	var pulse:=smoothstep(-4,3,dt)*(1-smoothstep(3,14,dt))
	var dark:=Color("130d31")
	# Clavicle, wing elbow, wrist and a fan of independently delayed
	# primary feathers on each side. The downstroke travels outwards.
	for j in 8:
		var theta:=j*2.41+age*(.72+j*.031)
		var pos:=root+v(78*cos(theta),43*sin(theta)-12)
		part(SMOKE,pos,v(145,132)*awake,theta*.7,v(.5,.5),s*.72,Color("9068ab"))
	for sign_x:float in [-1.0,1.0]:
		var stretch:=smoothstep(-13,1,dt)*(1.0-smoothstep(18,36,dt))
		var upper:=root+v(18*sign_x,0)
		var outer:=upper+v(sign_x*(17+32*stretch),-12-18*stretch-16*pulse)
		var wrist:=outer+v(sign_x*(9+34*stretch),12-26*stretch+8*sin(age*9))
		var mirror:=1.0 if sign_x>0 else -1.0
		bloom(wrist,82*awake,dark,s*.88)
		for j in 9:
			var long:=j/8.0
			var delay:=3.4*long
			var flap:=smoothstep(-11+delay,2+delay,dt)*(1-smoothstep(17+delay,33+delay,dt))
			var ripple:=sin(age*11.6-3.9*long)*.115
			var opening:=lerpf(1.25,-.85+long*1.97,flap)
			var pitch:=opening+ripple+.34*smoothstep(2+delay,9+delay,dt)*(1-smoothstep(9,16,dt))
			var joint:=wrist.lerp(outer,long*.71)
			var span:float=(52+20*(1-long)+11*sin(PI*long))*flap
			# Pivot at the quill. The left hand copy is mirrored only in
			# its local basis, so the propagation delay stays symmetrical.
			var shade:=Color("9995eb").lerp(Color("ffbdff"),flap*(1-long*.6))
			if span>1:
				var axis:=Vector2.from_angle(pitch+.78)
				a.draw_set_transform_matrix(Transform2D(axis*v(mirror,1),v(-axis.y*mirror,axis.x),joint))
				var size:=v(span,span)
				var src:=Rect2(FEATHER.position*PARTS.get_size(),FEATHER.size*PARTS.get_size())
				a.draw_texture_rect_region(PARTS,Rect2(-size*v(.069,.931),size),src,Color(shade,s*flap))
				xf()
		var body:=outer.lerp(wrist,.45)
		part(SMOKE,body,v(91,81)*stretch,-sign_x*.43,v(.5,.5),s*.84)
		for j in 3:
			var blink:=smoothstep(12+6*j,18+6*j,t)*(1-smoothstep(59+4*j,66+4*j,t))
			if blink<.008:continue
			var p:=root+v(sign_x*(57+j*7+23*stretch),-40+28*j+sin(j+age*6)*4-5*pulse)
			var c:Color=[MAUVE,PINK,AQUA][j]
			bloom(p,31*blink,dark,s)
			bloom(p,18*blink,c,blink*.63)
			xf(p,-.31*sign_x,v(1,blink))
			poly([v(-16,0),v(-5,-5),v(6,-4),v(16,0),v(4,5),v(-4,5)],PALE,1.09,c)
			poly([v(-3,0),v(0,-5),v(3,0),v(0,5)],c)
			xf()
		for j in 7:
			var drift:=clampf((dt-j*2.6)/29.0,0,1)
			var q:=root+v(sign_x*(68+j*12+drift*55),-40-j*7+160*drift*drift)
			var r:=26+9*sin(j)
			part(FEATHER,q,v(r,r),sign_x*(drift*4.1+j),v(.5,.5),sin(drift*PI)*s)

func showpiece(layer:int):
	match id:
		&"mod_form":mod_icons(layer)
		&"host_rotate":crown(layer)
		&"cycle_hit":baseball(layer)
		&"tear_rain":umbrella(layer)
		&"everything_will_freeze":frost(layer)
		&"a_fool_moon_night":lunar(layer)
		&"galaxy_collapse":collapse(layer)
		&"sound_chimera":chimera(layer)
