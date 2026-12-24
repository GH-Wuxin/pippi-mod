extends RefCounted

const Sim=preload("res://simulation.gd")
const Cue=Sim.Rig.SkillPoses.Cue

func check(root:Node,opts:PackedStringArray)->bool:
	var s:=Sim.new()
	root.add_child(s)
	var peers:Array[Sim]=[]
	for id in ["stream","hit_sound","defend_pippi","touch_device_mod","overaim"]:
		var peer:=Sim.new()
		root.add_child(peer)
		peers.append(peer)
		peer.start(id,opts)
	s.start("auto_mod",opts)
	s.finish_at=INF
	var body:=s.body
	var errors:=[]
	var before:=Vector2.ZERO
	var total:=0.0
	var attempts:=0
	var token:=s.token
	for i in range(0,s.fps*7):
		if i%11==0:
			attempts+=1
			body.begin_card_motion("overaim",false,false,s.target,true)
			body.continue_card_motion("touch_device_mod",false,false,s.target)
			body.begin_power_card(1)
			body.recover_power_card(1)
			if body.begin_signature(1,0)!=0:errors.append("attack")
			if body.begin_skill(s.row[2])!=0:errors.append("nested Auto")
			var pulses:=s.actor.play.auto_cards
			if not body.note_auto_card() or s.actor.play.auto_cards!=pulses+1:errors.append("missing cue")
			body.finish_skill(0)
			body.beat_skill(0,Cue.SELECT)
			body.recover_skill()
			body.play_motion("attack")
			body.play_motion("block")
			body.play_motion("idle")
			if body.open_touch_tablet(3)!=null:errors.append("second tablet")
		s.advance()
		for peer in peers:
			if not peer.end():peer.advance()
			if peer.actor.play.active() and peer.actor.play.id!=peer.key:errors.append("peer")
		if not body.is_auto_active() or body._skill_id!=token or body.is_power_card_active() or body.is_signature_casting():
			errors.append("lost Auto")
		var d:=s.actor.d
		var tick:=s.actor.play.tick
		if tick>=30:
			if s.actor.rig.palms<.99 or not s.detach_pen():errors.append("gesture")
			if before!=Vector2.ZERO:
				var step:=before.distance_to(d.nib)
				if step<.0001:errors.append("pen stopped")
				total+=step
			before=d.nib
	for peer in peers:
		if not peer.end() or peer.actor.play.active():errors.append("peer blocked")
		peer.free()
	s.done=true
	body.finish_skill(token)
	for i in range(s.fps*2):
		s.advance()
	if not s.end() or s.detach_pen() or body.is_auto_active() or body.note_auto_card():errors.append("catch")
	s.start("auto_mod",opts)
	for i in s.fps:s.advance()
	body.finish_skill(token)
	if not body.is_auto_active():errors.append("stale finish")
	body.play_motion("die")
	if body.is_auto_active() or s.actor.play.active():errors.append("death")
	s.free()
	print("Auto peers=5 attempts=",attempts," travel=",snapped(total,.01)," errors=",errors.size()," ",errors.slice(0,3))
	return errors.is_empty()
