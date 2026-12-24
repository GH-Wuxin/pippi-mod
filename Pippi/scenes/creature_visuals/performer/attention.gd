extends RefCounted

# Both eyes share a point of attention in the local coordinates of the head.
# Offset is measured in portrait pixels, with +x towards the front of the stage.
var offset:=Vector2.ZERO
var lids:=0.0
var attention:=0.0
var near_focus:=0.0
var highlight:=0.0

static func dwell(t:float,a:float,b:float,c:float,d:float)->float:
	return smoothstep(a,b,t)*(1.0-smoothstep(c,d,t))

enum Subject { IDLE, TARGET, PEN }
var subject:=Subject.IDLE
var target_local:=Vector2.INF
var pen_local:=Vector2.INF
var fixation:=Vector2.INF
var direction:=Vector2.RIGHT
const EYE_MID:=Vector2(11.98,-23.14)

# All points are in the rig's coordinates. The eyes rotate relative to
# the head, so remove both the translation and angle of the current pose.
func point_at(p,point:Vector2,weight:float):
	fixation=point
	var delta:=Vector2(point-p.data.neck).rotated(-p.face_angle)-EYE_MID
	direction=delta.normalized() if delta.length_squared()>.001 else Vector2.RIGHT
	# Account for the three-quarter portrait. Rightward gaze sits to the
	# right of the painted neutral position. Both eyes use the same ray.
	var to_point:=Vector2(18.1*direction.x-12.25,19.3*direction.y)
	to_point=to_point.clamp(Vector2(-17,-10.6),Vector2(6.4,9.1))
	if weight==1.0:
		offset=to_point
	else:
		offset=offset.lerp(to_point,weight)

func idle(t:float,p,face):
	# A glance takes a few frames. After the landing, allow a much smaller
	# correction, then hold. The clock runs through changes of body motion.
	var period:=floorf(t/176.0)
	var local:=fposmod(t,176.0)+7.0*sin(2.51*period)
	var a:=26.0+5.0*sin(1.34*period)
	var length:=47.0+9.0*sin(2.81*period)
	var glance:=dwell(local,a,a+5.0,a+length,a+length+6.5)
	var settle:=smoothstep(a+13.0,a+16.0,local)
	var angle:float=p.face_angle
	var work:float=clampf(p.strength,0,1)
	var rest:=Vector2(1.05+.57*sin(t*.038),-.24+.59*cos(t*.041))
	var target:=Vector2(-16.7+5.4*(1-cos(period*2.5)), -2.6+6.1*sin(1.29*period))
	target+=Vector2(1.86,1.22)*settle
	var lean:=clampf(angle*21.0,-4.2,7.3)
	offset=rest.lerp(target,glance)
	# A shorter fixation between longer glances keeps the eye at rest for
	# most of a beat. Exertion gently favours looking forward.
	var short_look:=dwell(local,113.0,118.0,138.0,143.0)
	offset+=Vector2(2.8*cos(1.75*period),-4.3*cos(period*1.31))*short_look
	offset=offset.lerp(Vector2(5.45,.8),work*.78)
	offset.y-=lean
	var hand:float=smoothstep(.025,.59,p.roll)
	var follow:=0.0
	if hand>0.0:
		# Take a look at the hand before release. Shift attention to the pen
		# a few frames before the lift peaks, then anticipate the catch.
		var eye:=Vector2(12,-23)
		var neck:Vector2=p.data.neck
		var grip:=Vector2(p.data.handN-neck).rotated(-angle)-eye
		var down:=Vector2(clampf(.18*grip.x-9.8,-12,-2),clampf(.23*grip.y,5.0,9.0))
		follow=dwell(p.t,p.LET_GO-2.0,p.SPIN_START-3.0,p.SPIN_END-1.0,p.CATCH-3.0)
		var middle:Vector2=(p.data.tail+p.data.nib)*.5
		# The gaze follows a point just inside the tip. A gentle lag during
		# the fast arc prevents the pupils tracing a mechanical circle.
		var trail:float=.29*sin(.5*p.spin)
		var mark:=middle+Vector2(p.data.nib-middle).rotated(-trail)*.81
		var dir:Vector2=(mark-neck).rotated(-angle)-eye
		var aim:=Vector2(clampf((dir.x-74)*.094+2,-3.4,6.3),clampf(dir.angle()*19.0,-10.6,8.1))
		offset=offset.lerp(down.lerp(aim,follow),hand)
	offset.x=clampf(offset.x,-17.0,6.4)
	offset.y=clampf(offset.y,-10.6,9.1)
	# The eyelid softly accompanies the vertical glance. Use the inherited
	# blink as a hard envelope so the light and pupil disappear together.
	var ready:=dwell(local,a+1.8,a+9.0,a+length-1.0,a+length+10.5)
	near_focus=clampf(ready*(1.0-work*.75)*(1.0-hand)+hand*(1.0-follow),0,1)
	attention=clampf(follow+.63*near_focus+.12*short_look,0,1)
	lids=clampf(face.lid*(1.0+.076*attention-.092*maxf(offset.y,0)/9.0),0,1.04)
	highlight=clampf(.24+.20*near_focus+.44*follow+.18*face.breath+.13*short_look,0,1)
func evaluate(t:float,p,face):
	subject=Subject.IDLE
	fixation=Vector2.INF
	var blend:=1.0
	var flying:bool=p.afloat or pen_local.is_finite()
	if flying:
		subject=Subject.PEN
	elif p.clip!=0:
		subject=Subject.TARGET
	else:
		# Only unoccupied idle time can trigger a glance at the player.
		blend=dwell(p.t,p.LET_GO-8.0,p.LET_GO,p.CATCH,p.CATCH+8.0)
		if blend<1.0:
			idle(t,p,face)
			if blend<=0.0:return
		subject=Subject.PEN

	var busy:float=clampf(p.strength,0.0,1.0)
	var light:=.0
	var emphasis:=.0
	var protect:=.0
	if subject==Subject.PEN:
		# Track a point on the actual barrel throughout its entire flight.
		# During rotation follow the bright end, then centre on the barrel
		# as it lands. Never hand off to the palm before contact.
		var mark:Vector2=pen_local if pen_local.is_finite() else p.data.tail.lerp(p.data.nib,.5+.34*p.rise)
		point_at(p,mark,blend)
		emphasis=.60+.40*p.rise
		light=.38+.30*p.rise
		protect=1.0
	else:
		# Keep the same fixation from anticipation to recovery, including
		# the low-effort frames between consecutive cards.
		var target:=target_local if target_local.is_finite() else Vector2(p.data.root)+Vector2(180,-166)
		point_at(p,target,1.0)
		emphasis=.34+.29*busy
		light=.25+.11*busy
		protect=smoothstep(.03,.29,busy)

	# Preserve the breathing clock. Allow blinks between beats, and keep
	# the pupil visible through the contact and airborne intervals.
	var relaxed:float=face.lid
	var opened:float=lerpf(relaxed,maxf(relaxed,.956-.042*busy),protect)
	var aperture:=clampf(opened*(1.0+.076*emphasis-.092*maxf(offset.y,0)/9.0),0,1.04)
	near_focus=lerpf(near_focus,0,blend)
	attention=lerpf(attention,emphasis,blend)
	lids=lerpf(lids,aperture,blend)
	highlight=lerpf(highlight,light+.18*face.breath,blend)
