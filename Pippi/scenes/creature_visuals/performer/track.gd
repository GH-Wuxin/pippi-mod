extends RefCounted
const Poses=preload("res://Pippi/scenes/creature_visuals/performer/stances.gd")

const Fingers=preload("res://Pippi/scenes/creature_visuals/performer/gestures.gd")

# Feet occupy the same columns as the basic score. Angles are in degrees.
enum { T, X, DROP, LEAN, HEAD, GRIP_X, GRIP_Y, ANGLE, SPAN,
	BACK_FOOT, BACK_Y, BACK_ROLL, FRONT_FOOT, FRONT_Y, FRONT_ROLL, WIND, EFFORT,
	PIVOT, NEAR_X, NEAR_Y, FAR_X, FAR_Y, TILT, RELEASE, FREE_X, FREE_Y,
	PALM, SPREAD, INDEX, MIDDLE, FOREGROUND, TURN, HAND }
const CHANNELS=HAND+Fingers.COUNT
var duration:float
var contact:float
var gaze:String
var accent:String
var keys:Array[PackedFloat32Array]=[]
var slopes:Array[PackedFloat32Array]=[]
var hits:Array[PackedFloat32Array]=[]
var hit_key:=0

static func key(frame:float, body:String, grip:String, free:="")->PackedFloat32Array:
	var b:Array=Poses.BODY[body]
	var feet:Array=Poses.FEET[b[6]]
	var g:Array=Poses.PEN[grip]
	var row:=PackedFloat32Array([frame,b[0],b[1],b[2],b[3],g[0],g[1],g[2],g[4],
		feet[0],feet[1],feet[2],feet[3],feet[4],feet[5],b[4],b[5],
		g[3],g[5],g[6],g[7],g[8],g[9],0,0,0,0,0,0,0,0,float(g[2]>=14)])
	row.resize(CHANNELS)
	if free.is_empty():
		var at:Vector2=Vector2(g[0],g[1])+Vector2.from_angle(deg_to_rad(g[2]))*g[4]*cos(deg_to_rad(g[9]))
		row[FREE_X]=at.x
		row[FREE_Y]=at.y
		row[PALM]=clampf(rad_to_deg((at-Vector2(g[7],g[8])).angle()),-78.0,78.0)
		row[INDEX]=.6
		row[MIDDLE]=.6
	else:
		var h:Array=Poses.HAND[free]
		row[RELEASE]=1.0
		row[FREE_X]=h[0]
		row[FREE_Y]=h[1]
		row[FAR_X]=h[2]
		row[FAR_Y]=h[3]
		row[PALM]=h[4]
		row[SPREAD]=h[5]
		row[INDEX]=h[6]
		row[MIDDLE]=h[7]
		row[FOREGROUND]=h[8]
		if Fingers.SHAPES.has(free):row[HAND+Fingers.SHAPES[free]]=1.0
	return row

func _init(sequence:Array):
	duration=sequence[0]
	contact=sequence[1]
	gaze=sequence[2]
	accent=sequence[3]
	keys.append(key(0,"ready","rest"))
	for row:Array in sequence[4]:
		var value:=key(row[0],row[1],row[2],row[3] if row.size()>3 else "")
		if value[T]==contact:
			hit_key=keys.size()
			hits.append(value)
		assert(value[T]>keys[-1][T])
		keys.append(value)
	assert(duration>keys[-1][T] and not hits.is_empty())
	keys.append(key(duration,"ready","rest"))
	if sequence.size()>5:
		for row:Array in sequence[5]:
			hits.append(key(contact,row[0],row[1],row[2] if row.size()>2 else ""))
	# Harmonic tangents keep the wrist moving across a key, but stop exactly
	# at reversals. Cache the slopes once and share the score between actors.
	for i in keys.size():
		var s:=PackedFloat32Array()
		s.resize(CHANNELS)
		if i>0 and i+1<keys.size():
			var prev:=keys[i-1]
			var here:=keys[i]
			var following:=keys[i+1]
			var dt1:=here[T]-prev[T]
			var dt2:=following[T]-here[T]
			for j in range(1,CHANNELS):
				var u:=(here[j]-prev[j])/dt1
				var w:=(following[j]-here[j])/dt2
				if u*w>0.0:s[j]=2.0*u*w/(u+w)
		slopes.append(s)

func sample(frame:float)->PackedFloat32Array:
	var tick:=clampf(frame,0.0,duration)
	var i:=0
	while i<keys.size()-2 and keys[i+1][T]<tick:i+=1
	var a:=keys[i]
	var b:=keys[i+1]
	var t0:=slopes[i]
	var t1:=slopes[i+1]
	var dt:=b[T]-a[T]
	var f:=(tick-a[T])/dt
	var mix:=f*f*(3.0-2.0*f)
	var m0:=dt*f*(1.0-f)*(1.0-f)
	var m1:=-dt*f*f*(1.0-f)
	var k:=PackedFloat32Array()
	k.resize(CHANNELS)
	k[T]=tick
	for j in range(1,CHANNELS):
		k[j]=lerpf(a[j],b[j],mix)+t0[j]*m0+t1[j]*m1
	# Give the support hand time to roll around the shaft, even on a
	# downbeat where the tip changes direction within two or three frames.
	if tick<contact-.1 or tick>contact+.1:
		k[TURN]=0
		for row in keys:
			if row[TURN]==0 or row[RELEASE]>0:continue
			var gap:=absf(tick-row[T])
			var window:=8.0 if tick<row[T] else 9.0
			var turn:=1.0-smoothstep(1.0,window,gap)
			if keys[hit_key][TURN]==0.0:
				turn*=smoothstep(0,5,absf(tick-contact))
			k[TURN]=maxf(k[TURN],turn)
	return k

# Between impacts the gesture moves on to the next authored point. An
# area hit may paint many enemies, but the performer only moves once.
func repeat(index:int, phase:float,entry:=PackedFloat32Array())->PackedFloat32Array:
	var a:=hits[index%hits.size()] if entry.is_empty() else entry
	var b:=hits[(index+1)%hits.size()]
	var u:=clampf(phase,0,1)
	var k:=a.duplicate()
	var mix:=smoothstep(.1,.98,u)
	for j in range(1,CHANNELS):k[j]=lerpf(a[j],b[j],mix)
	var bounce:=sin(u*PI)
	var recoil:=bounce*bounce
	var light:=k[RELEASE]>.6
	k[DROP]-=recoil*(3.0 if light else 6.0)
	k[LEAN]-=recoil*(4.0 if light else 6.0)
	k[HEAD]-=recoil*3.0
	k[WIND]+=sin(TAU*u)*5.0
	k[EFFORT]*=1.0-.46*recoil
	if accent in ["burst","drum","snap","strike"]:
		# Pull the writing hand back once between taps, leaving the off hand free.
		k[GRIP_X]-=recoil*(12.0 if accent=="drum" else 31.0)
		k[GRIP_Y]-=recoil*(11.0 if accent=="drum" else 3.0)
		k[ANGLE]-=recoil*(9.0 if accent=="drum" else 3.8)
		k[NEAR_X]-=recoil*19.0
		k[X]-=recoil*4
		k[FREE_Y]+=recoil*(3.0 if accent=="drum" else -4.5)
	elif light:
		k[FREE_Y]-=recoil*9.0
		k[INDEX]-=recoil*.34
		k[MIDDLE]-=recoil*.34
	elif accent!="slider":
		k[GRIP_X]-=recoil*minf(22.0,11.0+k[EFFORT]*10.0)
		k[ANGLE]-=recoil*(4 if accent=="burst" else 10)
		k[NEAR_X]-=recoil*10
		k[X]-=recoil*6
	return k

func after_hit(frame:float,index:int)->PackedFloat32Array:
	var k:=sample(frame)
	var from:=hits[index%hits.size()]
	if index%hits.size()!=0 and frame<keys[hit_key+1][T]:
		var u:=inverse_lerp(contact,keys[hit_key+1][T],frame)
		var amount:=1.0-smoothstep(0.0,1.0,u)
		for j in range(1,CHANNELS):k[j]+=(from[j]-hits[0][j])*amount
	return k
