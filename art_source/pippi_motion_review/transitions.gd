extends RefCounted

const Sim=preload("res://simulation.gd")
const Anatomy=preload("res://anatomy.gd")
const Eyes=preload("res://Pippi/scenes/creature_visuals/performer/attention.gd")
const MARKS=["head","neck","wristN","elbowN","handN","elbowF","wristF","handF","ankleN","ankleF","tail","nib"]
const RECEIVERS=["pen_defense","stream","overaim","miss","hand_speed","spun_out_mod","cinema_mod","repeat_slider","warmup","yomi_yori","strike_pippi","flashlight_mod"]
var errors:=[]
var results:={}
var total:=0
var joins:=0
var interrupted:=0

func check_frame(s:Sim,r:Dictionary,label:String,old:Dictionary):
	var a:=s.actor
	var p:=a.rig
	var d:=a.d
	total+=1
	var external:=s.body._tossed_stylus
	var away:bool=external.visible and external._launched and external._caught_at<0.0
	if away!=p.air_prop:errors.append(label+" pen visibility at "+str(s.frame))
	if away:
		var center:Vector2=d.tail.lerp(d.nib,.5)
		Anatomy.record(r,"external",center.distance_to(a.to_local(external._point)),s.frame)
	var eye:Vector2=d.neck+Eyes.EYE_MID.rotated(p.face_angle)
	for point in [eye+Vector2(-11.6,-.4).rotated(p.face_angle),eye+Vector2(12,1.2).rotated(p.face_angle)]:
		Anatomy.record(r,"eye",maxf(0,15.0-Anatomy.pt_segment_dist(point,d.tail,d.nib)),s.frame)
	if p.afloat:
		if not a.look.fixation.is_finite():errors.append(label+" missing gaze")
		Anatomy.record(r,"gaze",Anatomy.pt_segment_dist(a.look.fixation,d.tail,d.nib),s.frame)
	else:
		if a.play.active() and a.play.attack:
			Anatomy.record(r,"gaze",a.look.fixation.distance_to(a.resolve_target()),s.frame)
		var n:Vector2=d.tail.lerp(d.nib,p.pivot/p.LENGTH)
		Anatomy.record(r,"grip",n.distance_to(d.handN),s.frame)
		if not p.is_open:
			var f:Vector2=d.tail.lerp(d.nib,(p.pivot+p.support)/p.LENGTH)
			Anatomy.record(r,"support",f.distance_to(d.handF),s.frame)
	var dir:Vector2=d.nib-d.tail
	Anatomy.record(r,"length",absf(dir.length()-p.projection*p.LENGTH),s.frame)
	for side in ["N","F"]:
		Anatomy.record(r,"upper",d["elbow"+side].distance_to(d["shoulder"+side]),s.frame)
		Anatomy.record(r,"fore",d["elbow"+side].distance_to(d["hand"+side]),s.frame)
	for part in MARKS:
		if not d[part].is_finite():errors.append(label+" "+part)
		var distance:float=old[part].distance_to(d[part])
		if s.frame==0:Anatomy.record(r,"entry_"+part,distance,s.frame)
		Anatomy.record(r,"step_"+part,distance,s.frame)
	if a.play.active() and a.play.id!=s.key:errors.append(label+" stale score")

func verify(r:Dictionary,label:String):
	for key in ["external","length","gaze","grip","support","entry_head","entry_handN","entry_tail","entry_nib"]:
		if r.get(key,[0])[0]>.06:errors.append("%s %s=%.2f"%[label,key,r[key][0]])
	results[label]=r

func run(root:Node,cards:PackedStringArray,opts:PackedStringArray,out:String)->bool:
	var idx:=0
	for key in cards:
		var idle:bool=key=="strike_pippi"
		var flight:bool=Sim.Flights.SPANS.has(key) or key=="overaim"
		var reps:=12 if idle or flight else 1
		for variant in reps:
			var s:=Sim.new()
			s.scale=Vector2.ONE*[.56,1.0,1.46][variant%3]
			s.position=Vector2(286,423)
			root.add_child(s)
			if idle:
				s.actor.idle_time=214.5+variant*4.0
				s.body._process(0)
			else:
				s.start(key,opts)
				for frame in 600:
					if flight:
						if s.actor.rig.afloat and (key=="overaim" and frame>=int((.365+.031*variant)/s.rate*s.fps) or key!="overaim" and s.actor.play.tick>=Sim.Flights.SPANS[key][0]+1.0+.9*variant):break
					elif s.actor.play.active() and s.actor.play.tick>=s.actor.play.track.contact:break
					if s.end():break
					s.advance()
			if s.actor.rig.afloat:interrupted+=1
			var next_key:String=RECEIVERS[variant if reps>1 else idx%RECEIVERS.size()]
			var label:="%s/%02d/%s"%["idle" if idle else key,variant,next_key]
			var prior:=s.actor.d.duplicate()
			var r:={}
			# Only the owner of Auto may end the held passage. Test a new
			# manual action as soon as the queue finishes, before catch.
			if key==&"auto_mod" and s.body.is_auto_active():
				s.body.finish_skill(s.token)
			s.start(next_key,opts)
			joins+=1
			for f in 70:
				check_frame(s,r,label,prior)
				prior=s.actor.d.duplicate()
				if f>=12 and s.actor.transition.is_empty():break
				s.advance()
			verify(r,label)
			s.finish()
			if s.body._seat_support.visible or s.body._skill_seat.visible:
				errors.append(label+" stale chair")
			s.free()
		idx+=1
	# Repeated auto-play before the previous blend has completed.
	var relay:=Sim.new()
	root.add_child(relay)
	var i:=0
	for key in cards:
		var before:=relay.actor.d.duplicate()
		var label:="rapid/%03d/%s"%[i,key]
		if relay.body.is_auto_active():relay.body.finish_skill(relay.token)
		relay.start(key,opts)
		joins+=1
		var r:={}
		for frame in 3+i%16:
			check_frame(relay,r,label,before)
			before=relay.actor.d.duplicate()
			relay.advance()
		verify(r,label)
		i+=1
	relay.finish()
	relay.free()
	var tag:="all" if cards.size()==157 else cards[0]
	var f:=FileAccess.open(out+"/reports/joins-"+tag+"-"+",".join(opts)+".json",FileAccess.WRITE)
	f.store_string(JSON.stringify({"metrics":results,"errors":errors,"frames":total,"joins":joins,"air":interrupted}))
	f.close()
	print("%d transitions / %d frames including %d airborne handoffs. %d errors. "%[joins,total,interrupted,errors.size()],errors.slice(0,6))
	return errors.is_empty()
