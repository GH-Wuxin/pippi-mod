extends Node2D
# Drive the production battle rig through the same methods used by the C# entry
# points. The preview supplies a deterministic example monster layout and tempo.
const Rig=preload("res://Pippi/scenes/creature_visuals/pippi_battle_rig.gd")
const Deck=preload("res://example_deck.gd")
const Catalog=preload("res://Pippi/scenes/creature_visuals/performer/catalog.gd")
const Flights=preload("res://Pippi/scenes/creature_visuals/performer/flights.gd")
var body:=Rig.new()
var actor:Rig.Stylus.Performer
var mark:=Node2D.new()
var other_mark:=Node2D.new()
var receiver:Node2D
var key:StringName
var row:Array
var light:=false
var plus:=false
var rate:=1.0
var frame:=-1
var fps:=60
var next_hit:=1.0
var lead:=.41
var interval:=.41
var now:=0.0
var sent:=0
var count:=0
var token:=0
var dose:=0
var last_beat:=-10.0
var last_point:=Vector2.INF
var target:=Vector2(292,-174)
var bounce:=Vector2(462,-124)
var solo:=false
var finish_at:=INF
var done:=false
var style:=0
var series:=false
var spread:=false
var launch_next:=INF
var delayed:=false
var choice:=0
var ticks:=[]
var fixed_target:=false
var mobile:=false
var reached_end:=false
var mode:=""
var decorated:=false
var force_phase:=-1
var step_time:=1.0/60.0

func _ready():
	add_child(body)
	body.set_process(false)
	body._animator.callback_mode_process=AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	add_child(mark)
	add_child(other_mark)
	actor=body._player
	body._cosmetic_rng.seed=2146
	body._attack_variant=-1
	body._process(0.0)

func start(id:StringName,opts:PackedStringArray=PackedStringArray()):
	key=id
	row=Deck.CARDS[key]
	light="light" in opts
	plus="plus" in opts
	solo="solo" in opts
	body.set_low_health("worn" in opts)
	rate=2.25 if "instant" in opts else (1.55 if "fast" in opts else 1.0)
	fps=30 if "30" in opts else (120 if "120" in opts else 60)
	step_time=1.0/fps
	body.set_meta("pippi_motion_rate",rate)
	actor.gesture_fx="clean" not in opts
	now=0.0
	frame=0
	ticks.clear()
	done=false
	sent=0
	dose=0
	style=int(row[1])
	count=int(row[4])
	mobile="mobile" in opts
	fixed_target=row[5]=="AnyEnemy" or row[5]=="AnyAlly"
	# Use the unmodified opening state. Extra echoes and dynamic energy
	# payments in the real game are driven by its command callbacks.
	if key=="repeat_slider":count=2 if light else (5 if plus else 4)
	if key=="finger_switch":count=2 if light else 3
	if key=="stream":count=4 if light else (6 if plus else 5)
	if key=="touch_device_mod":count=(4 if light else 3)+(1 if plus else 0)
	if key=="the_big_black":count=(9 if plus else 7) if light else (20 if plus else 15)
	if key=="bassdrop_freaks" and light:count=3
	if key=="operation_zenithfall" and light:count=2
	if key=="combo" and light:count=1
	if key in ["combo_x2","through_the_fire_and_flames"] and light:
		style=0
		fixed_target=false
		count=0
	if key=="overaim":count=1
	if key=="flashlight_mod":count=0
	lead=.46 if style in [1,2,8,12,13,18] else (.36 if style in [4,15,21] else .41)
	interval=.2+(.055 if count>=13 else (.09 if count>=9 else (.125 if count>=6 else (.16 if style in [15,21] else .21))))
	if style==10:lead=.25
	if style in [5,6,7,23]:lead=.34
	if rate>1.0:
		lead=minf(.27,lead*.55)*rate
		interval=(.065 if rate>2.0 else .1)*rate
	if "single" in opts or "single"==mode:count=1
	if "dense" in opts and style not in [0,3,10]:count=15
	if "nohits" in opts:count=0
	series=key in ["touch_device_mod","side_to_side","combo_x2"] and count>1 and not "dense" in opts
	spread=row[5]=="AllEnemies" and key!=&"side_to_side"
	launch_next=INF
	delayed="pause" in opts
	if "close" in opts:target=Vector2(140,-138)
	if "far" in opts:target=Vector2(635,-210)
	mark.position=target
	other_mark.position=target+Vector2(85,75)
	receiver=mark
	last_beat=-10.0
	last_point=Vector2.INF
	finish_at=INF
	next_hit=lead
	reached_end=false
	body.begin_card_motion(key,light,plus,mark.global_position,not spread,mark if fixed_target else null)
	body.set_card_visual_context(key,50 if "lowcombo" in opts else 153,9 if "largeparty" in opts else 3,0 if "empty" in opts else 5,0 if "empty" in opts else 5)
	if key==&"kyouran_hey_kids":body.set_visual_change("same" not in opts)
	if style:
		if force_phase>=0:
			body._attack_variant=-1
			body._cosmetic_rng.seed=force_phase
		if style==6:
			body.open_touch_tablet(count).set_process(false)
		if delayed:
			launch_next=2.6
			next_hit=INF
		else:
			begin_wave()
			if key==&"strike_pippi":
				for index in 3:
					if "take"+str(index) in opts:
						actor.play.variant=index
						actor.play.track=Catalog.strike(index)
		if count==0:finish_at=.195
	elif row[2]:
		token=body.begin_skill(row[2])
		finish_at=.68 if "pause" not in opts else 2.8
		if key==&"auto_mod":
			finish_at=8.5 if "pause" in opts else (2.56 if light else 3.24)
	elif row[3]:
		body.begin_power_card(row[3])
	decorated="paint" in opts
	step(0)

func begin_wave():
	receiver=other_mark if series and key!=&"combo_x2" and sent%2 else mark
	var focus:=series or fixed_target
	body.continue_card_motion(key,light,plus,receiver.global_position if focus else Vector2.INF,receiver if focus else null,not spread)
	token=body.begin_signature(style,18 if key=="pen_pry" else sent)
	if style not in [5,6,7,10,23]:
		body.time_signature(token,lead,interval,1 if series else maxi(count,1))
	if launch_next<INF:next_hit=now+lead
	launch_next=INF

func decorate():
	body.paint_body(Vector4(.55,.1,.4,.2),Vector2(.5,.21),now,Vector3(.48,.05,.52))
	body.set_nightcore_headphones(.96,sin(now)*.1)
	body.set_combo_clasp(1,.03)
	body.set_rest_guard(.6,.1,now,1)

func hit():
	last_beat=now
	var pos:=receiver.position if series or fixed_target else target
	if not fixed_target and key in ["a_fool_moon_night","stream_attack","reupload","mmmmmmm"]:
		pos+=Vector2(50.0*sin(sent*3.5),69*cos(sent*2.4))
	last_point=pos
	if key=="overaim":
		body.queue_stylus_impact(token,to_global(pos),sent)
		body.finish_signature(token)
		if not solo:body.queue_stylus_impact(0,to_global(bounce),0)
		body.release_traveling_stylus(solo and light)
		done=true
	else:
		body.strike_signature(token,to_global(pos),sent)
		if spread:
			body.strike_signature(token,to_global(pos+Vector2(76,60)),sent)
	sent+=1
	if sent==count:
		finish_at=now+.18
		if style==6:body._touch_tablet.stow()
	if series and sent<count:
		body.finish_signature(token)
		next_hit=INF
		launch_next=now+(1.75 if delayed else .2)
	else:next_hit+=interval

func step(dt:float):
	var old:=now
	now+=dt*rate
	if dt>0:frame+=1
	if mobile:
		mark.position=target+Vector2(32*sin(now*4.0),43*cos(now*3.0))
		other_mark.position=target+Vector2(78-24*cos(now*4.4),81-47*sin(now*3.1))
	if not done:
		if style:
			if now>=launch_next:begin_wave()
			while next_hit<=now+.000001 and sent<count:hit()
			if now>=finish_at and not done:
				body.finish_signature(token)
				done=true
		elif row[2]:
			if key==&"auto_mod":
				if now>=.4 and floori((now-.4)/.62)>floori((old-.4)/.62) and now<finish_at:
					body.beat_skill(token,Rig.SkillPoses.Cue.QUEUE)
			else:
				if now>=.29 and old<.29:body.beat_skill(token,1)
				if now>=.5 and old<.5:body.beat_skill(token,3)
			if now>=finish_at:
				body.finish_skill(token)
				done=true
	body._animator.advance(dt)
	body._process(dt)
	if is_instance_valid(body._touch_tablet):body._touch_tablet._process(dt)
	if decorated:decorate()
	if not actor.play.active():reached_end=true

func advance():
	step(step_time)

func detach_pen()->bool:
	return actor.rig.afloat or actor.rig.air_prop

func current_mark()->Vector2:
	return actor.look.pen_local if detach_pen() else actor.look.target_local

func end()->bool:
	return not actor.play.active() and not body._tossed_stylus.visible and actor.transition.is_empty() and (done or not style)

func finish():
	for i in 1200:
		if end():return
		advance()
	assert(false,"Motion did not complete "+key)
