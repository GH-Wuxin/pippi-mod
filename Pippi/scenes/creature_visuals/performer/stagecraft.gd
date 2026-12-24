extends "res://Pippi/scenes/creature_visuals/performer/scenes.gd"

# The two atlases contain separate moving components. All pivots, projection,
# paths and contact timing stay local to the performer. No gameplay RNG.
const JEWELS=preload("res://Pippi/images/vfx/performance/ornaments.png")
const LANTERNS=preload("res://Pippi/images/vfx/performance/lightpieces.png")
const HARDWARE=preload("res://Pippi/images/vfx/performance/mechanisms.png")
const RUBY=0
const PLUME=1
const SAPPHIRE=2
const CRESCENT=3
const CUP=4
const CONE=5
const GEAR=6
const PRISM=7
const SURF=Color("25cfcc")
const INK_BLUE=Color("222445")
const IVORY=Color("fff8e2")
const BERRY=Color("e84886")
const LILAC=Color("a577ed")
const NIGHT=Color("161426")
const MOSS=Color("77e6ab")
const MIRRORS=0
const LAMP=1
const BEZEL=2
const ARCH=3
# Source rects exclude neighbouring outlines and account for hand-drawn centres.
const IRIS_CELLS:=[Rect2(51,26,530,530),Rect2(679,20,520,582),Rect2(9,616,606,616),Rect2(711,605,458,620)]
const OFFSET=Vector2(.5,.5)

# Cards here are miniature illustrations on Pippi's stage, not UI controls.
# Show the source and destination in separate beats, including on fast play.
func ticket(p:Vector2,hue:Color,tilt:float,fac:float,face:int,flip:=1.0):
	if fac<.028:return
	xf(p,tilt,v(maxf(.08,absf(flip)),1.0)*fac)
	panel(-15,-20,30,41,NIGHT,1.7,3,hue)
	panel(-12,-17,24,26,hue.darkened(.48),.72,2,fade(IVORY,.67))
	if flip<0:
		star(v(0,-3),9,hue,4,.0)
	elif face==1:
		strip([v(-7,2),v(-6,-6),v(0,-10),v(6,-6),v(7,2)],IVORY,1.54)
		poly([v(-6,-5),v(-1,-1),v(6,-5),v(0,5)],hue)
	elif face==2:
		poly([v(-7,-11),v(7,-11),v(6,-1),v(0,4),v(-6,-1)],hue,1.1,PALE)
		line(v(0,-10),v(0,3),IVORY,1.27)
	elif face==3:
		strip([v(-7,2),v(0,-9),v(7,2)],IVORY,2.0)
		star(v(0,-4),6,hue,4,.0)
	else:
		ring(v(0,-4),7.3,hue,2.24)
		ball(v(0,-4),2.3,IVORY)
	line(v(-9,13),v(9,13),PALE,1.1)
	line(v(-9,16),v(3,16),hue,1.1)
	xf()

func glow_part(part:int,loc:Vector2,bounds:Vector2,rotation:float,opacity:float,tint:=Color.WHITE):
	if opacity<.009 or minf(bounds.x,bounds.y)<.36:return
	xf(loc,rotation)
	a.draw_texture_rect_region(LANTERNS,Rect2(-bounds*.5,bounds),IRIS_CELLS[part],Color(tint,opacity),false,true)
	xf()

func sprite_piece(which:int,p:Vector2,extent:Vector2,rot:=0.0,opacity:=1.0,pivot:=OFFSET,color:=Color.WHITE):
	if opacity<.012 or minf(absf(extent.x),absf(extent.y))<.28:return
	var tex:Texture2D=JEWELS if which<4 else HARDWARE
	var half:=tex.get_size()*.5
	var src:=Rect2(v(which%2,(which>>1)%2)*half,half)
	xf(p,rot)
	a.draw_texture_rect_region(tex,Rect2(-extent*pivot,extent),src,Color(color,opacity),false,true)
	xf()

func jewel(which:int,p:Vector2,size:float,theta:=0.0,opacity:=1.0):
	sprite_piece(which,p,Vector2.ONE*size,theta,opacity)

func band(x:float,lo:float,rise:float,fall:float,end:float)->float:
	return smoothstep(lo,rise,x)*(1.0-smoothstep(fall,end,x))

func curve3(start:Vector2,bow:Vector2,finish:Vector2,q:float)->Vector2:
	return start.lerp(bow,q).lerp(bow.lerp(finish,q),q)

func cord(start:Vector2,bow:Vector2,finish:Vector2,c:Color,width:=1.3,begin:=0.0,end:=1.0):
	if c.a<.01 or end-begin<.005:return
	var pts:=PackedVector2Array()
	for j in 18:pts.append(curve3(start,bow,finish,lerpf(begin,end,j/17.0)))
	strip(pts,c,width)

func glow_line(p:Vector2,q:Vector2,tint:Color,r:=1.4):
	if tint.a<.008:return
	line(p,q,fade(tint,.15),r*5.3)
	line(p,q,fade(tint,.41),r*2.6)
	line(p,q,tint.lightened(.28),r)

# Perspective on an orbital arc, with independent depth passes.
func orbit_pt(p:Vector2,r:Vector2,theta:float,tilt:float)->Vector2:
	return p+v(cos(theta)*r.x,sin(theta)*r.y).rotated(tilt)

func oval_arc(p:Vector2,r:Vector2,tilt:float,lo:float,hi:float,c:Color,weight:=1.5):
	if c.a<.012 or r.x<.04 or r.y<.04 or absf(lo-hi)<.01:return
	var pts:=PackedVector2Array()
	for i in 26:pts.append(orbit_pt(p,r,lerpf(lo,hi,i/25.0),tilt))
	strip(pts,c,weight)

func ripples(p:Vector2,scale0:Vector2,phase:float,col:Color,life:float,tilt:=0.0):
	for i in 3:
		var q:=fposmod(phase+i*.333,1)
		oval_arc(p,scale0*(.35+.65*q),tilt,0,TAU,fade(col,life*.8*sin(q*PI)),2.9-1.8*q)

func radiate(p:Vector2,q:float,r:float,count:int,col:Color,skew:=0.0,fall:=0.0):
	if q<=.002 or q>=.998 or s<.02:return
	var show:=sin(q*PI)*s
	for i in count:
		var angle:=TAU*(i+.19*sin(5.2*i))/count+skew
		var dist:=r*(.7+.3*cos(i*12.97))
		var pos:=p+Vector2.from_angle(angle)*dist*(1.0-pow(1.0-q,2))+v(0,fall*q*q)
		var len0:=show*(1.6+2.3*absf(cos(angle*6.1)))
		if i%3:
			line(pos,pos+Vector2.from_angle(angle)*len0*2.2,fade(col,show),1.15+show*.95)
		else:star(pos,len0*1.8,fade(IVORY,show),4,q+i)

func flash_ring(p:Vector2,q:float,size:float,tint:Color,tilt:=0.0):
	if q<=.002 or q>=.998:return
	var fade0:=s*(1-q)
	var r:=size*(.2+.8*sqrt(q))
	oval_arc(p,v(r,r*.94),tilt,0,TAU,fade(tint,fade0),.75+3*fade0)
	for j in 3:
		var z:=j*TAU/3+q*1.03
		arc(p,r*.85,z,z+.84,fade(PALE,fade0),1.27)

# Raised rhythm objects. The approach outline runs separately from the head.
func beat_circle(p:Vector2,r:float,c:Color,approach:float,alpha:float,number:=-1):
	if alpha<.009 or r<.05:return
	var outer:=r*(1.04+1.16*(1-approach))
	ball(p,r,fade(NIGHT,.89*alpha),2.1,fade(PALE,alpha))
	ball(p,r*.89,fade(c,.44*alpha))
	arc(p,r*.76,3.67,5.49,fade(c.lightened(.42),alpha),1.76)
	if approach<.998:ring(p,outer,fade(c,alpha*.84),1.58)
	if number>=0:digits(p,number,fade(PALE,alpha),r*.087)
	else:ball(p,r*.19,fade(PALE,alpha))

func seal(p:Vector2,r:float,q:float,hue:Color,segments:=12,tilt:=0.0):
	if q<.014 or r<1:return
	arc(p,r,tilt,tilt+TAU*q,fade(hue,.44*q),4.6)
	arc(p,r,tilt,tilt+TAU*q,fade(IVORY,.86*q),1.18)
	for i in segments:
		var ph:=i*TAU/segments+tilt
		var axis:=Vector2.from_angle(ph)
		line(p+axis*(r+1),p+axis*(r+1+(6 if i%3==0 else 2.3)*q),fade(hue,q),1.44)

func accent_heart(pos:Vector2,size:float,phase:float,facing:=0.0):
	var b:=pow(maxf(0.0,sin(phase)),8.0)
	bloom(pos,size*.71,PINK,s*(.42+b*.51))
	sprite_piece(RUBY,pos,v(1.0+.1*b,1.0+.24*b)*size,facing,s)
	var z:=Vector2.from_angle(-2.37+sin(phase*.42)*.17)
	glint(pos+z*size*.306,(3+5*b)*s,PALE)

func feather_fan(p:Vector2,side:float,d:float,span:float,tilt:float,alpha:float):
	for i in range(7,-1,-1):
		var open:=smoothstep(.02*i,.81+i*.023,d)
		var th:=tilt+side*(.07+(i-3.5)*.192)*open+sin(age*4.5+i*.32)*.052
		var root:=p+Vector2.from_angle(tilt)*(.24*span*open)+v(0,i-3.5)
		var len0:=span*(1.0-i*.047)*(.19+.81*open)
		var tip:=root+Vector2.from_angle(th)*len0
		sprite_piece(PLUME,root,v(len0*.75,len0*.75),th+.813,alpha*open,v(.066,.934),Color.WHITE.lerp(Color("b6c6fe"),i*.048))
		if i%3==0:star(tip,3.2*open*alpha,IVORY)
	oval_arc(p,v(span*.43,9.8),tilt,-PI*.4,PI*.4,fade(IVORY,.86*alpha*d),2.2)

func prism(p:Vector2,length:float,width:float,rotation:float,alpha:float,c:=Color.WHITE):
	sprite_piece(PRISM,p,v(width*2.2,length),rotation,alpha,OFFSET,c)

func cogs(p:Vector2,r:float,turn:float,alpha:float):
	if r<1:return
	jewel(GEAR,p,r,turn,alpha)
	ball(p,r*.1,fade(INK_BLUE,alpha),1.2,fade(SUN,alpha))
	ball(p,r*.036,fade(PALE,alpha))

func badge_on(id0:int,p:Vector2,rot:float,rad:float,alpha:float):
	if alpha<.02 or rad<.3:return
	bloom(p,rad*.9,LIGHTS[id0],.64*alpha)
	at(p,rot)
	a.draw_texture_rect(BADGES[id0],Rect2(-Vector2.ONE*rad*.5,Vector2.ONE*rad),false,Color(Color.WHITE,alpha))
	xf()
