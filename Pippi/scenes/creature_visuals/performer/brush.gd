extends RefCounted
# Sample the actual contact path in actor space, including blended poses
# and variable playback rates. Only the ink inside the brush is a texture.
const PAINT=preload("res://Pippi/images/vfx/performance/stroke.png")
const Ink=preload("res://Pippi/scenes/creature_visuals/performer/ink.gd")
const CARDS=[&"strike_pippi",&"high_ar",&"stream",&"hard_rock_mod",&"jump",&"cross_screen",&"the_big_black"]
const CURVE=[Vector2(181,105),Vector2(362,124),Vector2(556,208),Vector2(699,350),
	Vector2(777,531),Vector2(791,711),Vector2(752,878),Vector2(667,1040),Vector2(542,1179),Vector2(398,1278),Vector2(211,1367)]
var path:=PackedVector2Array()
var time:=PackedFloat32Array()
var active:=false
var flash:=Vector2.ZERO
var last_beat:=-1
var dir:=Vector2.RIGHT
var hue:=Color.WHITE
var kind:=""
var broad:=false

func reset():
	path.clear()
	time.clear()
	active=false
	last_beat=-1

func sample(a):
	var p=a.play
	if not p.active() or p.id not in CARDS or a.rig.stowed>.02:
		if active:reset()
		return
	active=true
	kind=p.track.accent
	broad=kind in ["bound","heavy","sweep"]
	hue=Color("ff4862") if kind=="heavy" else Color("ffbd4a") if kind=="bound" else Color("ff84c6") if kind=="sweep" else Color("67eeff") if kind in ["burst","drum"] else Color("ff9aba")
	var pos:Vector2=a.d.nib
	if p.beat!=last_beat:
		flash=pos
		dir=a.rig.pen_axis
		last_beat=p.beat
	var b:float=p.tick-p.track.contact
	var now:float=p.age
	var span:=.16 if broad else .081
	while not time.is_empty() and now-time[0]>span:
		time.remove_at(0)
		path.remove_at(0)
	if b<(-7 if broad else -5) or b>3.5:return
	if p.known_next and p.beat>=0 and p.between>.15 and p.between<.69:return
	if path.is_empty() or path[-1].distance_to(pos)>.25:
		path.append(pos)
		time.append(now)

func draw(a):
	if not active:return
	var p=a.play
	var beat:float=p.impact_age
	if path.size()>=2:
		var dist:=0.0
		for j in range(1,path.size()):dist+=path[j].distance_to(path[j-1])
		if dist>5.0:
			if kind=="sweep":sweep(a,dist)
			elif broad:ink_arc(a,dist)
			else:dart(a,dist)
	if last_beat>=0 and beat<.20:
		var u:=clampf(beat/.20,0,1)
		var lift:=1.0-u
		for j in (10 if broad else 5):
			var ray:=Vector2.from_angle(j*2.4+last_beat*1.21)
			var end:=flash+ray*(7+(30+j%3*12)*(1.0-lift*lift))*(1.0 if broad else .56)
			if j%2==1:end.y+=17*u*u
			a.draw_line(end-ray*lift*(4+j%4*3),end,Color(hue.lightened(.11*(j%4)),lift*lift),2.8*lift,true)
		Ink.diamond(a,flash,(18.0 if broad else 10.0)*lift,lift,hue)
		if kind in ["burst","snap"]:
			a.draw_set_transform(flash+dir*(13*u),dir.angle(),Vector2(.38,1))
			a.draw_arc(Vector2.ZERO,8+21*u,0,TAU,30,Color(hue,lift*.83),3.0*lift,true)
			a.draw_set_transform(Vector2.ZERO)
	if kind=="bound":
		var f:float=(p.tick-p.track.contact)/19.0
		if f>=0 and f<1:
			for j in 14:
				var side:=1.0 if j%2 else -1.0
				var at:=Vector2(side*(22.0+f*(32+j*4)),-(9.0+float(j%5)*4)*sin(f*PI))
				Ink.diamond(a,at,(4+j%3)*(1-f),1-f,hue)

func dart(a,dist:float):
	var power:=smoothstep(3,48,dist)
	var v:Vector2=a.rig.pen_axis
	var normal:=v.orthogonal()
	var tip:=path[-1]
	for j in range(-1,2):
		var q:=tip+normal*10*j-v*absf(j)*10
		var reach:=minf(92,dist)*(.9 if j==0 else .61)
		var width:=2.9*power
		var end:=q-v*reach+normal*6*j
		a.draw_colored_polygon([q,end+normal*width,end-v*13,end-normal*width],Color(hue,.78*power))
		a.draw_line(q,end,Color("fff5e6",power),power*1.52,true)
	if kind=="snap":
		for i in 3:
			a.draw_line(tip+v*14-normal*i*3,tip+v*(48-13*i)*power-normal*i*3,Color(hue,power*.81),1.6,true)

func sweep(a,dist:float):
	# An oblique orbit passes behind the waist and opens out into the nib.
	var power:=smoothstep(4,60,dist)
	var age:float=a.play.age-time[-1]
	var tail:=smoothstep(0,.155,age)
	var end:Vector2=path[-1]
	var span:=minf(292,dist*1.75)
	var center:=end-Vector2(span*.5,0)
	for j in 3:
		var r:=span*.5-5*j
		var points:=PackedVector2Array()
		var colors:=PackedColorArray()
		var index:=PackedInt32Array()
		for i in range(53):
			var u:=i/52.0
			var t:float=-u*PI*1.25
			var q:=center+Vector2(r*cos(t),(26+j*6)*sin(t)).rotated(-.045*j)
			var energy:float=power*(1.0-u)*(1.0-tail)
			var extent:=Vector2(-r*sin(t),(26+j*6)*cos(t)).orthogonal().normalized()
			var ribbon:=extent*(.16+energy*(9-j*3))*(.63+.37*sin(PI*u))
			var k:=points.size()
			points.append(q-ribbon)
			points.append(q)
			points.append(q+ribbon)
			colors.append(Color(hue,.0))
			colors.append(Color(hue.lightened(.4*j),energy))
			colors.append(Color(hue,.0))
			if k>0:index.append_array([k-3,k,k+1,k-3,k+1,k-2,k-2,k+1,k+2,k-2,k+2,k-1])
		RenderingServer.canvas_item_add_triangle_array(a.get_canvas_item(),index,points,colors)

func ink_arc(a,dist:float):
	var pts:=PackedVector2Array()
	var uv:=PackedVector2Array()
	var colors:=PackedColorArray()
	var index:=PackedInt32Array()
	var d:=0.0
	var weight:=smoothstep(9,151,dist)*(1.0-smoothstep(.01,.102,a.play.age-time[-1]))
	# Fit a ribbon along the nib samples. The UVs traverse an irregular
	# painted curve. The arc itself is reconstructed at each draw call.
	for j in range(1,path.size()):
		var p0:=path[j-1]
		var p1:=path[j]
		var length:=p0.distance_to(p1)
		var steps:=maxi(1,ceili(length/11))
		for m in range(0 if j==1 else 1,steps+1):
			var t:=float(m)/steps
			var x:=p0.cubic_interpolate(p1,path[maxi(0,j-2)],path[mini(j+1,path.size()-1)],t)
			var f:=clampf((d+t*length)/dist,0,1)
			var tang:Vector2=(p1-path[maxi(0,j-2)]).lerp(path[mini(j+1,path.size()-1)]-p0,t)
			var l:=f*(CURVE.size()-1)
			var i:=mini(floori(l),CURVE.size()-2)
			var mid:Vector2=CURVE[i].lerp(CURVE[i+1],l-i)
			var axis:Vector2=(CURVE[i+1]-CURVE[i]).orthogonal().normalized()
			var width:float=(3.0+19.0*weight)*pow(maxf(0.0,sin(f*PI)),.52)
			var k:=pts.size()
			for signum in [-1,1]:
				pts.append(x+tang.orthogonal().normalized()*width*signum)
				uv.append((mid+axis*signum*145.0)/Vector2(1024,1536))
				colors.append(Color(2.0,1.78,.67,weight) if kind=="bound" else Color(1,1,1,weight))
			if k>0:index.append_array([k-2,k-1,k,k,k-1,k+1])
		d+=length
	if not index.is_empty():
		RenderingServer.canvas_item_add_triangle_array(a.get_canvas_item(),index,pts,colors,uv,PackedInt32Array(),PackedFloat32Array(),PAINT.get_rid())
	a.draw_polyline(path,Color(hue.lightened(.46),.72*weight),1.76,true)
