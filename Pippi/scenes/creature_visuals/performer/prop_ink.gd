extends RefCounted

# Fills and outlines are expressed in character units. Actors face either
# direction in multiplayer, so all prop pivots stay in the actor canvas.
const Art=preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const INK:=Color("251c35")
const DARK:=Color("35304f")
const PALE:=Color("fff7eb")
const PAPER:=Color("e3dff5")
const PINK:=Color("ff719e")
const RED:=Color("df3e61")
const BLUE:=Color("63a4ff")
const AQUA:=Color("61e7ed")
const MINT:=Color("93efae")
const SUN:=Color("ffd056")
const HONEY:=Color("f1893a")
const MAUVE:=Color("af86ff")
const ICE:=Color("c3f4ff")
const TAN:=Color("ab6049")
const PALETTE:=[PINK,AQUA,SUN,MAUVE,MINT]
var a:Node2D
var id:StringName
var t:float
var u:float
var age:float
var dt:float
var s:float
var k:float
var hit:float
var beat:int
var n:Vector2
var f:Vector2
var h:Vector2
var hip:Vector2
var center:Vector2
var head:float
var light:bool
var plus:bool
var progress:float
var extra:float
var wave:float

# Soft falloff on the glow. No full-viewport copy or first-use texture allocation.
func bloom(p:Vector2,r:float,c:Color,energy:float):
	if r<.25 or energy<.004:return
	for i in 9:
		var t0:=float(i)/9
		ball(p,r*(1.0-t0),Color(c,energy*(.021+.17*t0*t0)))

func read(dir,play):
	id=dir.id
	t=dir.t
	u=dir.u
	dt=dir.beat
	age=dir.age
	s=dir.weight
	k=dir.action
	hit=dir.strike
	beat=dir.number
	light=dir.light
	plus=dir.plus
	progress=dir.contacts
	extra=smoothstep(2,21,dt)
	wave=sin(age*7)
	if id in [&"replay",&"delete_beatmap",&"box_select",&"song_select"] and play.hold:
		extra=0

func anchor(node):
	a=node
	n=node.d.handN
	f=node.d.handF
	hip=node.d.hips
	h=node.d.neck
	head=node.rig.face_angle
	center=(n+f)*.5

func xf(pos:=Vector2.ZERO,rot:=0.0,zoom:=Vector2.ONE):
	a.draw_set_transform(pos,rot,zoom)

func at(pos:Vector2,angle:=0.0,amount:=1.0):
	xf(pos,angle,Vector2.ONE*maxf(.001,amount))

func v(x:float,y:float)->Vector2:
	return Vector2(x,y)

func fade(c:Color,alpha:float)->Color:
	return Color(c,c.a*clampf(alpha,0,1))

func poly(points:PackedVector2Array,c:Color,b:=0.0,edge:=INK):
	if c.a>.001:a.draw_colored_polygon(points,c)
	if b>0:
		var line:=points.duplicate()
		line.append(points[0])
		a.draw_polyline(line,edge,b,true)

func line(p:Vector2,q:Vector2,c:Color,w:=1.6):
	if p.distance_squared_to(q)>.001:a.draw_line(p,q,c,w,true)

func strip(p:PackedVector2Array,c:Color,w:=1.6):
	a.draw_polyline(p,c,w,true)

func box(x:float,y:float,w:float,height:float,c:Color,b:=0.0,edge:=INK):
	if w<.01 or height<.01:return
	var rect:=Rect2(x,y,w,height)
	a.draw_rect(rect,c)
	if b>0:a.draw_rect(rect,edge,false,b,true)

func panel(x:float,y:float,w:float,height:float,c:Color,b:=1.8,r:=3.0,edge:=INK):
	var right:=x+w
	var bottom:=y+height
	var cut:=minf(r,minf(w,height)*.45)
	poly([v(x+cut,y),v(right-cut,y),v(right,y+cut),v(right,bottom-cut),v(right-cut,bottom),v(x+cut,bottom),v(x,bottom-cut),v(x,y+cut)],c,b,edge)

func ball(p:Vector2,r:float,c:Color,b:=0.0,edge:=INK):
	if r<.01:return
	a.draw_circle(p,r,c,true,-1,true)
	if b>0:a.draw_circle(p,r,edge,false,b,true)

func ring(p:Vector2,r:float,c:Color,w:=1.6):
	if r>.05:a.draw_arc(p,r,0,TAU,36,c,w,true)

func arc(p:Vector2,r:float,start:float,end:float,c:Color,w:=1.6):
	if r>.05:a.draw_arc(p,r,start,end,26,c,w,true)

func star(p:Vector2,r:float,c:Color,arms:=4,angle:=0.0):
	if r<.2:return
	var pts:=PackedVector2Array()
	for i in arms*2:pts.append(p+Vector2.from_angle(angle+PI*i/arms)*r*(1.0 if i%2==0 else (.45 if arms==5 else .25)))
	poly(pts,c)

func glint(p:Vector2,r:float,c:Color):
	if r>2.2:bloom(p,r*1.7,c,.53*c.a)
	star(p,r,c)
	star(p,r*.47,PALE)

func heart(p:Vector2,r:float,c:Color):
	var pts:=PackedVector2Array()
	for i in 32:
		var x:=TAU*i/32
		pts.append(p+v(pow(sin(x),3),(-13*cos(x)+5*cos(2*x)+2*cos(3*x)+cos(4*x))/16.0)*r)
	poly(pts,c,1.5,INK)
	ball(p+v(-.56,-.41)*r,.16*r,PALE)

func card(p:Vector2,c:Color,theta:=0.0,size:=1.0,face:=true):
	if size<.015:return
	at(p,theta,size)
	panel(-12,-16,24,34,c,1.5,3)
	box(-9,-12,18,26,DARK,1,PALE)
	if face:
		ball(v(0,-4),6.2,c,1.1,PALE)
		ball(v(-2,-6),1.5,PALE)
		line(v(-6,6),v(6,6),PAPER,1.8)
		line(v(-6,10),v(1,10),PAPER,1.4)
	else:
		star(Vector2.ZERO,8,c)
		ring(Vector2.ZERO,7.2,c,.9)
	xf()

func record(p:Vector2,r:float,spin:float,tint:Color):
	ball(p,r,DARK,2)
	for i in 3:
		ring(p,r*(.57+.12*i),Color("565576"),1.15)
		arc(p,r*(.57+.12*i),spin,spin+.65,fade(ICE,.75),1.15)
		arc(p,r*(.57+.12*i),spin+PI,spin+PI+.43,fade(tint,.85),1.2)
	ball(p,r*.38,tint,1.8,INK)
	ball(p,r*.105,INK)
	ball(p+Vector2.from_angle(spin)*r*.23,r*.08,PALE)

func digits(p:Vector2,num:int,c:Color,scale:=1.0):
	var text:=str(num)
	var codes:=[63,6,91,79,102,109,125,7,127,111]
	var points:=[v(0,0),v(6,0),v(6,5),v(6,10),v(0,10),v(0,5),v(0,0),v(0,5),v(6,5)]
	for i in text.length():
		var code:int=codes[int(text[i])]
		var loc:=p+v((i-(text.length()-1)*.5)*9-3,-5)*scale
		for j in 7:
			if code & (1<<j):
				var b:=j if j<6 else 7
				line(loc+points[b]*scale,loc+points[b+1]*scale,c,maxf(1.1,1.8*scale))

func cap(pos:Vector2,c:Color):
	ball(pos,6,c,1.15)
	ball(pos+v(-1.5,-1.9),2.2,PALE)

func pulse(p:Vector2,angle:float,r:float,c:Color):
	for i in range(-2,3):
		var direction:=Vector2.from_angle(angle+.42*i)
		line(p+direction*r,p+direction*r*(1.35+.44*(i%2)),c,2.1)
