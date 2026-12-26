extends RefCounted
const Sim=preload("res://simulation.gd")
const K=preload("res://Pippi/scenes/creature_visuals/performer/inputs.gd")
const Eyes=preload("res://Pippi/scenes/creature_visuals/performer/attention.gd")
const Poses=preload("res://Pippi/scenes/creature_visuals/performer/stances.gd")

static func pt_segment_dist(p:Vector2,a:Vector2,b:Vector2)->float:
	return Geometry2D.get_closest_point_to_segment(p,a,b).distance_to(p)

static func record(r:Dictionary,metric:String,value:float,frame:int):
	if not r.has(metric) or r[metric][0]<value:r[metric]=[value,frame]

static func check(root:Node,cards:PackedStringArray,options:PackedStringArray,out:String)->bool:
	var data:={}
	var errors:=[]
	var frame_count:=0
	var taps:=0
	var grid:={}
	var caught:=0
	var flown:=0
	var elapsed:=Time.get_ticks_usec()
	for id in cards:
		var s:=Sim.new()
		root.add_child(s)
		s.start(id,options)
		var a:=s.actor
		var p:=a.rig
		var last:Dictionary={}
		var r:Dictionary={}
		var prev_angle:=0.0
		var prev_shoulder:=0.0
		var prev_turn:=0.0
		var prev_pen:=Vector2.ZERO
		var key_down:=-1
		var presses:=[]
		var auto_drawing:=false
		var last_air:=false
		var prev_wrist:=Vector2.ZERO
		var prev_pen_est:=Vector2.ZERO
		var prev_gaze:=Vector2.ZERO
		var found_contact:=false
		var planted:=id not in a.Footing.MOBILE and id not in ["jump","mod_form","number_one","ascension_to_heaven"]
		var shoes:Dictionary={}
		var steps:=PackedStringArray()
		var first_hit:=false
		for frame in 1800:
			frame_count+=1
			var d:=a.d
			# Check the drawn curves, not just the jaw parameter. In this face atlas
			# the eye and cheek layer ends at 318, with the chin below 360.
			var upper_lip:=PackedVector2Array()
			var lower_lip:=PackedVector2Array()
			a.lip_contours(upper_lip,lower_lip)
			var highest:=INF
			var lowest:=-INF
			for i in upper_lip.size():
				highest=minf(highest,upper_lip[i].y)
				lowest=maxf(lowest,lower_lip[i].y)
			record(r,"lip_height",384-highest,frame)
			record(r,"chin",lowest,frame)
			if id=="pp_rework" and a.play.active() and a.play.tick>=20 and a.play.tick<=47 and a.hurt<=0:
				var cost:Vector2=a.direction.props.cost_marker(0,(d.handN+d.handF)*.5)
				record(r,"shuffle_gaze",a.look.fixation.distance_to(cost),frame)
				record(r,"shuffle_eyes",1-a.look.lids,frame)
			if id in ["mod_form","slash_alt"]:
				var soles:=Geometry2D.get_closest_points_between_segments(d.ankleN,d.toeN,d.ankleF,d.toeF)
				record(r,"shoe_overlap",maxf(0,25-soles[0].distance_to(soles[1])),frame)
				for side in ["N","F"]:
					var shin:Vector2=d["ankle"+side]-d["knee"+side]
					var thigh:Vector2=d["knee"+side]-d["hip"+side]
					var shoe:Vector2=d["toe"+side]-d["ankle"+side]
					record(r,"knee_turn",absf(rad_to_deg(thigh.angle_to(shin))),frame)
					record(r,"shoe_turn",absf(rad_to_deg(Vector2(20,18).angle_to(shoe))),frame)
			if planted:
				for shoe in ["ankleN","toeN","ankleF","toeF"]:
					var pt:Vector2=a.to_global(d[shoe])
					if not shoes.has(shoe):shoes[shoe]=pt
					if id=="slash_alt":
						var displacement:Vector2=pt-shoes[shoe]
						record(r,"pedal_drift",absf(displacement.x),frame)
						record(r,"pedal_lift",absf(d.ankleN.y-d.ankleF.y),frame)
						record(r,"pedal_height",-displacement.y,frame)
						record(r,"pedal_sink",displacement.y,frame)
					else:record(r,"shoe",pt.distance_to(shoes[shoe]),frame)
				if id=="slash_alt" and a.play.active() and a.direction.weight>.94:
					var gap:float=d.ankleN.y-d.ankleF.y
					if absf(gap)>5:
						var down:="N" if gap>0 else "F"
						if steps.is_empty() or steps[-1]!=down:steps.append(down)
			if not first_hit and a.play.active() and a.play.beat>=0:
				first_hit=true
				if (id in ["high_ar","hard_rock_mod","jump","stream","the_big_black"] or id=="strike_pippi" and a.play.variant!=2) and (p.release<.99 or p.afloat):
					errors.append(id+" needs a single grip")
				if (id=="cross_screen" or id=="strike_pippi" and a.play.variant==2) and p.is_open:
					errors.append(id+" needs a double grip")
			var eye:Vector2=d.neck+Eyes.EYE_MID.rotated(p.face_angle)
			var left:Vector2=eye+Vector2(-11.6,-.4).rotated(p.face_angle)
			var right:Vector2=eye+Vector2(12,1.2).rotated(p.face_angle)
			var gaze:=a.look.offset
			var pen_dir:Vector2=d.nib-d.tail
			var pen:Vector2=d.tail.lerp(d.nib,.5)
			var angle:=pen_dir.angle()
			var bar:Vector2=d.tail.lerp(d.nib,p.pivot/p.LENGTH)
			var second:Vector2=d.tail.lerp(d.nib,(p.pivot+p.support)/p.LENGTH)
			var wrist:Vector2=d.wristN
			if not found_contact and a.play.active() and a.play.tick>=a.play.track.contact-.1:
				found_contact=true
				var snapshot:=[]
				for pt in [d.head,d.handN,d.handF,d.nib,d.toeN,d.toeF]:
					snapshot.append(roundi(pt.x))
					snapshot.append(roundi(pt.y))
				grid[id]=snapshot
			if a.play.active() and p.afloat:
				var offset:=a.look.fixation
				record(r,"gaze_err",pt_segment_dist(offset,d.tail,d.nib),frame)
				if id==&"repeat_slider" and a.play.tick>=18 and a.play.tick<=27 and a.transition.is_empty():
					var phase:=Sim.Flights.slider_progress(a.play.tick,a.play.beat,a.play.between)
					record(r,"nib_lock",d.nib.distance_to(Sim.Flights.slider(phase)),frame)
					record(r,"gaze_err",offset.distance_to(d.nib),frame)
				if not last_air:
					flown+=1
					record(r,"release",bar.distance_to(d.handN),frame)
				if s.body._tossed_stylus.visible and p.air_prop:
					record(r,"throw",s.body._tossed_stylus._point.distance_to(a.to_global(pen)),frame)
			elif a.play.attack and a.play.active():
				record(r,"gaze_err",a.look.fixation.distance_to(a.resolve_target()),frame)
				if s.series and a.play.allow_redirect and a.play.waiting:
					record(r,"receiver",a.to_global(a.look.fixation).distance_to(s.receiver.global_position),frame)
			if id==&"touch_device_mod" and is_instance_valid(s.body._touch_tablet):
				var screen:=s.body._touch_tablet
				var fixed:=K.TOUCH[0].lerp(K.TOUCH[1],.5)+Vector2(10,0)
				record(r,"screen",screen._plate.distance_to(fixed+s.body._footwork.offset),frame)
				if a.inputs.channel>=0 and a.play.beat>=0 and a.play.impact_age<.0167:
					record(r,"touch",a.to_global(a.inputs.fingertip(p)).distance_to(screen.to_global(screen._pad)),frame)
			if not p.afloat:
				if last_air:
					caught+=1
					record(r,"catch",prev_pen_est.distance_to(last.handN),frame)
				record(r,"lock",bar.distance_to(d.handN),frame)
				if p.release<.02:record(r,"grip",second.distance_to(d.handF),frame)
			if a.inputs.channel>=0:
				if a.inputs.channel!=key_down:
					presses.append(a.inputs.channel)
					taps+=1
				record(r,"pad",a.inputs.fingertip(p).distance_to(a.inputs.goal),frame)
			if id==&"auto_mod" and a.play.active() and a.play.tick>=21 and a.play.tick<=42:
				record(r,"nib_lock",d.nib.distance_to(Sim.Flights.Tablet.pen_path(a.play.age)),frame)
				record(r,"gaze_err",a.look.fixation.distance_to(d.nib),frame)
				if a.play.tick>=30 and a.play.tick<=36 and p.palms>.99:
					auto_drawing=true
			key_down=a.inputs.channel
			for point:Vector2 in [left,right]:
				record(r,"eye_pen",maxf(0,15.0-pt_segment_dist(point,d.tail,d.nib)),frame)
				record(r,"eye_arm",maxf(0,12.0-pt_segment_dist(point,d.elbowN,d.handN)),frame)
			for side in ["N","F"]:
				var arm:Vector2=d["elbow"+side]-d["shoulder"+side]
				var fore:Vector2=d["hand"+side]-d["elbow"+side]
				record(r,"upper",arm.length(),frame)
				record(r,"fore",fore.length(),frame)
				record(r,"arm_zero",maxf(0.0,11-arm.length()),frame)
				record(r,"fore_zero",maxf(0.0,11-fore.length()),frame)
				if id=="tsukinami" and s.light and p.stowed>.998:
					var lower:Vector2=d["wrist"+side]-d["elbow"+side]
					var palm:Vector2=d["hand"+side]-d["wrist"+side]
					record(r,"wrath_forearm_shortfall",maxf(0.0,16.0-lower.length()),frame)
					record(r,"wrath_wrist_angle",absf(rad_to_deg(lower.angle_to(palm))),frame)
				var length:float=d["hip"+side].distance_to(d["knee"+side])
				var shin:float=d["knee"+side].distance_to(d["ankle"+side])
				record(r,"leg",maxf(length,shin),frame)
				if not p.afloat and (side=="N" or not p.is_open) and fore.length()>10:
					var delta:float=pt_segment_dist(d["elbow"+side],d.tail,d.nib)
					record(r,"parallel_"+side,maxf(0,8.0-delta),frame)
				if not last.is_empty():
					record(r,"hand",d["hand"+side].distance_to(last["hand"+side]),frame)
					record(r,"elbow",d["elbow"+side].distance_to(last["elbow"+side]),frame)
			if not p.afloat:
				var touch:float=pt_segment_dist(d.handF,d.tail,d.nib)
				if p.release>.90 and not p.front_hand:
					record(r,"free",maxf(0.0,8.5-touch),frame)
			if not last.is_empty():
				record(r,"pen_angle",absf(rad_to_deg(angle_difference(prev_angle,angle))),frame)
				if not last_air and not p.afloat:record(r,"held_angle",absf(rad_to_deg(angle_difference(prev_angle,angle))),frame)
				record(r,"head",d.head.distance_to(last.head),frame)
				record(r,"gaze_step",prev_gaze.distance_to(gaze),frame)
				record(r,"wrist_step",prev_wrist.distance_to(wrist),frame)
				record(r,"turn_step",absf(prev_turn-p.rim_turn),frame)
				record(r,"pen",prev_pen.distance_to(pen),frame)
				var arm_now:Vector2=d.elbowN-d.shoulderN
				record(r,"sleeve",absf(rad_to_deg(angle_difference(prev_shoulder,arm_now.angle()))),frame)
			prev_shoulder=Vector2(d.elbowN-d.shoulderN).angle()
			prev_turn=p.rim_turn
			prev_wrist=wrist
			prev_gaze=gaze
			prev_pen=pen
			prev_pen_est=bar
			prev_angle=angle
			last=d.duplicate()
			last_air=p.afloat
			if s.end():break
			s.advance()
		if r.lip_height[0]>60 or r.chin[0]>358:errors.append(id+" mouth outside jaw area")
		if r.has("shuffle_gaze") and (r.shuffle_gaze[0]>.01 or r.shuffle_eyes[0]>.25):
			errors.append(id+" lost the moving cost marker")
		if r.has("wrath_wrist_angle") and (r.wrath_forearm_shortfall[0]>.01 or r.wrath_wrist_angle[0]>25):
			errors.append(id+" collapsed forearm or bent wrist during Wrath")
		if id=="slash_alt":
			r.steps=steps
			if steps.size()<3 or r.pedal_drift[0]>.025 or r.pedal_sink[0]>.025 or r.pedal_lift[0]>10.01 or r.pedal_lift[0]<9.5 or absf(r.pedal_height[0]-24)>.5:
				errors.append("pedal motion %s dx=%.2f dy=%.2f/%.2f"%[steps,r.pedal_drift[0],r.pedal_lift[0],r.pedal_sink[0]])
		if id in ["mod_form","slash_alt"] and (r.shoe_overlap[0]>.01 or r.knee_turn[0]>82.0 or r.shoe_turn[0]>58.0):
			errors.append(id+" overlapping or reversed legs")
		if not s.end():errors.append(id+" stuck")
		if not found_contact and not "nohits" in options:errors.append(id+" missing contact")
		for label in ["shoe","gaze_err","lock","grip","throw","nib_lock","receiver","screen"]:
			if r.has(label) and r[label][0]>.025:errors.append("%s %s %.2f"%[id,label,r[label][0]])
		if r.has("touch") and r.touch[0]>1.45:errors.append("%s tablet %.2f"%[id,r.touch[0]])
		if r.has("pad") and r.pad[0]>1.45:errors.append("%s pad %.2f"%[id,r.pad[0]])
		if id=="auto_mod" and not auto_drawing:errors.append("auto tablet")
		if K.TAPS.has(id) and presses.size()!=K.TAPS[id].size():errors.append("%s keys %s"%[id,presses])
		if id=="touch_device_mod" and not "dense" in options and not "nohits" in options:
			var expected:=[]
			for j in s.count:expected.append(j%2)
			if presses!=expected:errors.append("%s taps %s instead of %s"%[id,presses,expected])
		r.presses=presses
		data[id]=r
		s.free()
	var tag:="all" if cards.size()==157 else cards[0]
	var filename:=out+"/reports/anatomy-"+tag+"-"+",".join(options)+".json"
	var f:=FileAccess.open(filename,FileAccess.WRITE)
	f.store_string(JSON.stringify({"metrics":data,"points":grid,"errors":errors}))
	f.close()
	print("%d scores / %d frames, %d key presses, %d releases / %d catches, %d errors in %dms. "%[data.size(),frame_count,taps,flown,caught,errors.size(),(Time.get_ticks_usec()-elapsed)/1000],errors.slice(0,10))
	return errors.is_empty()
