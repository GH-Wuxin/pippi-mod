extends Skeleton2D
# Planar FK tree, with two projected elbow poles, two sole constraints, and
# separate hand sockets on one rigid prop. All queries are deterministic on seek.
const Score = preload("res://Pippi/scenes/creature_visuals/performer/score.gd")
const SEGMENTS = [
	["root","hips"],["hips","neck"],["neck","head"],["head","tuft"],["head","bob"],
	["hips","skirtL"],["hips","skirtR"],["neck","tie"],
	["neck","shoulderN"],["shoulderN","elbowN"],["elbowN","wristN"],["wristN","handN"],
	["neck","shoulderF"],["shoulderF","elbowF"],["elbowF","wristF"],["wristF","handF"],
	["handF","index"],["handF","middle"],
	["hips","hipN"],["hipN","kneeN"],["kneeN","ankleN"],["ankleN","toeN"],
	["hips","hipF"],["hipF","kneeF"],["kneeF","ankleF"],["ankleF","toeF"],
	["tail","nib"]
]
var nodes:Dictionary={}
var data:Dictionary={}
var parents:Dictionary={}
var local_frames:Dictionary={}
var t:=0.0
var clip:=0
var wind:=0.0
var breath:=0.0
var strength:=0.0
var narrow:=0.0
var crouch:=0.0
var lift:=0.0
var bend:=0.0
var pen_angle:=0.0
var face_angle:=0.0
var finger_a:=0.0
var finger_b:=0.0
var release:=0.0
var closed:=false
var focus:=0.0
var exhale:=0.0
var ready_once:=false

const Action=preload("res://Pippi/scenes/creature_visuals/performer/actions.gd")
const EXTRA=[
	["index","index2"],["index2","index3"],["index3","indexTip"],
	["middle","middle2"],["middle2","middle3"],["middle3","middleTip"],
	["handF","ring"],["ring","ring2"],["ring2","ringTip"],
	["handF","little"],["little","little2"],["little2","littleTip"],
	["handF","thumb"],["thumb","thumbTip"]
]
var pivot:=46.0
var support:=60.0
var roll:=0.0
var palm_angle:=0.0
var pen_arc:=0.0
var drum:=0.0
var touch:=0.0
var pose_mode:="carry"
var is_open:=false
var far_front:=false
var far_turn:=0.0
var pen_axis:=Vector2.RIGHT
var pen_up:=Vector2.UP

# The tip, butt and both sockets are points on ONE line in 3-D. The art is
# orthographic. Positive Z is towards the viewer. All distances are game pixels.
const LENGTH:=144.0
const RADIUS:=6.75
const AIR:=1.45
const BODY_PLANE:=7.0
var tail3:=Vector3.ZERO
var nib3:=Vector3.ZERO
var direction:=Vector3.RIGHT
var tilt:=0.0
var rim_turn:=0.0
var projection:=1.0
var near_depth:=0.0
var turning:=0.0
var sockets:Dictionary={}
var parts:Dictionary={}
var grab:Dictionary={}
var cuff:Dictionary={}

# Times in the existing 60 Hz idle. Both hands are off the stylus before
# its independent rotation starts, and it stops moving before the catch.
const LET_GO:=215.0
const SPIN_START:=225.0
const SPIN_END:=251.0
const CATCH:=261.0
# Shared launch / landing contacts. The free interval can be stretched
# independently of the body track without slowing the hands on a catch.
var flourish:=0
var afloat:=false
var opened:=0.0
var rise:=0.0
var spin:=0.0

func build():
	if ready_once: return
	ready_once=true
	for edge in SEGMENTS+EXTRA:
		if not parents.has(edge[0]): parents[edge[0]]=""
		parents[edge[1]]=edge[0]
	for id in parents:
		var bone:=Bone2D.new()
		bone.name=id
		bone.set_autocalculate_length_and_angle(false)
		bone.set_length(1.0)
		var par:String=parents[id]
		if par=="": add_child(bone)
		else: nodes[par].add_child(bone)
		nodes[id]=bone
	evaluate(0,0)
	commit()
	for key in nodes: nodes[key].rest=nodes[key].transform

func commit():
	# Each solved chain is converted to the parent bone's local space. The skin
	# reads the same solved positions directly in model coordinates.
	for id in nodes:
		var par:String=parents[id]
		var vec:Vector2=data[id]-data[par] if par!="" else Vector2.RIGHT
		var basis:=Transform2D(vec.angle(),data[id])
		var n:Bone2D=nodes[id]
		n.transform=basis if par=="" else local_frames[par].affine_inverse()*basis
		local_frames[id]=basis

func foot(chain:String,x:float,y:float,pitch:float):
	# A lifted heel pivots on the toe. Keep the entire contact sole on or above
	# the floor throughout the recoil and bend at the knee, not at the ankle.
	if clip==1 and chain=="N": pitch+=strength*18
	var a:=deg_to_rad(pitch)
	var sole:=Vector2(x,y)
	var contact:=Vector2(20 if a>0 else -7,0)
	var ankle:=sole+contact+(Vector2(0,-18)-contact).rotated(a)
	var hip:Vector2=data["hip"+chain]
	var dir:=ankle-hip
	var near:=chain=="N"
	var ext:=clampf(dir.length(),10,112)
	var bow:=sqrt(maxf(0,56.0*56.0-ext*ext*.25))
	var knee:=hip.lerp(ankle,.48)+Vector2(dir.y,-dir.x).normalized()*bow*(.53 if near else .77)
	var push:=smoothstep(13,36,hip.x-x) if near else 0.0
	knee.x-=push*3.0*(1.0-lift)
	if clip==1 and near: knee.x+=strength*7.0
	knee.x+=(-1.5 if near else 1.5)
	if clip==3:
		var tuck:=smoothstep(11,17,t)*(1-smoothstep(19,27,t))
		knee.x+=tuck*(6.0 if near else 11.0)
		knee.y+=tuck*(9.0 if near else -7.0)
	data["knee"+chain]=knee
	data["ankle"+chain]=ankle
	data["toe"+chain]=ankle+Vector2(20,18).rotated(a)

func env(a:float,b:float,c:float,f:float)->float:
	return smoothstep(a,b,t)*(1.0-smoothstep(c,f,t))

func fingertip(joint:String,origin:Vector2,ang:float,length0:float)->Vector2:
	var tip:=origin+Vector2.from_angle(palm_angle+deg_to_rad(ang))*length0
	data[joint]=tip
	return tip

func finger_spread()->float:
	return roll*.94

func digits():
	var center:Vector2=data.handF
	var delta:Vector2=center-data.wristF
	palm_angle=delta.angle()
	var curl:=1.0-release
	var a:=finger_a
	var b:=finger_b
	var opening:=finger_spread()
	var drop:=5.3*curl
	# The knuckles follow the metacarpals. Finger lengths do not change as the
	# knuckles rotate. The two contact phases alternate instead of scaling a line.
	var i:=center+Vector2(5.1,-2.2).rotated(palm_angle)
	var m:=center+Vector2(3.7,-.3).rotated(palm_angle)
	data.index=i
	data.middle=m
	i=fingertip("index2",i,18+21*a-29*opening+drop,5.25)
	i=fingertip("index3",i,55+28*a-43*opening+drop,3.9)
	fingertip("indexTip",i,83+21*a-65*opening+drop,2.85)
	m=fingertip("middle2",m,33+20*b-21*opening+drop,4.95)
	m=fingertip("middle3",m,73+26*b-48*opening+drop,4.0)
	fingertip("middleTip",m,101+20*b-60*opening+drop,2.8)
	var r:=center+Vector2(1.5,.55).rotated(palm_angle)
	data.ring=r
	r=fingertip("ring2",r,58-36*opening+4*b,4.35)
	fingertip("ringTip",r,110-66*opening,4.2)
	var p:=center+Vector2(-.5,1.1).rotated(palm_angle)
	data.little=p
	p=fingertip("little2",p,66-30*opening,3.55)
	fingertip("littleTip",p,128-56*opening,3.6)
	var h:=center+Vector2(-2.8,.88).rotated(palm_angle)
	data.thumb=h
	fingertip("thumbTip",h,57+17*opening,5.0)

func limb(side:String,grasp:Vector2,hint:Vector2):
	var near:=side=="N"
	var shoulder:Vector2=data["shoulder"+side]
	var elbow:=hint
	# Preserve the artist's projected elbow in foreshortened views. For extended
	# poses, solve both reach limits together so the sleeve never detaches.
	var palm_len:=8.8 if near else 8.3
	var upper_limit:=35.7
	for j in 3:
		elbow=shoulder+(elbow-shoulder).limit_length(upper_limit)
		elbow=grasp+(elbow-grasp).limit_length(34.0+palm_len)
	var towards:=(grasp-elbow).normalized()
	palm_len=minf(palm_len,grasp.distance_to(elbow)*.53)
	var palm_axis:=towards
	if not near and release>0:
		palm_axis=Vector2.from_angle(lerp_angle(towards.angle(),clampf(towards.angle()*.36+.09,-.41,.32),release))
	# An independent wrist target keeps the forearm and the palm tangent.
	var wrist:=grasp-palm_axis*palm_len
	data["elbow"+side]=elbow
	data["wrist"+side]=wrist
	data["hand"+side]=grasp

func xy(p:Vector3)->Vector2:
	return Vector2(p.x,p.y)

func barrel(s:float)->Vector3:
	return tail3+direction*s

func at_depth(p:Vector2,z:float)->Vector3:
	return Vector3(p.x,p.y,z)

func axis_z(p:Vector2)->float:
	return tail3.z+(p-data.tail).dot(pen_axis)*direction.z/projection

func signed_space(p:Vector3)->float:
	# Unit normal to the barrel in the plane containing the camera direction.
	return (axis_z(xy(p))-p.z)*projection

func angle_for_clip()->float:
	# A positive incline brings the nib towards the eye. The two sockets and
	# the silhouette share the same projection, including during a regrip.
	var a:=-6.0
	match clip:
		0:
			a-=6.0*env(190,208,212,225)
			a+=turning*(13.0+10.5*cos(pen_angle-2.77))
		1:a+=22*env(9,19,23,38)-5*env(1,6,8,14)
		2:a-=9.0*env(1,10,13,19)-20.0*env(14,21,25,38)
		3:a+=6.0*env(6,11,14,20)+22.0*env(14,21,25,45)
		4:a-=8.0*env(3,18,24,48)
		5:a+=sin((t-10)*TAU/39.0)*7.5*env(5,13,51,59)
		6:a+=19.5*env(4,13,44,59)
	return deg_to_rad(a)

func ease_minimum(x:float,lo:float,blend:float)->float:
	var d:=x-lo
	if d>blend:return x
	if d< -blend:return lo
	return lo+(d+blend)*(d+blend)/(4*blend)

func solve_arm(side:String,hand:Vector2,elbow:Vector2):
	var near:=side=="N"
	var shoulder:Vector2=data["shoulder"+side]
	var normal:=-pen_up
	var outward:=normal*(-1.0 if near else 1.0)
	var hold:=1.0 if near else 1.0-release
	var steer:=1.0-turning if near else (1.0-release)*absf(cos(far_turn*PI))
	if not near:
		outward=outward.rotated(far_turn*PI)
	# Preserve the bend of the upper arm while providing negative space around
	# the shaft. Corrections fade while a hand is open or turning over.
	var spacing:=18.9 if near else 17.0
	if near and clip>=Score.FRAMES.size():
		# When the pen reaches shoulder height, let the elbow travel
		# towards the camera instead of driving it up across the eyes.
		var height:=smoothstep(17.0,47.0,data.hips.y-hand.y)
		var reach:=smoothstep(9.0,36.0,hand.x-shoulder.x)
		spacing-=height*reach*11.7
	if clip==1 and near:spacing-=5.9*env(10,16,28,38)
	if clip==3 and near:spacing-=4.9*env(15,18,29,35)
	var gap:=(elbow-hand).dot(outward)
	var fix:=ease_minimum(gap,spacing,4.0)-gap
	if near and clip==6:
		elbow.x-=drum*4.4
	if near and clip==0:
		elbow+=Vector2(5.6,-12.7)*env(218,231,243,257)
		elbow.y-=8.3*env(247,254,261,268)
	if near and clip==4:
		elbow.x-=env(7,18,29,41)*4.0
	elbow+=outward*fix*steer
	if near and clip>=Score.FRAMES.size():
		var below:float=data.neck.y+6.8
		var weight:=smoothstep(-12,16,elbow.x-data.neck.x)
		elbow.y=lerpf(elbow.y,ease_minimum(elbow.y,below,4),weight)
	if clip>=Score.FRAMES.size():
		# In the foreshortened pass the visible edge of the cuff still
		# points out of the sleeve. Keep its tangent continuous while
		# the projected elbow crosses the centreline of the shoulder.
		var near_vertical:=1.0-smoothstep(9.0,28.0,absf(elbow.x-shoulder.x))
		elbow.y=lerpf(elbow.y,ease_minimum(elbow.y,shoulder.y+12.6,3.0),near_vertical)
		var relax:=1.0-smoothstep(6.0,20.0,elbow.distance_to(hand))
		if relax>0:
			var forward:=(hand-shoulder).normalized()
			var outside:=forward.rotated(PI*.5)
			var away:=hand-forward*10.0+outside*(10.0 if near or forward.x>0 else -10.0)
			elbow=elbow.lerp(away,relax)
	if near and clip==1:
		elbow+=Vector2(-9.2,1.0)*env(12,18,24,31)
	if near and clip==3:
		elbow+=Vector2(-6.6,2.3)*env(15,19,29,34)
	var depth_shift:=0.0
	# An elbow on the far side changes face at the side view of the grip.
	if not near:
		depth_shift=sin(far_turn*PI)
		elbow.x-=depth_shift*2.7
	# At a reversal, an arm pointing out of the screen must foreshorten.
	# Bring its elbow directly behind the grip instead of aligning a long
	# visible forearm with the shaft and leaving an isolated fist.
	if not near:
		if clip==2:
			var lower:=env(2,6,8,11.5)
			var raise:=env(12,14.8,16.3,19)
			elbow=elbow.lerp(data.hips+Vector2(35.5,-6.3-5.3*smoothstep(5.3,8,t)),lower)
			elbow=elbow.lerp(data.hips+Vector2(50.5,-11.5),raise)
		if clip==3:
			elbow=elbow.lerp(data.hips+Vector2(54.0,-19.9),env(14,16.5,17.5,19.5))
			elbow=elbow.lerp(data.hips+Vector2(37.5,-13.0+5.0*smoothstep(37.5,41.4,t)),env(33,37.4,41.4,46))
	for iteration in 4:
		elbow=shoulder+(elbow-shoulder).limit_length(36.3)
		elbow=hand+(elbow-hand).limit_length(41.5)
	var along:=(hand-elbow).normalized()
	var wrist_angle:=along.angle()
	if near:
		wrist_angle=lerp_angle(wrist_angle,(-outward).angle(),.235*steer)
	else:
		wrist_angle=lerp_angle(wrist_angle,(-outward).angle(),.295*steer)
		var relax:=clampf(along.angle()*.36+.09,-.41,.32)
		relax=lerp_angle(relax,1.09+.14*sin(t*.1),roll)
		wrist_angle=lerp_angle(wrist_angle,relax,release)
	var r:=minf(9.2,hand.distance_to(elbow)*.54)
	var wrist:=hand-Vector2.from_angle(wrist_angle)*r
	# The wrist starts turning before the elbow. This keeps the contact
	# silhouette stable through the two short side-on transitions.
	var rim:=(normal.rotated(PI*rim_turn) if not near else -normal)
	var curl:=clampf((wrist-hand).normalized().dot(rim.rotated(PI*.5)),-.68,.68)
	var under_rim:=hand+(rim*sqrt(1-curl*curl)+rim.rotated(PI*.5)*curl)*r
	var weight:=1.0-turning if near else 1.0-release
	wrist=wrist.lerp(under_rim,weight)
	wrist=wrist.lerp(hand.lerp(elbow,.54),1.0-smoothstep(9,18,hand.distance_to(elbow)))
	data["elbow"+side]=elbow
	data["wrist"+side]=wrist
	data["hand"+side]=hand
	var anchor:Vector3=sockets[side]
	# A common separating plane runs along the stylus. Its back surface never
	# cuts through a sleeve or wrist. Only the finger pads wrap to the front.
	var shoulder_z:=minf(9.0 if near else -5.0,axis_z(shoulder)-(RADIUS+10.1+AIR)/projection)
	var hand_z:=anchor.z-(RADIUS+4.9+.18)/projection
	hand_z=lerpf(hand_z,3.9,1.0-hold)
	var elbow_z:=lerpf(shoulder_z,hand_z,.48)-10.0*depth_shift-7.0*(1.0-smoothstep(7,23,hand.distance_to(elbow)))
	elbow_z=minf(elbow_z,axis_z(elbow)-(RADIUS+8.7+AIR)/projection)
	var wrist_z:=minf(hand_z-.5,axis_z(wrist)-(RADIUS+4.7+AIR)/projection)
	hand_z=minf(hand_z,axis_z(hand)-(RADIUS+4.85+.18)/projection)
	parts["shoulder"+side]=at_depth(shoulder,shoulder_z)
	parts["elbow"+side]=at_depth(elbow,elbow_z)
	parts["wrist"+side]=at_depth(wrist,wrist_z)
	parts["palm"+side]=at_depth(hand,hand_z)
	cuff[side]=rim
	grab[side]=hold

func evaluate(which:int,frame:float):
	clip=which
	t=clampf(frame,0,Score.FRAMES[which])
	var k:=Score.at(which,t)
	var last:=Score.at(which,t-2.4)
	var prior:=Score.at(which,t-4.6)
	strength=k[16]
	crouch=clampf(k[2]/26,0,1)
	lift=clampf((-maxf(k[10],k[13]))/28.0,0,1)
	wind=clampf(lerpf(k[15],last[15],.37)+.17*(prior[1]-k[1]),-24,24)
	wind*=1.0-smoothstep(Score.FRAMES[clip]-5,Score.FRAMES[clip],t)
	breath=sin(TAU*t/Score.FRAMES[clip]*(5 if clip==0 else 1))
	bend=deg_to_rad(k[3])
	face_angle=deg_to_rad(k[4])
	narrow=clampf(.008*(k[3]-5)+.12*strength,0,.28)
	pen_angle=deg_to_rad(k[7])
	var hip:=Vector2(k[1],-143+k[2])
	if which==1 or which==2:
		hip.x+=strength*10.5
	if which==2: hip.y-=strength*4.2
	if which==3: hip.y-=lift*13
	core(hip,k)
	classic_hands(which)
	project_hands()
	float_stylus()

func core(hip:Vector2,k:PackedFloat32Array):
	var chest:=Vector2(0,-48+crouch*3).rotated(bend)
	var neck:=hip+chest
	var head:=neck+Vector2(-2,-36).rotated(face_angle)
	data["root"]=Vector2(hip.x,0)
	data["hips"]=hip
	data["neck"]=neck
	data["head"]=head
	data["tuft"]=head+Vector2(-2+wind*.4,-38+breath*.65).rotated(face_angle)
	data["bob"]=head+Vector2(-28+wind*.48,28).rotated(face_angle)
	data["tie"]=neck+Vector2(6+wind*.92,37.0-absf(wind)*.68).rotated(bend)
	data["hipN"]=hip+Vector2(-12,16)
	data["hipF"]=hip+Vector2(12,16)
	foot("N",k[9],k[10],k[11])
	foot("F",k[12],k[13],k[14])
	var drift:=wind*.24-bend*2.0
	var hem_width:=36+6*crouch+4*lift
	var hem_y:=44.0-6*crouch-4*lift-absf(wind)*.115
	data["skirtL"]=hip+Vector2(-hem_width+drift,hem_y+minf(wind*.72,3)-3.0*lift)
	data["skirtR"]=hip+Vector2(maxf(hem_width+drift,(data.kneeF.x-hip.x)*.84+12.0),hem_y-minf(-wind*.22,2.5)-6*crouch)
	data["shoulderN"]=neck+Vector2(-15+15*narrow,9).rotated(bend)
	data["shoulderF"]=neck+Vector2(15-14*narrow,10).rotated(bend)

func classic_hands(which:int):
	var k:=Action.sample(which,t)
	var hip:Vector2=data.hips
	roll=env(205,220,253,269) if which==0 else 0.0
	drum=env(5,12,48,56) if which==6 else 0.0
	release=roll+drum
	is_open=release>.09
	touch=env(13,18,40,46) if which==6 else 0.0
	far_turn=env(14.5,19.5,37,42.5) if which==3 else (env(4,10,13,18) if which==2 else .0)
	far_front=far_turn>.5
	var pivot_xy:=Vector2(k[1],k[2])
	var theta:float=k[3]
	pivot=k[5]
	support=k[4]
	var near_elbow:=Vector2(k[6],k[7])
	var far_elbow:=Vector2(k[8],k[9])
	if which==0:
		var cycle:=TAU*t/Score.FRAMES[0]
		var pocket:=env(187,213,265,294)
		var lift_pen:=sin(cycle*2.0)*(1.0-pocket)
		theta-=lift_pen*1.52
		pivot_xy.y-=lift_pen*1.8
		var follow:=pocket*sin((t-207)*.108)
		face_angle+=deg_to_rad(-4.0*pocket+follow*4.0)
		bend+=deg_to_rad(3.0*pocket+follow*1.3)
		wind+=follow*6.4
		var delta:=hip+Vector2(0,-48).rotated(bend)-Vector2(data.neck)
		for id in ["neck","head","tuft","bob","tie","shoulderN","shoulderF"]:data[id]+=delta
		data.tie.x+=follow*5
		data.skirtL.x+=follow*2.3
		data.skirtR.x+=follow*1.9
		data.shoulderN.x+=pocket*3.6
	if which==1 or which==2:
		var turn:float=env(10,18,24,36)
		data.shoulderN.x+=turn*5.5
		data.shoulderF.x+=turn*3.2
		data.shoulderN.y-=turn*2.7
		data.shoulderF.y+=turn*1.55
	if which==5:
		data.shoulderF+=Vector2(6.5,-1.6)*env(14,22,43,51)
	if which==1:
		data.shoulderF+=Vector2(3.6,-.5)*env(10,15,37,42)
	if which==3:
		var fold:=env(12,18,26,41)
		data.shoulderN+=Vector2(-3,2)*fold
		data.shoulderF+=Vector2(1.7,-1)*fold
	pen_angle=deg_to_rad(theta)
	pen_axis=Vector2.from_angle(pen_angle)
	pen_up=pen_axis.rotated(-PI*.5)
	var back:=hip+pivot_xy
	if which==5:
		var circle:=env(6,13,51,58)
		back=back.lerp(Score.nib_path(t)-pen_axis*(144.0-pivot),circle)
	data.tail=back-pen_axis*pivot
	data.nib=data.tail+pen_axis*144.0
	var front:=back+pen_axis*support
	finger_a=0.0
	finger_b=0.0
	if which==6:
		var beat:=(t-14.0)*TAU*.167
		finger_a=touch*sin(beat)
		finger_b=-touch*sin(beat)
		var p:=Vector2(63+2.1*touch,-12.7+touch*(1.6*cos(beat*2.0)+.65*sin(beat)))
		p.y-=env(40,46,46,52)*8.0
		front=front.lerp(hip+p,drum)
		far_elbow+=Vector2(.7*sin(beat),.92*cos(2*beat))*touch
	elif which==0:
		var open_palm:=hip+Vector2(49+sin(.12*t)*3,-13.4-3*sin(.175*t))
		far_elbow.x+=4.5*roll
		front=front.lerp(open_palm,roll)
	limb("N",back,hip+near_elbow)
	limb("F",front,hip+far_elbow)

func project_hands():
	rim_turn=env(12.4,17.4,34.9,40.4) if clip==3 else (env(2.4,8.4,11.4,16.4) if clip==2 else .0)
	if clip==2:support-=9.4*env(12,15,16,19.6)
	if clip==3:support-=6.9*env(14,16.8,17.4,20.3)+3.8*env(36,39,40,43.5)
	var waist:Vector2=data.hips
	var rear:Vector2=data.handN
	var hint_n:Vector2=data.elbowN
	var hint_f:Vector2=data.elbowF
	turning=env(213,225,253,266) if clip==0 else .0
	tilt=angle_for_clip()
	projection=cos(tilt)
	direction=Vector3(pen_axis.x*projection,pen_axis.y*projection,sin(tilt))
	# Raise the pivot a little and hold the free hand down and clear of the
	# rotating shaft. The circle is authored in screen coordinates at the nib.
	if clip==0:
		rear+=Vector2(3.5,-4.8)*turning
	if clip==1:
		rear.y+=7.7*env(11,17,27,37)
		data.shoulderN.x-=6.0*env(10,16,24,31)
	if clip==3:
		data.shoulderN.x+=2.3*env(13,18,29,37)
	if clip==6:
		rear.x+=9.4*drum
		hint_n.y+=drum*4.8
	if clip==5:
		var circle:=env(6,13,51,58)
		rear+=pen_axis*(LENGTH-pivot)*(1.0-projection)*circle
	near_depth=maxf(26.0,BODY_PLANE+RADIUS+AIR+maxf(pivot*direction.z,-(LENGTH-pivot)*direction.z))
	tail3=at_depth(rear,near_depth)-direction*pivot
	nib3=barrel(LENGTH)
	data.tail=xy(tail3)
	data.nib=xy(nib3)
	sockets.N=barrel(pivot)
	sockets.F=barrel(pivot+support)
	var far:=xy(sockets.F)
	if clip==0:
		var below:=waist+Vector2(37+2.7*sin(.106*t),15+3.6*sin(.14*t))
		var lift:=roll
		far=far.lerp(below,lift)
		far+=Vector2(25.5 if t<235 else 9.8,-1.2)*sin(PI*lift)
		hint_f=hint_f.lerp(waist+Vector2(30,-7),lift)
		hint_f.x-=sin(PI*lift)*3.6
	elif clip==6:
		far+=Vector2(data.handF)-(Vector2(data.handN)+pen_axis*support)
		far+=pen_axis*support*(1.0-projection)*drum
		far.x-=9.4*drum
	solve_arm("N",xy(sockets.N),hint_n)
	solve_arm("F",far,hint_f)
	digits()
	if is_open:
		var digit_z:=Vector3(parts.palmF).z
		for edge in EXTRA:
			for key in edge:
				if key!="handF":digit_z=minf(digit_z,axis_z(data[key])-(RADIUS+2.68+AIR)/projection)
		for edge in EXTRA:
			for key in edge:
				if key!="handF":parts[key]=at_depth(data[key],digit_z)

func float_stylus():
	afloat=false
	opened=0.0
	rise=0.0
	spin=0.0
	if clip!=0 or t<=208.0 or t>=266.0:return
	turning=0.0
	afloat=t>LET_GO and t<CATCH
	opened=env(LET_GO,218,258,CATCH)
	rise=env(LET_GO,SPIN_START,SPIN_END,CATCH)
	var ready_arm:=env(208,221,255,266)
	var steady:=env(208,LET_GO,CATCH,266)
	var waist:Vector2=data.hips
	var hand:Vector2=data.handN.lerp(waist+Vector2(53,-19.0-2.3*rise),ready_arm)
	var elbow:Vector2=data.elbowN.lerp(waist+Vector2(14.8,-11.7-1.6*rise),ready_arm)
	var sh:Vector2=data.shoulderN
	for i in 4:
		elbow=sh+(elbow-sh).limit_length(36.3)
		elbow=hand+(elbow-hand).limit_length(41.5)
	var wrist_vec:Vector2=data.wristN-data.handN
	var wrist:=hand+wrist_vec.lerp((elbow-hand).normalized()*9.2,steady)
	data.handN=hand
	data.elbowN=elbow
	data.wristN=wrist

	# Project a single rigid stylus. Orbit and tilt act on the centre,
	# never on the hand sockets or elbow chain.
	var rest:=lerp_angle(pen_angle,deg_to_rad(-34),steady)
	var f:=clampf((t-SPIN_START)/(SPIN_END-SPIN_START),0,1)
	var phase:=TAU*smoothstep(0,1,f)
	var place:=Vector2(116,-88)
	var pitch:=-31.
	match flourish:
		1: # An easy horizontal balance over the open palm.
			place=Vector2(101+6*sin(phase),-59-8*sin(phase*2.0))
			spin=rise*deg_to_rad(29+5*cos(phase))
			pitch=-14+4*sin(phase)
		2: # Lead with the nib, follow a figure eight.
			place=Vector2(122+23*sin(phase),-75-14*sin(phase*2.))
			spin=rise*deg_to_rad(4+18*cos(phase*2.))
			pitch=-23+12*sin(phase)
		3: # Turn upright, then nod towards two invisible hit circles.
			var tap:=pow(sin(phase),4.)
			place=Vector2(101+18*cos(phase),-77+19*tap)
			spin=rise*deg_to_rad(113+8*cos(phase))
			pitch=-19-8*tap
		4: # A lazy half-roll out and back, over the far shoulder.
			var drift:=.5-.5*cos(phase)
			place=Vector2(121+14*drift,-66-43*drift)
			spin=rise*deg_to_rad(11)-PI*drift
			pitch=-23-23*drift
		5: # A light toss over a held, level palm.
			place=Vector2(114+13*sin(phase),-57-56*pow(sin(phase*.5),2.))
			spin=rise*deg_to_rad(30)+TAU*smoothstep(.14,.86,f)
			pitch=-14-22*sin(phase*.5)
		_:spin=TAU*(f-sin(TAU*f)*.64/TAU)
	pen_angle=rest+spin
	pen_axis=Vector2.from_angle(pen_angle)
	pen_up=pen_axis.rotated(-PI*.5)
	tilt=lerpf(tilt,deg_to_rad(lerpf(-10.,pitch,rise)),steady)
	projection=cos(tilt)
	direction=Vector3(pen_axis.x*projection,pen_axis.y*projection,sin(tilt))
	pivot=lerpf(pivot,27.0,steady)
	var carry:=hand+Vector2.from_angle(rest)*(LENGTH*.5-pivot)*projection
	var center:=carry.lerp(waist+place,rise)
	center.y-=sin(PI*rise)*16.0
	var z:=maxf(26.0,BODY_PLANE+RADIUS+AIR+maxf(pivot*direction.z,-(LENGTH-pivot)*direction.z))
	near_depth=lerpf(near_depth,z,steady)
	tail3=at_depth(center,near_depth+direction.z*(LENGTH*.5-pivot))-direction*LENGTH*.5
	nib3=barrel(LENGTH)
	data.tail=xy(tail3)
	data.nib=xy(nib3)
	sockets.N=barrel(pivot)
	sockets.F=barrel(pivot+support)
	grab.N=0.0 if afloat else 1.0
	if afloat:grab.F=0.0
	pose_mode="hover" if afloat else "hold"
	for pair in [["palmN","handN"],["wristN","wristN"],["elbowN","elbowN"],["shoulderN","shoulderN"]]:
		var joint:String=pair[0]
		var z0:float=parts[joint].z
		var target_z:=12.0 if joint=="palmN" else 9.0
		if afloat and joint!="shoulderN":
			target_z=lerpf(near_depth+16.0,target_z,clampf(rise*2.0,0.0,1.0))
		parts[joint]=at_depth(data[pair[1]],lerpf(z0,target_z,steady))
