extends RefCounted
# An inclined accretion disk built in 3-D. Only two narrow strips of pigment
# are sampled from the concept art. No finished photo of the disk is drawn.
const PALETTE=preload("res://Pippi/images/vfx/performance/galaxy.png")
const WARM=Color("ff5578")
const COLD=Color("858cff")
const WHITE=Color("fff8d7")
const CORE=Color("0c061e")
const LENGTH=32
var points:=PackedVector2Array()
var indices:=PackedInt32Array()
var shades:=PackedColorArray()
var uv:=PackedVector2Array()
var center:Vector2
var radius:float
var age:float
var tilt:float
var turn:float
var dive:float
var power:float
var time:float
var tick:float

# The hands meet just before the shockwave. Once emitted, the wave does
# not ride the recoiling wrists back to the side of the body.
static func origin(t:float)->Vector2:
	var show:=smoothstep(12,27,t)
	var pinch:=smoothstep(34,48,t)
	return Vector2(53,-157).lerp(Vector2(133,-181),show).lerp(Vector2(49,-165),pinch)

func setup(g):
	tick=g.t
	center=origin(tick)
	dive=smoothstep(33,49,tick)
	power=smoothstep(8,24,tick)*(1.0-smoothstep(45,50,tick))
	age=g.age
	turn=age*3.7+dive*dive*4.6
	radius=(.07+.93*smoothstep(10,30,tick))*(1.0-.984*dive)
	tilt=-.48+.17*sin(age*4.2)+.21*dive
	time=(tick-48)/26.0

func orbit(r:float,theta:float,height:float=0.0)->Vector2:
	var z:=r*sin(theta)
	var x:=r*cos(theta)
	var perspective:=375.0/(375.0-z)
	var foreshorten:=.29+.09*sin(age*6.4)
	# Far-side light rises above the horizon. The near side crosses the core.
	var lens:=exp(-absf(x)*.043)*maxf(0,-sin(theta))
	var y:=z*foreshorten+height-17.0*lens
	return center+Vector2(x,y).rotated(tilt)*radius*perspective

func ribbons(g,front:bool):
	points.clear()
	indices.clear()
	shades.clear()
	uv.clear()
	for band in 9:
		var ring:=32.0+band*6.8
		var vel:=pow(49.0/ring,1.36)
		var phase:=turn*vel+band*2.41
		for i in LENGTH+1:
			var theta:=PI*i/LENGTH+(0.0 if front else PI)
			var local:=theta-phase
			var f:float=sin(local*2+band*.85)
			var wave:=sin(3*local+age*3.2+band*.56)
			var r:=ring+(4+band*1.63)*f+2*wave
			var w:float=(7+3.2*wave)*(1.0-.046*band)
			var k:=points.size()
			var rgb:=COLD.lerp(WARM,.5+.5*cos(theta+1.31))
			var fade:=power*(1-.075*band)*(.84+.16*f)
			var shine:=.5+.5*cos(2*local+wave+band*4)
			var pick:=.5+.5*sin(local+wave*.18)
			for j in 3:
				var h:=.5*j
				var drift:=2.4*sin(theta*2.0+turn*.71+band*.57)
				points.append(orbit(r+w*(j-1),theta,drift))
				var tint:=rgb.lerp(WHITE,shine*shine*.67)
				if front:
					uv.append(Vector2(.226+.172*pick,.68-.106*pick+.095*(h-.5)))
				else:
					uv.append(Vector2(.627+.181*pick,.292-.106*pick+.114*(h-.5)))
				shades.append(Color(tint*1.84,fade*(.05 if j!=1 else .98)))
			if i>0:indices.append_array([k-3,k,k+1,k-3,k+1,k-2,k-2,k+1,k+2,k-2,k+2,k-1])
	RenderingServer.canvas_item_add_triangle_array(g.a.get_canvas_item(),indices,points,shades,uv,PackedInt32Array(),PackedFloat32Array(),PALETTE.get_rid())

func threads(g,front:bool):
	# Spiral filaments are interrupted independently. Rotation speeds
	# increase towards the horizon, even before the player's hands close.
	for i in 16:
		var r:=30.0+fmod(i*17.1,67)
		var phase:=i*2.39+turn*pow(52/r,1.32)
		var span:=.28+fmod(i*5.7,1.55)
		var line:=PackedVector2Array()
		var colour:=WARM if i%2 else COLD
		for j in 17:
			var t:=float(j)/16
			var theta:=phase-span*(1-t)
			if (sin(theta)>=0)!=front:continue
			line.append(orbit(r+17*(1-t),theta,1.8*sin(2*theta+turn)))
		if line.size()>1:g.strip(line,Color(colour.lerp(WHITE,.27+.21*(i%3)),power*.79),(.68+.45*(i%4))*sqrt(radius))

func fragments(g,front:bool):
	var settle:=smoothstep(6,21,tick)
	for i in 53:
		var n:=fposmod(i*.618,1)
		var t:=fposmod(i*.291+age*(.62+n*.8),1.0)
		var theta:=i*2.411+turn*(.29+n*.36)+t*t*1.43
		if (sin(theta)>0)!=front:continue
		var r:=27+(1-t)*(110+38*n)
		var alt:float=sin(i*7.49+turn*.31)*32*pow(1-t,.75)
		var q:=orbit(r,theta,alt)
		var prev:=orbit(r+10+10*n,theta-.11,alt*1.15)
		var size:=settle*sqrt(radius)*(1.0-smoothstep(.90,1.0,t))*smoothstep(0,.12,t)
		var color:Color=WARM if i%2 else COLD
		if size<.02:continue
		if i%4==0:
			g.glint(q,(2+n*4)*size,color.lightened(.48))
		else:
			var axis:Vector2=(prev-q).normalized()
			var side:Vector2=axis.orthogonal()*size*(1+n*1.14)
			g.poly([q,q+axis*size*3+side,q+axis*size*(6+5*n),q+axis*size*3-side],Color(color.lerp(WHITE,n),size))
			g.line(q,q+axis*size*4,Color(WHITE,size),.85)

func draw(g,layer:int):
	if layer==1:return
	if layer==0:setup(g)
	if layer==0 and power>.002:
		for i in 13:
			var r:float=radius*(151-9*i)
			g.ball(center,r,Color("31134c",.055*power))
		fragments(g,false)
		ribbons(g,false)
		threads(g,false)
		var disc:=radius*(27+5.0*sin(PI*dive))
		for j in 7:g.ball(center,disc+(10-j)*radius,Color("ff9d9c",.083*power))
		g.ball(center,disc+2*radius,Color(WHITE,power))
		g.ball(center,disc,Color(CORE,power))
		g.arc(center,disc+radius*1.2,tilt+2.86,tilt+5.56,Color("fff3bf",power),radius*3.6)
		ribbons(g,true)
		threads(g,true)
		fragments(g,true)
		for j in 2:
			var hand:Vector2=g.f if j else g.n
			var line:=PackedVector2Array()
			for k in 22:
				var z:=k/21.0
				var r:=hand.lerp(orbit(83,j*PI+.35),z)
				r.y+=sin(z*PI)*(-14 if j==1 else 17)*(1-dive)
				line.append(r)
			g.strip(line,Color(COLD if not j else WARM,power*.79),1.42)
	if layer!=2:return
	var flash:=smoothstep(43,48,tick)*(1-smoothstep(48,57,tick))
	if flash>.01:
		g.glint(center,flash*37,WHITE)
		g.line(center-Vector2(93*flash,0),center+Vector2(93*flash,0),Color(WHITE,.87*flash),3*flash)
	if time<0 or time>=1.0:return
	var decay:=1.0-time
	var expansion:=1.0-pow(decay,3)
	g.xf(center,-.27,Vector2(1,.42))
	for i in 3:
		var r:=expansion*(107+24*i)
		g.arc(Vector2.ZERO,r,turn+i*2.1,turn+i*2.1+5.0*decay,Color(COLD.lerp(WHITE,i*.45),decay*decay),.2+decay*3)
	g.xf()
	for i in 26:
		var angle:=2.411*i
		var ray:=Vector2.from_angle(angle)*Vector2(1,.71)
		var at:=center+ray*(24+fposmod(i*53,122))*expansion+Vector2(0,20*time*time)
		g.line(at-ray*24*decay*decay,at,Color(COLD if i%2 else WARM,decay*.8),1.62*decay)
		g.glint(at,decay*(2+i%4),WHITE)
