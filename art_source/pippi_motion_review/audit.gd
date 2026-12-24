extends RefCounted
const Sim=preload("res://simulation.gd")

static func audit(root:Node,ids:PackedStringArray,opts:PackedStringArray,out:String)->bool:
	var errors:=[]
	var summary:={}
	var frames:=0
	var detached:=[]
	var contacts:=0
	for id in ids:
		if Sim.Catalog.score(id,"light" in opts)==null:
			errors.append("No score "+id)
			continue
		var sim=Sim.new()
		root.add_child(sim)
		var a=sim.actor
		sim.start(id,opts)
		var last={}
		var flight:=0
		var drift:=0.0
		var hand:=0.0
		var jump:=0.0
		var eye:=0
		var tip:=0.0
		var kick:=0
		var grip:=0.0
		var arm:=0.0
		var foot:=0.0
		var gaze:=0
		var dbl:=0
		var hold:=false
		var peak_at:=0
		var head:=0.0
		var caught:=false
		var steps:=0
		var motion=[]
		var token=sim.token
		for i in 1700:
			var p=a.rig
			var d=a.d
			if "trace" in opts:
				print("%3d t%04.1f H%s S%s E%s F%s P%s / %.1f air%d open%.2f reach%.1f"%[i,a.play.tick,d.handN.round(),d.shoulderN.round(),d.elbowN.round(),d.handF.round(),d.nib.round(),rad_to_deg(p.pen_angle),int(p.afloat),p.opened,p.grip_error])
			if p.afloat:
				flight+=1
				if a.look.subject!=a.look.Subject.PEN:eye+=1
			elif a.play.attack and a.look.subject!=a.look.Subject.TARGET:
				gaze+=1
			var ext=sim.body._tossed_stylus
			if (ext.visible and ext._launched and ext._caught_at<0.0)!=p.air_prop:dbl+=1
			if a.play.active() and a.play.tick>=a.play.track.contact-.05 and not hold:
				hold=true
				peak_at=i
			for joint in d:
				if not d[joint].is_finite():errors.append(id+" non-finite "+joint);break
			var axis:Vector2=d.nib-d.tail
			var requested:float=cos(p.tilt)*p.LENGTH
			drift=maxf(drift,absf(axis.length()-requested))
			if not p.afloat:
				grip=maxf(grip,d.handN.distance_to(Vector2(d.tail).lerp(d.nib,p.pivot/p.LENGTH)))
				if not p.is_open and p.release<.02:
					grip=maxf(grip,d.handF.distance_to(Vector2(d.tail).lerp(d.nib,(p.pivot+p.support)/p.LENGTH)))
			if not last.is_empty():
				for side in ["N","F"]:
					hand=maxf(hand,d["hand"+side].distance_to(last["hand"+side]))
					arm=maxf(arm,d["hand"+side].distance_to(d["shoulder"+side]))
					foot=maxf(foot,d["ankle"+side].distance_to(last["ankle"+side]))
				var gap:float=d.nib.distance_to(last.nib)
				if gap>jump:
					jump=gap
					kick=i
				if not p.afloat:tip=maxf(tip,gap)
				head=maxf(head,d.head.distance_to(last.head))
			last=d.duplicate()
			if i%3==0:motion.append([int(d.head.x),int(d.head.y),int(d.handN.x),int(d.handN.y),int(d.handF.x),int(d.handF.y),int(d.nib.x),int(d.nib.y)])
			frames+=1
			if sim.end():break
			sim.advance()
		if not sim.end():errors.append(id+" stuck")
		if dbl or gaze or eye or drift>.03:errors.append("%s double %d, gaze %d, eye %d, drift %.2f"%[id,dbl,gaze,eye,drift])
		if flight:detached.append(id)
		contacts+=sim.sent
		var values:={"frames":sim.frame,"flight":flight,"wave":a.play.beat+1,"sent":sim.sent,"peak":peak_at,"head":head,"hand":hand,"reach":arm,"foot":foot,"grip":grip,"nib":jump,"held":tip,"at":kick,"drift":drift,"eye":eye,"gaze":gaze,"double":dbl,"thumb":hash(motion)}
		summary[id]=values
		if "brief" not in opts:
			print("%s f%d h%d p%d air%d head%.1f hand%.1f reach%.1f foot%.1f slip%.2f tip%.1f@%d held%.1f"%[id,sim.frame,a.play.beat+1,peak_at,flight,head,hand,arm,foot,grip,jump,kick,tip])
		sim.free()
	var file=FileAccess.open(out+"/reports/audit-"+(ids[0] if ids.size()<157 else "all")+"-"+",".join(opts)+".json",FileAccess.WRITE)
	file.store_string(JSON.stringify(summary,"\t"))
	file.close()
	print("%d / %d scores, %d frames, %d events, %d flights, %d errors. "%[summary.size(),ids.size(),frames,contacts,detached.size(),errors.size()],errors.slice(0,8))
	return errors.is_empty()
