extends RefCounted
# Body-space poses for non-card states. Common feet, grasp and face solver
# are shared with the playable scores. No extra actor or independent prop.
const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
const Silk=preload("res://Pippi/scenes/creature_visuals/performer/silk.gd")
var fatigue:=0.0
var brace_face:=0.0
var time:=0.0
var state:StringName=&"idle"
var down:=0.0
var hold:=0.0
var release:=0.0
var flinch:=0.0
var effort:=0.0
var rested:=false
var braced_hit:=false
const REST_TIP:=Vector2(67,0)

func advance(a,mode:StringName,frame:float,delta:float):
	var next:=&"card" if a.play.active() else mode
	if next!=state:
		braced_hit=next==&"hurt" and state==&"idle" and a.worn and not a.heavy and a.idle_time>=24.0 and Vector2(a.d.nib).distance_squared_to(REST_TIP)<.01
		state=next
		time=0.0
	time=fmod(time+delta,8192)
	fatigue=move_toward(fatigue,1 if a.worn else 0,delta*3.1)
	if state in [&"idle",&"hurt"]:
		brace_face=move_toward(brace_face,fatigue,delta*6.)
	else:
		brace_face=move_toward(brace_face,0.,delta*11.)
	down=0.0
	hold=0.0
	release=0.0
	flinch=0.0
	effort=0.0
	if state==&"die":
		down=frame
		hold=maxf(0,time-1.1)
	elif state==&"revive":
		down=72.0*(1-smoothstep(0,62,frame))
	if state in [&"die",&"revive"]:
		release=smoothstep(22,31,down)
		effort=smoothstep(20,59,down)
	if state==&"hurt":
		if a.heavy:braced_hit=false
		flinch=smoothstep(.0,4,frame)*(1.0-smoothstep(7,24,frame))

func resting(a):
	# The point is the fixed contact. The shoulders can sink independently
	# of the hands. A short recovery reaches the floor before taking weight.
	var k:=Track.key(0,"tired","low")
	var phase:float=a.face_frame*.065
	var breath:=sin(phase)+.19*sin(phase*2.0-.4)
	var weight:=smoothstep(9.0,24.0,a.idle_time)
	k[Track.X]=-9.0
	k[Track.DROP]=15.0+weight*(9.0+2.6*breath)
	k[Track.LEAN]=17.0+weight*(17.5+2.2*breath)
	k[Track.HEAD]=1.0+weight*(4.5+2.2*sin(phase-.38))
	k[Track.WIND]=1.5*sin(phase-.59)
	k[Track.EFFORT]=.08
	k[Track.NEAR_X]=29
	k[Track.NEAR_Y]=0
	k[Track.FAR_X]=43
	k[Track.FAR_Y]=-10
	k[Track.SPAN]=19
	k[Track.TURN]=0
	k[Track.PIVOT]=16
	k[Track.ANGLE]=84.0+weight*(1.25+.53*sin(phase-.28))
	k[Track.TILT]=-3.0
	k[Track.GRIP_X]=65
	# A light hit while planted goes through the elbows. Losing the grip
	# on every tick of a multi-hit made the stylus sweep through her face.
	if braced_hit:
		var tuck:=smoothstep(3.,11.,time*60.)*(1.-smoothstep(12.,26.,time*60.))
		k[Track.X]-=7.0*flinch
		k[Track.DROP]+=4.0*tuck-2.0*flinch
		k[Track.LEAN]+=7.0*tuck-8.0*flinch
		k[Track.HEAD]+=6.0*tuck-10.0*flinch
		k[Track.WIND]+=10.0*flinch
	a.rig.perform(k,a.idle_time,REST_TIP)

func recoil(a,frame:float):
	var strong:bool=a.heavy
	var hit:=smoothstep(.0,6,frame)*(1.0-smoothstep(8,31,frame))
	var bend:=smoothstep(6,17,frame)*(1-smoothstep(17,48,frame))
	var rest:=Track.key(0,"ready","rest")
	var back:=Track.key(0,"hurt" if strong else "pull","tuck")
	var fall:=Track.key(0,"crouch" if strong else "tired","low")
	for i in rest.size():
		if i in range(Track.BACK_FOOT,Track.FRONT_ROLL+1):continue
		rest[i]=lerpf(lerpf(rest[i],back[i],hit),fall[i],bend*.85)
	rest[Track.X]-=6*bend
	rest[Track.HEAD]+=6*bend
	rest[Track.WIND]+=5*hit-7*bend
	a.rig.perform(rest,frame)

func fall(a):
	var t:=down
	var rising:=state==&"revive"
	var kick:=0.0 if rising else smoothstep(0,7,t)*(1-smoothstep(8,23,t))
	var lean:=smoothstep(10,33,t)
	var fold:=smoothstep(21,55,t)
	var land:=smoothstep(46,53,t)*(1-smoothstep(53,65,t))
	var sit:=smoothstep(32,64,t)
	var tuck:=smoothstep(38,60,t)
	var sob:=tuck*(1+.76*sin(hold*5.1)*sin(hold*2.8))
	var k:=Track.key(0,"ready","rest")
	k[Track.X]=-13*kick-7*lean-9*fold
	k[Track.DROP]=12*kick+20*lean+52*fold+6*land+1.35*sob
	k[Track.LEAN]=6-19*kick+17*lean+11*fold+1.85*sob
	k[Track.HEAD]=-13*kick+18*lean+10*sit+4*land+2*sob
	k[Track.EFFORT]=kick+.71*lean
	k[Track.WIND]=16*kick-9*sin(PI*fold)+2*sob
	k[Track.GRIP_X]=-10-4*kick+14*lean+16*fold
	k[Track.GRIP_Y]=1-9*kick+23*lean-16*fold
	k[Track.ANGLE]=-34+13*kick+39*lean
	k[Track.TILT]=-8
	k[Track.SPAN]=52
	k[Track.PIVOT]=52
	k[Track.NEAR_X]=-35
	k[Track.NEAR_Y]=-10
	k[Track.TURN]=0
	var ungrip:=smoothstep(12,26,t)
	var h:=Track.key(0,"bow","low","ear")
	for i in range(Track.RELEASE,Track.CHANNELS):
		k[i]=lerpf(k[i],h[i],ungrip)
	k[Track.FREE_X]=lerpf(38,57,ungrip)
	k[Track.FREE_Y]=lerpf(-27,-20,ungrip)-34*tuck
	k[Track.PALM]=-25-71*tuck
	k[Track.FAR_X]=52
	k[Track.FAR_Y]=-3-7*tuck
	k[Track.FRONT_FOOT]=27-12*sit
	k[Track.BACK_FOOT]=-24+9*sit
	k[Track.BACK_ROLL]=12*sin(PI*fold)
	var rig=a.rig
	rig.perform(k,t)
	var d:Dictionary=a.d
	# The legs bend forward under the skirt as the pelvis lowers.
	for side in ["N","F"]:
		var tip:=Vector2(23 if side=="N" else 54,-58 if side=="N" else -61)
		var knee:=Vector2(d["knee"+side])
		d["knee"+side]=knee.lerp(tip,fold)
	d.skirtL+=Vector2(2,2)*fold
	d.skirtR+=Vector2(-23,-16)*fold
	if t<=22:return
	var take:=smoothstep(34,58,t)
	var shoulder:Vector2=d.shoulderN
	var hand:Vector2=d.handN
	var near:=Vector2(d.head)+Vector2(-29,11).rotated(rig.face_angle)
	var far:=Vector2(d.head)+Vector2(35,3).rotated(rig.face_angle)
	d.handN=hand.lerp(near,take)
	d.handF=Vector2(d.handF).lerp(far,tuck)
	var elbow:=hand+Vector2(-24,-12)
	elbow=elbow.lerp(near+Vector2(-3,36),take)+Vector2(-19,6)*sin(PI*take)
	for i in 3:
		elbow=shoulder+(elbow-shoulder).limit_length(36)
		elbow=d.handN+(elbow-Vector2(d.handN)).limit_length(39)
	d.elbowN=Vector2(d.elbowN).lerp(elbow,release)
	d.elbowF=Vector2(d.elbowF).lerp(far+Vector2(2,37),tuck)
	var axis:=Vector2(d.handF)-Vector2(d.elbowF)
	d.wristF=Vector2(d.handF)-axis.limit_length(8)
	var origin:=Vector2(d.nib).lerp(d.tail,.5)
	var drop:=clampf((t-22.0)/20.0,0,1)
	var y:=lerpf(origin.y,-7,drop*drop)
	var bounce:=clampf((t-42)/10,0,1)
	if not rising:y-=sin(PI*bounce)*7
	var angle:=lerp_angle(rig.pen_angle,0,drop)
	var x:=lerpf(origin.x,50,1-pow(1-drop,2))+9*smoothstep(42,55,t)
	rig.detach(Vector2(x,y),angle,deg_to_rad(-8),release)
	rig.palms=release*(.82-.16*take)
	if take>0:
		d.wristN=Vector2(d.wristN).lerp(d.handN-Vector2(4.8,-6.6),take)
	rig.digits()

func expression(a):
	a.bandage=fatigue
	a.strain=brace_face*.86
	a.squint=brace_face*smoothstep(.73,.972,sin(a.face_frame*.0325+.66))*(1.-flinch)
	if a.play.active():return
	# A held effort and a short breath, using the shoulder clock. The
	# target and flying pen always keep control of her eyes on a card.
	if brace_face>.001 and state in [&"idle",&"hurt"]:
		var phase:float=a.face_frame*.065
		var exhale:=smoothstep(-.27,.94,sin(phase-.38))
		var sink:=smoothstep(-.32,.95,sin(phase+.12))
		var look_down:=sink*(.50+.34*sin(phase*.5-.7))
		# The far eye squeezes shut on the deeper of two breaths. The
		# near eye and both pupils still follow the normal blink and gaze.
		a.strain=brace_face*(.86+.14*sink)
		a.look.offset=Vector2(a.look.offset).lerp(Vector2(.1,6.4),look_down*brace_face)
		a.look.lids*=1.-brace_face*(.075+.19*sink)
		a.look.highlight=lerpf(a.look.highlight,.96-.14*sink,brace_face)
		a.mood.jaw=lerpf(a.mood.jaw,.02+.19*exhale,brace_face)
		a.mood.width=lerpf(a.mood.width,1.-.065*exhale,brace_face)
		a.mood.smile=lerpf(a.mood.smile,-.28+.23*exhale,brace_face)
		a.focus=-(.45+.21*sink)*brace_face
		a.flush=(.41+.28*sink)*brace_face
	if state==&"hurt":
		a.look.lids*=1.0-flinch
		if not a.worn:
			a.mood.smile-=.8*flinch
			a.mood.jaw=lerpf(a.mood.jaw,.32 if a.heavy else .22,flinch)
			a.grit=flinch
			return
		a.mood.smile=lerpf(a.mood.smile,-.94,flinch)
		a.mood.jaw=lerpf(a.mood.jaw,.32 if a.heavy else .11,flinch)
		a.mood.width=lerpf(a.mood.width,1.03 if a.heavy else .86,flinch)
		a.grit=flinch if a.heavy else .0
	elif state in [&"die",&"revive"]:
		var hard:=smoothstep(.7,5,down)
		a.look.lids*=1-hard
		a.mood.smile=lerpf(a.mood.smile,-1.1,hard)
		a.mood.jaw=lerpf(a.mood.jaw,.12+.16*absf(sin(hold*5.1))+.16*flinch,hard)
		a.focus=-hard
		a.flush=.51*hard
		a.grit=.6*hard

func details(a):
	if effort<.001:return
	var d:Dictionary=a.d
	for i in 2:
		var eye:=Vector2(d.neck)+Vector2(0 if i==0 else 25,-17).rotated(a.rig.face_angle)
		var q:=fposmod(hold*.96+i*.4,1.0)
		var fade:=smoothstep(.05,.18,q)*(1.0-smoothstep(.68,.99,q))*effort
		var p:=eye+Vector2((-3 if i==0 else 3)*q,17*q*q)
		Silk.wash(a,Silk.GLASS,p,1.65,2.28,.21,Color("89d6fa"),fade)
		Silk.wash(a,Silk.SOFT,p-Vector2(.5,.61),1.07,.84,.0,Color.WHITE,fade)
