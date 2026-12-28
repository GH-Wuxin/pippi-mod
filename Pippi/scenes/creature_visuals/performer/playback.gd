extends RefCounted

const Catalog=preload("res://Pippi/scenes/creature_visuals/performer/catalog.gd")
const Track=Catalog.Track
const Flights=preload("res://Pippi/scenes/creature_visuals/performer/flights.gd")
const TICKS=60.0
# Travel is additive to the planted, rolling and raised feet in the score.
# Leave precision taps grounded. Only full-body steps displace the root.
const TRAVEL={
	"full_screen_jump":Vector3(79,44,.145),"side_to_side":Vector3(38,12,.19),
	"yomi_yori":Vector3(93,26,.172),"first_storm":Vector3(42,43,.17),
	"kyouran_hey_kids":Vector3(22,13,.13),"bassdrop_freaks":Vector3(31,30,.09),
	"gumbarlzo":Vector3(35,22,.17),"operation_zenithfall":Vector3(35,30,.10)
}
var id:StringName=&""
var track:Track
var light:=false
var plus:=false
var attack:=false
var variant:=0
var age:=0.0
var tick:=0.0
var beat:=-1
var between:=0.0
var total:=1
var spacing:=.32
var since:=0.0
var impact_age:=1.0
var cue:=0
var auto_cards:=0
var lead:=.34
var waiting:=false
var ended:=false
var signature:=0
var clock_at_start:=0.0
var first_key:=0.0
var hold:=false
var windup_started:=false
var combo_before:=0
var participants:=1
var cards_in_hand:=0
var changed_song:=false
var guard_layers:=0
var recoverable:=0
var step_offset:=0
var wave_entry:=PackedFloat32Array()
var fresh_hit:=false
var known_next:=false
var point:=Vector2.INF
var origin:=Vector2.INF
var target:WeakRef
var local_at:=Vector2.ZERO
var allow_redirect:=true
var last_toss_frame:=0.0

func begin(card:StringName,mode:bool,upgraded:bool,at:Vector2,anchor:CanvasItem=null):
	id=card
	track=Catalog.score(card,mode)
	light=mode
	plus=upgraded
	attack=Catalog.attack(card) and not (mode and card in [&"combo_x2",&"kiai_time",&"aim_lock"])
	beat=-1
	tick=0
	age=0
	between=0
	total=1
	spacing=.32
	since=0
	impact_age=1
	cue=0
	auto_cards=0
	lead=.34
	waiting=false
	ended=false
	variant=0
	signature=0
	first_key=0
	clock_at_start=0
	hold=false
	# Light's fire chart removes HP directly. There is no AttackCommand
	# to unlock the score. Keep the attack gaze and the pen trail.
	windup_started=mode and card==&"through_the_fire_and_flames"
	combo_before=0
	participants=1
	cards_in_hand=0
	changed_song=false
	guard_layers=0
	recoverable=0
	step_offset=0
	wave_entry.clear()
	fresh_hit=false
	known_next=false
	origin=at
	allow_redirect=true
	last_toss_frame=0.0
	follow(at,anchor)

func follow(at:Vector2,anchor:CanvasItem=null):
	point=at
	target=null
	if is_instance_valid(anchor) and at.is_finite():
		target=weakref(anchor)
		local_at=anchor.get_global_transform().affine_inverse()*at

func target_point()->Vector2:
	if target!=null:
		var node:CanvasItem=target.get_ref()
		if is_instance_valid(node) and node.is_inside_tree() and not node.is_queued_for_deletion():
			point=node.get_global_transform()*local_at
		else:target=null
	return point

func start_signature(token:int,choice:int):
	if track==null:return
	if beat>=0:
		wave_entry=controls()
		first_key=tick
		lead=.34
		total=maxi(total,beat+2)
		known_next=true
		since=0.0
	else:
		first_key=minf(tick,track.contact)
	signature=token
	variant=choice
	if id==&"strike_pippi":track=Catalog.strike(choice)
	waiting=true
	windup_started=true
	clock_at_start=age
	ended=false

func schedule(token:int,delay:float,interval:float,count:int):
	if token!=signature or track==null:return
	lead=maxf(.06,delay)
	spacing=maxf(.062,interval)
	total=maxi(beat+1+count,1)
	known_next=total>beat+1

func contact(token:int,at:Vector2):
	if track==null or token!=signature:return
	beat+=1
	waiting=false
	fresh_hit=true
	wave_entry.clear()
	since=0.0
	between=0.0
	impact_age=0.0
	known_next=total>beat+1
	tick=track.contact
	if allow_redirect and at.is_finite():
		# Retain tracking for the selected opponent. A random contact may
		# point to a different receiver than the wind-up did.
		if target!=null and target_point().distance_to(at)>44.0:target=null
		point=at

func finish_signature(token:int):
	if token==signature and track!=null:
		ended=true
		if known_next:
			since=0
			between=0
		known_next=false
		waiting=false
		wave_entry.clear()

func pulse(kind:int):
	if track==null:return
	cue=kind
	impact_age=0.0

func active()->bool:
	return track!=null

func flies()->bool:
	return id==&"overaim" or Flights.SPANS.has(id)

func step_for(phase:int)->Vector3:
	if phase>0 or beat>=0:return Vector3.ZERO
	return TRAVEL.get(id,Vector3.ZERO)

func clear():
	track=null
	attack=false
	id=&""
	target=null
	signature=0
	hold=false
	wave_entry.clear()

func advance(delta:float,toss=null):
	if track==null:return
	age+=delta
	since+=delta
	impact_age+=delta
	var old:=tick
	if id==&"overaim" and toss!=null and toss.visible:
		tick=toss_frame(toss)
		last_toss_frame=tick
	elif id==&"overaim" and last_toss_frame>0.0:
		tick+=delta*TICKS
	elif not wave_entry.is_empty():
		between=clampf((age-clock_at_start)/lead,0,1)
		tick=lerpf(first_key,track.contact,between)
	elif beat>=0 and signature!=0:
		if fresh_hit:
			since=0
			fresh_hit=false
		if known_next and not ended:
			tick=track.contact
			between=clampf(since/spacing,0.0,1.0)
		else:
			tick=track.contact+since*TICKS
	elif waiting:
		# Attacks triggered after choosing or exhausting cards can wait
		# longer than the initial anticipation.
		var progress:=clampf((age-clock_at_start)/lead,0.0,1.0)
		tick=lerpf(first_key,track.contact,progress)
	elif attack and not windup_started and id!=&"multiplayer":
		# A choice or an auto-play can delay the attack. Rest after a short
		# anticipation. ResumePose restarts it when a target is ready.
		# Never send the pen out twice while the player is choosing.
		var warm:=minf(track.contact*.30,7.0)
		tick=minf(age*TICKS,warm)*(1.0-smoothstep(.91,1.18,age))
		if age>=1.18:
			clear()
			return
	else:
		tick+=delta*TICKS
	if hold:tick=minf(tick,track.contact+5.0)
	if old<track.contact and tick>=track.contact and signature==0:impact_age=0.0
	if tick>=track.duration:
		clear()

func toss_frame(toss)->float:
	if not toss._launched:
		# Shift weight forward while the damage commands are resolving.
		# Only the final extension waits for the end of the queue.
		if toss._release_at<0:return prepare_throw(toss._age)
		var begin:float=toss._release_at-toss.THROW_SWING
		var u:=clampf(inverse_lerp(begin,toss._release_at,toss._age),0,1)
		return lerpf(prepare_throw(begin),20.0,u*(1.6-.6*u))
	if toss._caught_at>=0.0:
		return 43.0+maxf(0,toss._age-toss._caught_at)*TICKS
	if toss._returning:
		return lerpf(32.0,43.0,smoothstep(0,.92,toss._elapsed/toss._duration))
	return 20.0+12.0*smoothstep(0,.225,toss._age-toss._launched_at)

static func prepare_throw(seconds:float)->float:
	return minf(16.0,seconds*66.0)

func controls()->PackedFloat32Array:
	if beat<0:return track.sample(tick)
	var index:=beat+step_offset
	if not wave_entry.is_empty():return track.repeat(index,between,wave_entry)
	if known_next and not ended:return track.repeat(index,between)
	return track.after_hit(tick,index)
