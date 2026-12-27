extends "res://Pippi/scenes/creature_visuals/performer/bones.gd"

const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
const CUSTOM=7
var front_hand:=false
var palms:=0.0
var stowed:=0.0
var open_near:=0.0
var spread:=0.0
var free_pitch:=0.0
var air_prop:=false
var grip_error:=0.0
var fingers:=PackedFloat32Array()

func digits():
	super.digits()
	if is_open:Track.Fingers.pose(data,palm_angle,fingers)

func finger_spread()->float:
	return spread if clip==CUSTOM else super.finger_spread()

func classic(which:int,tick:float):
	front_hand=false
	palms=0.0
	stowed=0.0
	open_near=0.0
	air_prop=false
	spread=0
	grip_error=0
	fingers.clear()
	evaluate(which,tick)

# Tip the pen towards the camera on the way to and from the side grip.
# Keep the contact point in the same palm. This clears the eye line
# at both ends of Vibro without turning the forearm.
func side_pass(tick:float):
	var ease:=smoothstep(4.0,8.2,tick)*(1.0-smoothstep(11.5,15.5,tick))
	ease+=smoothstep(42.0,49.0,tick)*(1.0-smoothstep(52.0,56.0,tick))
	if ease<=0.0:return
	pivot=lerpf(pivot,77.0,ease)
	set_axis(pen_angle,lerpf(tilt,deg_to_rad(-46.0),ease))
	support=minf(support,LENGTH-7.0-pivot)
	set_barrel(data.handN)
	if not is_open:
		solve_arm("F",xy(sockets.F),data.elbowF)
		digits()

func perform(k:PackedFloat32Array, tick:float, rest_tip:=Vector2.INF):
	clip=CUSTOM
	palms=0.0
	stowed=0.0
	open_near=0.0
	fingers=k.slice(Track.HAND)
	t=tick
	air_prop=false
	afloat=false
	opened=0.0
	spin=0.0
	rise=0.0
	roll=0.0
	turning=0.0
	drum=0.0
	far_front=false
	far_turn=0.0
	rim_turn=0.0
	strength=clampf(k[Track.EFFORT],0,1)
	release=clampf(k[Track.RELEASE],0,1)
	is_open=release>.18
	front_hand=is_open and k[Track.FOREGROUND]>.41
	spread=k[Track.SPREAD]
	free_pitch=deg_to_rad(k[Track.PALM])
	finger_a=k[Track.INDEX]
	finger_b=k[Track.MIDDLE]
	crouch=clampf(k[Track.DROP]/29.0,0,1)
	lift=clampf(-maxf(k[Track.BACK_Y],k[Track.FRONT_Y])/24.0,0,1)
	wind=clampf(k[Track.WIND],-24,24)
	breath=sin(t*.099)
	bend=deg_to_rad(k[Track.LEAN])
	face_angle=deg_to_rad(k[Track.HEAD])
	narrow=clampf(.008*(k[Track.LEAN]-5)+.11*strength,0,.28)
	var hip:=Vector2(k[Track.X],-143+k[Track.DROP])
	core(hip,k)
	# Advance the working shoulder with the hand. On the way back the
	# shorter arm comes from a turn of the chest, never a stretched sleeve.
	var lead:=smoothstep(5.0,40.0,k[Track.GRIP_X])
	data.shoulderN+=Vector2(5.8,-2.4)*lead
	data.shoulderF+=Vector2(5.6,2.2)*lead
	pen_angle=deg_to_rad(k[Track.ANGLE])
	tilt=deg_to_rad(k[Track.TILT])
	pivot=k[Track.PIVOT]
	support=k[Track.SPAN]
	var rear:=hip+Vector2(k[Track.GRIP_X],k[Track.GRIP_Y])
	# Let the support hand come over the top when the point dips. The
	# fingers turn ahead of the elbow as on the original leaping pose.
	far_turn=k[Track.TURN]*(1.0-release)
	rim_turn=far_turn
	far_front=far_turn>.5
	var hint_n:=hip+Vector2(k[Track.NEAR_X],k[Track.NEAR_Y])
	var hint_f:=hip+Vector2(k[Track.FAR_X],k[Track.FAR_Y])
	var free:=hip+Vector2(k[Track.FREE_X],k[Track.FREE_Y])
	var sn:Vector2=data.shoulderN
	var sf:Vector2=data.shoulderF
	if rest_tip.is_finite():
		# Both hands bear weight on one line. Solve from the floor instead
		# of letting the normal face clearance move the contact point.
		set_axis(pen_angle,tilt)
		rear=rest_tip-pen_axis*((LENGTH-pivot)*projection)
		set_barrel(rear)
		turning=1.0
		solve_arm("N",rear,hint_n)
		turning=0.0
		solve_arm("F",xy(sockets.F),hint_f)
		grip_error=data.nib.distance_to(rest_tip)
		digits()
		return
	# Slide the grip and foreshorten the pen while it passes edge-on
	# across the shoulder, keeping the face legible as the other hand lifts.
	var cross:=smoothstep(22,57,-k[Track.ANGLE])*(1.0-smoothstep(91,122,-k[Track.ANGLE]))
	cross*=(1.0-smoothstep(-12.0,20.0,k[Track.GRIP_X]))*smoothstep(.0,.94,release)
	pivot=lerpf(pivot,83.0,cross)
	tilt=lerpf(tilt,deg_to_rad(-46.0),cross)
	set_axis(pen_angle,tilt)
	# Carry a raised two-hand grip in front of the chin instead of
	# masking the eyes. At the flank it passes foreshortened, tip down.
	var margin:Vector2=data.neck+Vector2(25.1,-21.9).rotated(face_angle)
	var toward:=margin-rear
	var along:=toward.dot(pen_axis)
	var depth:float=projection*(LENGTH-pivot)-along
	var active:=smoothstep(-14,9,depth)*(1.0-smoothstep(72,97,-k[Track.ANGLE]))
	var move:=ease_minimum(17.1-toward.dot(pen_up),0,4)
	rear-=pen_up*(minf(23.0,move)*active*(1.0-cross))
	support=minf(support,LENGTH-6.0-pivot)
	rear=sn+(rear-sn).limit_length(75.5)
	# A long two-hand reach lets the forward hand slide along the pen.
	# Compute the exit of the pen axis from the arm's reachable circle.
	var q:=rear-sf
	var proj:=q.dot(pen_axis)
	var discr:=75.6*75.6-q.length_squared()+proj*proj
	var limit:=(-proj+sqrt(maxf(0.0,discr)))/projection
	support=lerpf(minf(support,maxf(limit,25.0)),support,release)
	if release<.99:
		var grip:=rear+pen_axis*(support*projection)
		var reach:=grip-sf
		if reach.length()>76.0:rear-=(reach-reach.limit_length(76.0))*(1.0-release)
	set_barrel(rear)
	var blend:=smoothstep(.18,.93,release)
	var front:=xy(sockets.F).lerp(free,blend)
	if is_open:
		front=sf+(front-sf).limit_length(75.5)
		# A free hand turns to face the next key before the fingertips open.
		hint_f.x+=4.8*sin(PI*blend)
	solve_arm("N",rear,hint_n)
	solve_arm("F",front,hint_f)
	grip_error=rear.distance_to(hip+Vector2(k[Track.GRIP_X],k[Track.GRIP_Y]))
	if is_open:
		var fore:=front-Vector2(data.elbowF)
		var angle:=fore.angle()+clampf(angle_difference(fore.angle(),free_pitch),-1.16,1.16)
		var extent:=minf(9.0,fore.length()*.54)
		var socket:=front-Vector2.from_angle(angle)*extent
		data.wristF=Vector2(data.wristF).lerp(socket,smoothstep(.15,.91,release))
	digits()

# Position an unoccupied arm from its shoulder, keeping a continuous
# elbow, wrist and palm even when the hand swings past the torso.
func free_arm(side:String,upper:float,fore:float,bend_hand:float,reach:float,weight:float):
	var shoulder:Vector2=data["shoulder"+side]
	var elbow:=shoulder+Vector2.from_angle(deg_to_rad(upper))*32.0
	var wrist:=elbow+Vector2.from_angle(deg_to_rad(fore))*reach
	var hand:=wrist+Vector2.from_angle(deg_to_rad(fore+bend_hand))*8.6
	data["elbow"+side]=Vector2(data["elbow"+side]).lerp(elbow,weight)
	data["wrist"+side]=Vector2(data["wrist"+side]).lerp(wrist,weight)
	data["hand"+side]=Vector2(data["hand"+side]).lerp(hand,weight)

func set_axis(angle:float,inclination:float):
	pen_angle=angle
	tilt=inclination
	pen_axis=Vector2.from_angle(angle)
	pen_up=pen_axis.rotated(-PI*.5)
	projection=cos(tilt)
	direction=Vector3(pen_axis.x*projection,pen_axis.y*projection,sin(tilt))

func set_barrel(grip:Vector2):
	near_depth=maxf(26.0,BODY_PLANE+RADIUS+AIR+maxf(pivot*direction.z,-(LENGTH-pivot)*direction.z))
	tail3=at_depth(grip,near_depth)-direction*pivot
	nib3=barrel(LENGTH)
	data.tail=xy(tail3)
	data.nib=xy(nib3)
	sockets.N=barrel(pivot)
	sockets.F=barrel(pivot+support)

# One owner per frame. Only Overaim has an external stylus in the VFX layer.
func detach(center:Vector2,angle:float,inclination:float,unfold:float,external:=false):
	afloat=true
	air_prop=external
	opened=clampf(unfold,0,1)
	rise=opened
	grab.N=0.0
	grab.F=0.0
	is_open=true
	var fore:=Vector2(data.handN)-Vector2(data.elbowN)
	data.wristN=Vector2(data.wristN).lerp(Vector2(data.handN)-fore.limit_length(9.2),opened)
	set_axis(angle,inclination)
	set_barrel(center+pen_axis*(pivot-LENGTH*.5)*projection)

# Capture the visible body on an interruption. The controller blends joints
# across the handoff, then reconstructs the pen using one angle and one length.
func snapshot()->Dictionary:
	return {"points":data.duplicate(),"pen":pen_angle,"tilt":tilt,"pivot":pivot,"span":support,
		"wind":wind,"face":face_angle,"bend":bend,"crouch":crouch,"narrow":narrow,
		"release":release,"spread":roll*.94 if clip!=CUSTOM else spread,"open":opened,"palms":palms,"stowed":stowed,"open_near":open_near,
		"fingers":fingers.duplicate(),"flight":afloat,"opened":is_open,"fore":front_hand,"turn":rim_turn,"a":finger_a,"b":finger_b}

func join_from(old:Dictionary,mix:float):
	if mix>=1.0 or old.is_empty():return
	var before:Dictionary=old.points
	var free_end:Vector2=data.handF
	var body_mix:=mix
	if old.get("braced",false) and not afloat:
		# Let the shoulders start to lift before the hands leave the support.
		# The last frame and the card's impact time remain unchanged.
		mix=maxf(0.0,(mix-.13)/.87)
	var incoming_air:=afloat
	var incoming_open:=is_open
	var air_end:=(Vector2(data.tail)+Vector2(data.nib))*.5
	for joint in ["root","hips","neck","head","tuft","bob","tie","skirtL","skirtR",
		"hipN","hipF","kneeN","kneeF","ankleN","ankleF","toeN","toeF",
		"shoulderN","shoulderF","elbowN","elbowF","handN","wristN","wristF"]:
		var weight:=mix if joint in ["handN","wristN","wristF","elbowN","elbowF"] else body_mix
		data[joint]=Vector2(before[joint]).lerp(data[joint],weight)
	for side in ["N","F"]:
		var toe:Vector2=data["toe"+side]
		var ankle:Vector2=data["ankle"+side]
		var axis:=(toe-ankle).normalized()
		data["ankle"+side]=ankle
		data["toe"+side]=ankle+axis*Vector2(20,18).length()
	bend=lerp_angle(old.bend,bend,body_mix)
	face_angle=lerp_angle(old.face,face_angle,body_mix)
	wind=lerpf(old.wind,wind,mix)
	narrow=lerpf(old.narrow,narrow,mix)
	crouch=lerpf(old.crouch,crouch,mix)
	palms=lerpf(old.palms,palms,mix)
	stowed=lerpf(old.stowed,stowed,mix)
	open_near=lerpf(old.open_near,open_near,mix)
	pivot=lerpf(old.pivot,pivot,mix)
	support=lerpf(old.span,support,mix)
	rim_turn=lerpf(old.turn,rim_turn,mix)
	far_turn=rim_turn
	release=lerpf(old.release,release,mix)
	finger_a=lerpf(old.a,finger_a,mix)
	finger_b=lerpf(old.b,finger_b,mix)
	spread=lerpf(old.spread,spread,mix)
	if not old.fingers.is_empty() or not fingers.is_empty():
		if fingers.is_empty():fingers.resize(Track.Fingers.COUNT)
		for j in Track.Fingers.COUNT:
			fingers[j]=lerpf(old.fingers[j] if not old.fingers.is_empty() else 0.0,fingers[j],mix)
	is_open=old.opened if mix<.001 else (incoming_open if mix>.999 else release>.18)
	front_hand=old.fore if mix<.5 else front_hand
	var angle:=lerp_angle(old.pen,pen_angle,mix)
	var incline:=lerpf(old.tilt,tilt,mix)
	var in_air:bool=(old.flight and mix<.98) or incoming_air
	# When changing hands across a vertical pose, tip the barrel out of
	# the picture plane. The visible grip slides before the hand recloses.
	var crossing:=smoothstep(.0,.36,mix)*(1.0-smoothstep(.68,1.0,mix))
	if not in_air:
		var degrees:=-rad_to_deg(wrapf(angle,-PI,PI))
		var high:=smoothstep(20.0,47.0,degrees)*(1.0-smoothstep(91.0,123.0,degrees))
		var room:=1.0-smoothstep(-12.0,22.0,data.handN.x-data.neck.x)
		var shorten:=high*room*smoothstep(.0,.27,mix)*(1.0-smoothstep(.83,1.0,mix))
		incline=lerpf(incline,deg_to_rad(-49.0),shorten)
		pivot=lerpf(pivot,81.0,shorten)
		support=minf(support,LENGTH-6.0-pivot)
	set_axis(angle,incline)
	set_barrel(data.handN)
	if in_air:
		var center:Vector2=(before.tail+before.nib)*.5 if old.flight else (data.tail+data.nib)*.5
		var to:Vector2=air_end if incoming_air else (data.tail+data.nib)*.5
		center=center.lerp(to,mix)+Vector2(0,-13.5*sin(PI*mix))
		var reach:=absf(cos(angle))*projection*72.0
		var edge:float=center.y-data.neck.y-absf(sin(angle))*projection*72.0
		var away:float=crossing*(1.0-smoothstep(-29.0,44.0,edge))
		center.x=lerpf(center.x,ease_minimum(center.x,data.neck.x+46+reach,9.0),away)
		if air_prop:center=air_end
		if not old.flight and not air_prop:center=air_end
		var entry_wrist:Vector2=data.wristN
		detach(center,angle,incline,lerpf(old.open,opened,mix),air_prop)
		data.wristN=entry_wrist.lerp(data.wristN,crossing)
	# The free hand has its own path. A hand gripping the pen stays
	# attached at all angles instead of cutting across the shaft.
	var joined:=Vector2(before.handF).lerp(free_end,mix)
	var at:=xy(sockets.F)
	var blend:=smoothstep(.18,.92,release)
	var front:=joined if afloat else at.lerp(joined,blend)
	if not is_open:front=at
	front=joined.lerp(front,crossing) if is_open and not afloat else front
	if mix<.001:front=before.handF
	var wrist:Vector2=data.wristF-joined
	var far_axis:=pen_up.rotated(rim_turn*PI)
	if not afloat:
		var toward:Vector2=(front-Vector2(data.elbowF))
		var cross:float=1.0-smoothstep(.12,.79,release)
		var extent:float=minf(9.2,toward.length()*.54)
		wrist=wrist.lerp(-far_axis*extent,cross*crossing*.67)
		var near:Vector2=data.wristN-data.handN
		data.wristN+=((pen_up*minf(9.2,near.length()))-near)*crossing*.56
	var elbow:Vector2=data.elbowF+(front-joined)*.56
	for i in 4:
		elbow=Vector2(data.shoulderF)+(elbow-Vector2(data.shoulderF)).limit_length(36.3)
		elbow=front+(elbow-front).limit_length(41.5)
	data.elbowF=elbow
	data.handF=front
	data.wristF=front+wrist
	grab.F=1.0-release if not afloat else 0.0
	if not afloat:grab.N=1.0
	digits()
