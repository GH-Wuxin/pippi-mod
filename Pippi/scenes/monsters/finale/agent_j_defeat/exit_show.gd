extends Node2D
## Game-native articulated ink and an independently transferred rigid prop.
const ArtRig=preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/body_rig.gd")
const Mic=preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/art/microphone.png")
const RELEASE=.150
const KNEE=.525
const IMPACT=.593
const STOP=.890
const ESCAPE_X=222.
var body:=ArtRig.new()
var hand:=Node2D.new()
var floor_props:=Node2D.new()
var microphone:=Node2D.new()
var mic_image:=Sprite2D.new()
var released:=false
var releases:=0
var _cel:=0
var start_grip:=Vector2.ZERO
var start_angle:=0.
var detach_grip:=Vector2.ZERO
var detach_angle:=0.
func _ready():
	body.name="ArticulatedPerformance";add_child(body)
	hand.name="MicHandSocket";floor_props.name="ReleasedProps";microphone.name="MicrophoneRigidBody";mic_image.name="OriginalGrilleAndShaft"
	hand.z_index=12;floor_props.z_index=16
	add_child(hand);add_child(floor_props);hand.add_child(microphone);microphone.add_child(mic_image)
	mic_image.texture=Mic;mic_image.centered=false;mic_image.scale=Vector2.ONE*.305;mic_image.position=Vector2(-108.,-37.)*.305
func begin(grip:Vector2,heading:float):
	start_grip=grip;start_angle=heading;body.old_grip=grip
	detach_grip=_hand_pose(RELEASE);detach_angle=_hand_angle(RELEASE);sample(0.)
func _hand_pose(t:float)->Vector2:return body.socket(t)
func _hand_angle(t:float)->float:return lerp_angle(start_angle,deg_to_rad(-160.),smoothstep(0.,RELEASE,t))
func _support(a:float)->float:
	# Feet are at local y=0. Contact only the physical end-cap or grille,
	# whichever is lower at this rotation. Grille radius > tail radius.
	return maxf(-28.9*sin(a)+3.7,25.4*sin(a)+9.7)
func _mic_sample(t:float):
	if t<RELEASE and not released:
		hand.position=_hand_pose(t);hand.rotation=_hand_angle(t)
		return
	if not released:
		hand.position=detach_grip;hand.rotation=detach_angle
		microphone.reparent(floor_props,true)
		released=true;releases+=1
	var angle_hit:=deg_to_rad(68.)
	if t<IMPACT:
		var flight:=IMPACT-RELEASE
		var d:=maxf(0.,t-RELEASE)
		var u:=d/flight
		var y_end:float=-_support(angle_hit)
		var v_y:=85.
		var gravity:=2*(y_end-detach_grip.y-v_y*flight)/(flight*flight)
		microphone.position=detach_grip+Vector2(ESCAPE_X*d,v_y*d+.5*gravity*d*d)
		microphone.rotation=lerpf(detach_angle,angle_hit,u) # no nonuniform scale or shearing
	else:
		var end_x:=detach_grip.x+ESCAPE_X*(IMPACT-RELEASE)
		var d:=t-IMPACT
		var a1:=deg_to_rad(148.)
		var rest:=PI+asin((9.7-3.7)/(25.4+28.9))
		var a:float
		var jump:float
		var x:float
		if d<.139:
			var u:=d/.139
			a=lerpf(angle_hit,a1,u)
			jump=11.2*4*u*(1-u)
			x=end_x+14*u
		else:
			var u:=clampf((t-IMPACT-.139)/(STOP-IMPACT-.139),0,1)
			a=lerpf(a1,rest,1-pow(1-u,2))
			jump=2.1*4*u*(1-u)
			x=end_x+14+7*(1-pow(1-u,2))
		microphone.position=Vector2(x,-_support(a)-jump)
		microphone.rotation=a
func sample(t:float):
	body.sample(t);_mic_sample(t);_cel=3 if t>=KNEE else 0
