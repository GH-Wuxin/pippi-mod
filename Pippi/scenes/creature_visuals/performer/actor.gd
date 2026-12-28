extends "res://Pippi/scenes/creature_visuals/performer/portrait.gd"
const Vitals=preload("res://Pippi/scenes/creature_visuals/performer/vitals.gd")
var vitals:=Vitals.new()
const Playback=preload("res://Pippi/scenes/creature_visuals/performer/playback.gd")
const Catalog=preload("res://Pippi/scenes/creature_visuals/performer/catalog.gd")
const Flights=preload("res://Pippi/scenes/creature_visuals/performer/flights.gd")
const Track=Catalog.Track
const Inputs=preload("res://Pippi/scenes/creature_visuals/performer/inputs.gd")
const Brush=preload("res://Pippi/scenes/creature_visuals/performer/brush.gd")
var brush:=Brush.new()
const Acting=preload("res://Pippi/scenes/creature_visuals/performer/acting.gd")
const Footing=preload("res://Pippi/scenes/creature_visuals/performer/footing.gd")
const Ink=preload("res://Pippi/scenes/creature_visuals/performer/ink.gd")
const Direction=preload("res://Pippi/scenes/creature_visuals/performer/directing.gd")
var direction:=Direction.new()
const Relay=preload("res://Pippi/scenes/creature_visuals/performer/relay.gd")
var relay:=Relay.new()
var inputs:=Inputs.new()
var play:=Playback.new()
var idle_time:=0.0
var next_flourish:=1
var idle_lifted:=false
const FLOAT_LENGTH:=[26.,118.,98.,88.,108.,72.]
const FLOAT_ORDER:=[1,3,0,2,5,4]
var float_index:=0
var last_state:StringName=&"idle"
var transition:Dictionary={}
var transition_age:=0.0
var transition_time:=.1
var worn:=false
var hurt:=0.0
var heavy:=false
var gesture_fx:=true
var trail_age:=0.0
var target_hint:=Vector2.INF
var _was_playing:=false

# Idle partners share a battle viewport. Bone and gaze evaluation never
# pauses, but a retained canvas does not need rebuilding for a subpixel
# breath. Stagger the maximum hold so partners do not all repaint at once.
const PERFORMERS:=&"pippi_battle_performers"
const REST_MARKS:=[&"head",&"tuft",&"bob",&"tail",&"nib",&"handN",&"handF",
	&"elbowN",&"elbowF",&"hips",&"toeN",&"toeF",&"skirtL",&"skirtR",&"tie"]
const REST_INTERVAL:=.05
static var phase_slot:=0
var rest_phase:=0.0
var still:=PackedVector2Array()
var iris_mark:=Vector2.ZERO
var mouth_mark:=Vector3.ZERO
var eyelid_mark:=0.0
var squint_mark:=0.0
var previous_worn:=false

const VEIL=preload("res://Pippi/scenes/creature_visuals/performer/veil.gdshader")
var vanish:ShaderMaterial
func veil_update():
	var x:=direction.weight*smoothstep(-23.0,1.0,direction.beat)*(1.0-smoothstep(8,28,direction.beat)) if direction.active and play.id==&"hidden_mod" else 0.0
	if x<.003:
		if vanish!=null and material==vanish:material=null
		return
	if material!=null and material!=vanish:return
	if vanish==null:
		vanish=ShaderMaterial.new()
		vanish.shader=VEIL
	var tr:=global_transform
	if absf(tr.x.x)<.001 or absf(tr.y.y)<.001:return
	vanish.set_shader_parameter("body_origin",tr.origin)
	vanish.set_shader_parameter("inverse_unit",Vector2(1.0/tr.x.x,1.0/tr.y.y))
	vanish.set_shader_parameter("veil",x*.78)
	material=vanish

func _ready():
	super._ready()
	add_to_group(PERFORMERS)
	rest_phase=REST_INTERVAL*phase_slot/3.0
	float_index=phase_slot
	next_flourish=FLOAT_ORDER[float_index]
	phase_slot=(phase_slot+1)%3
	finish_pose()

# Deterministic V7 evaluation is also used by the regression test.
func sample(clip:int,tick:float,clock:float):
	face_frame=clock
	rig.classic(clip,tick)
	finish_pose()

func finish_pose(refresh:=true):
	rig.commit()
	mood.evaluate(face_frame,rig)
	look.evaluate(face_frame,rig,mood)
	if refresh:queue_redraw()

func begin(key:StringName,light:bool,plus:bool,at:Vector2,anchor:CanvasItem=null):
	brush.reset()
	if Catalog.score(key,light)==null:return
	start_transition(.122 if worn and last_state==&"idle" else .185 if rig.afloat else (.158 if play.active() and rig.is_open else (.135 if play.active() else .088)))
	play.begin(key,light,plus,at,anchor)
	if key==&"collab":relay.start(play.track)
	trail_color=Ink.pigment(key)
	inputs.clear()
	_was_playing=true
	last_state=&"card"
	idle_time=0
	tip_history.clear()

func start_transition(seconds:float):
	if d.is_empty():return
	transition=rig.snapshot()
	transition["eyes"]=look.offset
	transition["braced"]=worn and last_state==&"idle" and Vector2(d.nib).distance_squared_to(Vitals.REST_TIP)<.01
	transition_age=0.0
	transition_time=seconds

func reset():
	relay.clear()
	if vanish!=null and material==vanish:material=null
	brush.reset()
	inputs.clear()
	transition.clear()
	_was_playing=false
	play.clear()
	tip_history.clear()
	idle_time=0.0
	hurt=0.0
	last_state=&"idle"

func action_hand()->Vector2:
	if play.id==&"overaim" or rig.afloat:return d.handN
	if not rig.is_open:return d.handF
	if inputs.action>=0 and inputs.travel>.01:return inputs.fingertip(rig)
	if play.active() and play.track.gaze=="keys" or play.id in [&"touch_device_mod",&"finger_switch",&"chord_snap"]:
		return d.middleTip if rig.finger_b>rig.finger_a else d.indexTip
	return d.handF

func interrupt():
	relay.clear()
	if not play.active():return
	start_transition(.12)
	play.clear()
	veil_update()
	last_state=&"interrupted"
	_was_playing=false

func resolve_target()->Vector2:
	var at:=play.target_point()
	var front:Vector2=to_local(at) if at.is_finite() else Vector2(290,-165)
	if target_hint.is_finite():front=target_hint
	if play.track==null:return front
	var gaze:=play.track.gaze
	var low:=Vector2(80,-56)
	var weight:=smoothstep(0,8,play.tick)*(1.0-smoothstep(play.track.duration-10.0,play.track.duration,play.tick))
	var subject:=front
	match gaze:
		"miss":subject=Vector2(155,-164).lerp(Vector2(113,-81),smoothstep(16,30,play.tick))
		"keys","hand":subject=Vector2(d.handF)+Vector2(24,-4)
		"tip":subject=Vector2(d.nib)
		"step":subject=low
		"sky":subject=Vector2(170,-293)
		"chest":subject=Vector2(57,-140)
		"front":subject=Vector2(200,-178)
		"stage":subject=Vector2(172,-123)
		_:return front
	if direction.active and not play.attack and direction.look_at.is_finite():
		subject=subject.lerp(direction.look_at,direction.weight)
	return front.lerp(subject,weight)

func step(delta:float,rate:float,state:StringName,frame:float,variant:int,toss=null):
	face_frame=fmod(face_frame+delta*60.0,196064.0)
	var dt:=delta*rate
	transition_age+=dt
	hurt=maxf(0,hurt-delta)
	relay.advance(dt)
	play.advance(dt,toss)
	direction.prepare(play)
	vitals.advance(self,state,frame,delta)
	inputs.evaluate(play)
	if play.active():
		card_body(toss)
	else:
		if _was_playing:
			_was_playing=false
			trail_color=Ink.ROSE
			idle_time=0
			start_transition(.15 if worn and state==&"idle" else .105)
			tip_history.clear()
			last_state=state
		if state!=last_state:
			var settled:=state==&"idle" and last_state==&"hurt" and worn and Vector2(d.nib).distance_squared_to(Vitals.REST_TIP)<.01
			if last_state!=&"interrupted" and not vitals.braced_hit:
				start_transition(.15 if worn and state==&"idle" else .09 if not rig.afloat else .19)
			if state==&"idle" and not settled:idle_time=0
			last_state=state
		common_body(state,frame,variant,delta)
	var join:=1.0
	if not transition.is_empty():
		join=smoothstep(0,transition_time,transition_age)
		if join>=1.0:transition.clear()
		else:rig.join_from(transition,join)
	inputs.apply(rig)
	if worn and state not in [&"die",&"revive"]:weary()
	look.target_local=resolve_target() if play.active() else Vector2(270,-168)
	look.pen_local=Vector2.INF
	if rig.afloat and (play.active() or not transition.is_empty()):
		look.pen_local=d.nib if play.id in [&"repeat_slider",&"auto_mod"] else d.tail.lerp(d.nib,.58 if not rig.air_prop else .50)
	finish_pose(false)
	if not transition.is_empty() and not play.attack and not rig.afloat:
		look.offset=Vector2(transition.eyes).lerp(look.offset,join)
	refine_face()
	direction.expression(self)
	Acting.apply(self)
	vitals.expression(self)
	veil_update()
	brush.sample(self)
	update_trail(delta)
	if brush.active or state in [&"die",&"revive"]:
		show_trail=false
		if state in [&"die",&"revive"]:tip_history.clear()
	if not retain_breath(state,delta):queue_redraw()

func retain_breath(state:StringName,delta:float)->bool:
	rest_phase+=delta
	var due:=rest_phase>=REST_INTERVAL
	if due:rest_phase=fmod(rest_phase,REST_INTERVAL)
	if (relay.running or play.active() or state!=&"idle" or not transition.is_empty() or hurt>0.0
			or show_trail or rig.is_open or rig.afloat or show_bones
			or not is_inside_tree()):
		if not still.is_empty():still.clear()
		return false
	var view:=get_global_transform_with_canvas()
	var scale_factor:=maxf(view.x.length(),view.y.length())
	var mouth:=Vector3(mood.jaw,mood.smile,mood.width)
	if (not due and still.size()==REST_MARKS.size() and previous_worn==worn
			and absf(look.lids-eyelid_mark)<.011 and absf(squint-squint_mark)<.011
			and look.offset.distance_squared_to(iris_mark)<.36
			and mouth.distance_squared_to(mouth_mark)<.01):
		var limit:=.35/maxf(.5,scale_factor)
		var unchanged:=true
		for i in REST_MARKS.size():
			if still[i].distance_squared_to(d[REST_MARKS[i]])>limit*limit:
				unchanged=false
				break
		if unchanged:return true
	still.resize(REST_MARKS.size())
	for i in REST_MARKS.size():still[i]=d[REST_MARKS[i]]
	iris_mark=look.offset
	eyelid_mark=look.lids
	squint_mark=squint
	mouth_mark=mouth
	previous_worn=worn
	return false

func common_body(state:StringName,frame:float,variant:int,dt:float):
	match state:
		&"attack":rig.classic(clampi(variant,0,2)+1,frame)
		&"block":rig.classic(4,frame)
		&"cast":rig.classic(5,74.0*clampf(frame/78.0,0,1))
		&"power",&"powerup":
			var at:=64.0*clampf(frame/96.0,0,1)
			rig.classic(6,at)
			rig.side_pass(at)
		&"gather":
			var k:=Track.key(0,"brace","coil")
			k[Track.DROP]+=1.3*sin(face_frame*.085)
			k[Track.HEAD]+=.94*cos(face_frame*.085)
			rig.perform(k,frame)
		&"hurt":
			if vitals.braced_hit:vitals.resting(self)
			else:vitals.recoil(self,frame)
		&"die",&"revive":vitals.fall(self)
		_:
			if worn!=vitals.rested:
				if transition.is_empty():start_transition(.24)
				idle_time=0
				vitals.rested=worn
			if worn:
				idle_time=minf(30.,idle_time+dt*60.0)
				vitals.resting(self)
			else:relaxed_pose(dt)

func relaxed_pose(delta:float):
	if idle_time<=0.0:
		rig.flourish=next_flourish
		idle_lifted=false
	var length:float=FLOAT_LENGTH[rig.flourish]
	var end_tick:=336.+length-26.
	idle_time+=delta*60.
	if idle_time>=end_tick:
		idle_time=fmod(idle_time,end_tick)
		rig.flourish=next_flourish
		idle_lifted=false
		length=FLOAT_LENGTH[rig.flourish]
	if idle_time>=rig.LET_GO and not idle_lifted:
		# Interrupting a flight should not make her repeat it next time.
		float_index=(float_index+1)%FLOAT_ORDER.size()
		next_flourish=FLOAT_ORDER[float_index]
		idle_lifted=true
	var elapsed:=idle_time-rig.SPIN_START
	var tick:=idle_time
	if elapsed>=0.0:
		tick=rig.SPIN_START+minf(1.,elapsed/length)*26.+maxf(0.,elapsed-length)
	rig.classic(0,tick)

func card_body(toss):
	var tick:=play.tick
	match play.id:
		&"circles":rig.classic(5,tick)
		&"vibro":
			rig.classic(6,tick)
			rig.side_pass(tick)
		_:
			var k:=play.controls()
			var signal_strength:=smoothstep(0,.042,play.impact_age)*(1-smoothstep(.05,.21,play.impact_age))
			if play.id==&"auto_mod":
				var life:=Flights.Tablet.hands_up(tick)
				k[Track.HEAD]+=life*(2.5*sin(play.age*3.26)+10.0*smoothstep(1.16,1.52,play.age))
				k[Track.LEAN]+=life*2.4*sin(play.age*3.26)
				k[Track.WIND]+=life*3.3*sin(play.age*3.26-.9)
			elif not play.attack and play.cue!=0:
				k[Track.WIND]+=signal_strength*2.8
				k[Track.DROP]-=signal_strength*1.85
			if play.hold and tick>=play.track.contact:
				k[Track.DROP]+=sin(face_frame*.064)
				k[Track.HEAD]+=.8*cos(face_frame*.051)
			direction.pose(k)
			Footing.plan(play,k)
			rig.perform(k,tick)
			direction.apply(rig)
			Flights.place(rig,play.id,tick,play.beat,play.between,play.age)
			if play.id==&"overaim" and toss!=null and toss.visible and toss._launched and toss._caught_at<0:
				var p:Vector2=to_local(toss._point)
				var angle:float=(to_local(toss._point+Vector2.from_angle(toss._angle))-p).angle()
				var lift:=smoothstep(-.012,.046,toss._age-toss._launched_at)
				if toss._returning:
					lift*=smoothstep(0.0,.047,toss._duration-toss._elapsed)
				rig.detach(p,angle,0,lift,true)
	if rig.clip!=rig.CUSTOM:
		rig.foot("N",-24,0,0)
		rig.foot("F",27,0,0)

func weary():
	# Keep the feet and pen contacts intact. Breathing and a slight
	# downward head tilt distinguish the low-HP stance at combat scale.
	var weight:=1.0-rig.strength*.75
	rig.face_angle+=deg_to_rad((6.0+1.8*sin(face_frame*.084))*weight)
	rig.wind+=sin(face_frame*.094)*1.35*weight

func refine_face():
	laughing=0.0
	if worn and vitals.state not in [&"idle",&"hurt"]:
		mood.smile-=.61
		mood.jaw+=.16
		if not rig.afloat:look.lids*=.87
	if play.id==&"auto_mod":
		laughing=Flights.Tablet.joy(play.age,play.tick)
		var up:=Flights.Tablet.hands_up(play.tick)
		look.lids*=1.0-laughing
		mood.smile=lerpf(mood.smile,1.5,up)
		mood.width+=.16*up+.26*laughing
		mood.jaw=lerpf(mood.jaw,.86+.06*sin(12.0*play.age),laughing)
	if play.id==&"miss":
		var f:=play.tick
		var startle:=smoothstep(16,24,f)*(1.0-smoothstep(32,45,f))
		var wince:=smoothstep(33,37,f)*(1.0-smoothstep(39,47,f))
		var awkward:=smoothstep(26,36,f)*(1.0-smoothstep(60,77,f))
		mood.jaw=lerpf(mood.jaw,.54,startle)
		mood.width*=1.0-.37*startle-.15*awkward
		mood.smile=lerpf(mood.smile,-.31,maxf(startle,awkward))
		look.lids=lerpf(look.lids,1.04,startle)*(1.0-wince)
		look.highlight*=1.0-.55*awkward
	# A few held expressions, never a restart of the independent face clock.
	if play.active() and not rig.afloat and not play.attack:
		var offset:=play.tick-play.track.contact
		match play.id:
			&"break_section",&"camp_overtime",&"yuuaku_no_inori",&"composure":
				var rest:=smoothstep(-8,-2,offset)*(1.0-smoothstep(7,14,offset))
				look.lids*=1.0-rest
				mood.smile*=1.0-.34*rest
				mood.jaw+=.11*rest
			&"kyu_kurarin",&"heat_abnormal":
				var tired:=smoothstep(-9,1,offset)*(1.0-smoothstep(15,28,offset))
				mood.smile-=1.17*tired
				mood.jaw+=.1*tired
				look.lids*=1.0-tired*(.48+.46*smoothstep(3,9,offset))
			&"padoru",&"number_one",&"disco_prince":
				var glad:=smoothstep(-9,0,offset)*(1.0-smoothstep(8,18,offset))
				mood.smile+=.44*glad
				mood.jaw+=.15*glad
				mood.width+=.09*glad
				look.highlight+=.25*glad
	if hurt>0 and not (worn and vitals.state==&"hurt"):
		var wince:=smoothstep(.08,.28,hurt)
		mood.smile-=wince*1.42
		mood.jaw+=wince*.35
		if not rig.afloat:look.lids*=1.0-wince

func update_trail(delta:float):
	var writing:=play.active() and play.track.gaze=="tip" and not rig.is_open
	show_trail=gesture_fx and not rig.air_prop and (rig.afloat or writing or play.attack and not rig.is_open or rig.clip in [1,2,3,5])
	if play.id==&"auto_mod" and Flights.Tablet.writing(play.tick)>.0:show_trail=false
	if rig.stowed>.02:show_trail=false
	if not show_trail:
		tip_history.clear()
		return
	trail_age+=delta
	if delta>0 and trail_age<.014:return
	trail_age=0
	if not tip_history.is_empty():
		var travel:float=tip_history[-1].distance_to(d.nib)
		if travel>120 or travel<1.0:tip_history.clear()
	tip_history.append(d.nib)
	while tip_history.size()>(7 if writing or rig.clip==5 else 4):tip_history.remove_at(0)

func pen():
	super.pen()
	if play.active():direction.draw_middle(self)

func _draw():
	if gesture_fx and relay.running and not d.is_empty():relay.draw_cue(self)
	var marked:=gesture_fx and play.active() and not d.is_empty()
	if marked:
		Ink.under(self)
		brush.draw(self)
		direction.draw_back(self)
	super._draw()
	if not play.active() and gesture_fx:
		if vitals.state==&"block":Direction.Guard.parry(self,rig.t-19,false)
		vitals.details(self)
	if not marked and gesture_fx and rig.afloat and rig.clip==0 and not worn and transition.is_empty():
		var glimmer:float=rig.rise*rig.opened
		var nib:Vector2=d.nib
		var pulse:=sin(face_frame*.103)
		if rig.flourish==3 and glimmer>.95:
			var phase:=TAU*smoothstep(rig.SPIN_START,rig.SPIN_END,rig.t)
			var ripple:=smoothstep(.43,1.,absf(sin(phase)))
			var at:=nib+Vector2(0,3.)
			draw_set_transform(at,0,Vector2(1,.34))
			draw_arc(Vector2.ZERO,6.+10*ripple,0,TAU,28,Color(Ink.BLUE,.68*ripple),1.8,true)
			draw_set_transform(Vector2.ZERO)
		Ink.diamond(self,nib,glimmer*(2.7+.7*pulse),glimmer*.88,Ink.ROSE)
	if marked:
		Ink.front(self)
		direction.draw_front(self)
