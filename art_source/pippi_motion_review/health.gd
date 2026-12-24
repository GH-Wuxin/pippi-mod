extends RefCounted
const Stage=preload("res://theatre.gd")
const FALL=348
const RISE=519
const STEPS=612
const HURT_POSES=[&"wounded_die_1",&"wounded_die_2",&"wounded_die_3"]
const FULL_POSES=[&"head_contact",&"crouch",&"crouch_low",&"defeat"]

func advance(rig,f:int,wounded:bool):
	match f:
		24:rig.play_motion(&"hurt")
		96:
			rig.play_motion(&"hurt")
			rig._heavy_recoil=true
		111:rig.set_low_health(wounded)
		239:rig.begin_card_motion(&"defend_pippi",false,false,Vector2.INF,false)
		FALL:rig.play_motion(&"die")
		RISE-3:rig.set_low_health(false)
		RISE:rig.play_motion(&"revive")
	rig._animator.advance(1.0/60)
	rig._process(1.0/60)

func run(root,out:String,options:PackedStringArray)->bool:
	var live:="record" in options
	var montage:="poses" in options
	var wounded:="healthy" not in options
	var decorated:="paint" in options
	var label:="health" if wounded else "health-full"
	var series:=[34,103,173,270,347,348,353,362,374,382,397,411,456,518,519,529,530,541,542,546,551,558,578,602]
	var dest:=out+"/frames/"+label
	if live:
		if DirAccess.make_dir_recursive_absolute(dest)!=OK:return false
		root.setup_render(1280,720)
	if montage:root.setup_render(1320,1176)
	var stage:=Stage.new()
	root.add_child(stage)
	stage.configure(&"idle",[])
	var rig=stage.sim.body
	var a=stage.sim.actor
	if montage:stage.visible=false
	var errors:=[]
	var sequence:=[]
	var sob_start:=0.0
	var still:=Vector2.ZERO
	var sob_move:=0.0
	var final_pose:=&"wounded_die_3" if wounded else &"defeat"
	var expected:=HURT_POSES if wounded else FULL_POSES
	if decorated:
		rig.set_doubletap_ready(true)
		rig.show_artifact_seal(1,false,false)
		rig.set_collection_folder(2)
		rig.update_power_wear(rig.PowerPoses.Power.SUPPORTER,1,0,0.0,0.25)
	for f in STEPS:
		advance(rig,f,wounded)
		var painted:bool=rig._painted_pose.visible
		if painted==rig._stylus.visible:errors.append("body count %d"%f)
		if decorated:
			stage.sim.decorate()
			if painted and rig._painted_pose.material!=null:errors.append("tinted artwork %d"%f)
			for prop in [rig._headphones,rig._combo_clasp,rig._rest_guard,rig._power_wear,
					rig._doubletap,rig._artifact_seal,rig._collection_folder]:
				if painted and prop.visible:errors.append("floating %s at %d"%[prop.name,f])
				if (f==FALL-1 or f==STEPS-1) and not prop.visible:
					errors.append("missing %s at %d"%[prop.name,f])
		if not Vector2(a.d.head).is_finite():errors.append("pose %d"%f)
		if f>=FALL and f<RISE:
			if rig.active_motion!=&"die" or a.play.active():errors.append("interrupted death %d"%f)
			if painted:
				if sequence.is_empty() or sequence.back()!=rig._displayed_pose:
					sequence.append(rig._displayed_pose)
				var drawing:Array=rig._drawing_for(rig._displayed_pose)
				if rig._painted_pose.texture!=drawing[0] or rig.portrait_frame()[0]!=drawing[0]:
					errors.append("wrong drawing %d"%f)
			if f==FALL+69:
				sob_start=rig._sob_time
				still=rig._painted_pose.position
			if f>=FALL+69:
				if not painted or rig._displayed_pose!=final_pose:errors.append("lost tears %d"%f)
				sob_move=maxf(sob_move,still.distance_to(rig._painted_pose.position))
			if f==RISE-1 and (rig._sob_time-sob_start<1.4 or sob_move<.3):
				errors.append("sob stopped at end of animation")
		elif f>=RISE and f<RISE+23:
			var rising_pose:StringName=final_pose if f<RISE+11 else expected[-2]
			if not painted or rig._displayed_pose!=rising_pose:errors.append("changed face %d"%f)
		else:
			if painted:errors.append("drawing persisted %d"%f)
		if f>603 and (a.vitals.state!=&"idle" or a.rig.afloat or a.worn):errors.append("recover %d"%f)
		if montage and f in series:
			var i:=series.find(f)
			var pose=Stage.Sim.new()
			root.add_child(pose)
			pose.position=Vector2(93+(i%6)*220,282+(i/6)*294)
			pose.scale=Vector2.ONE*.88
			for j in range(f+1):advance(pose.body,j,wounded)
			var state:String=rig._displayed_pose if painted else a.vitals.state
			root.notes.append([Rect2(pose.position-Vector2(93,282),Vector2(220,294)),str(f)+"  "+state])
		if live:
			stage.current_frame=f
			stage.floor_layer.queue_redraw()
			await RenderingServer.frame_post_draw
			if root.get_viewport().get_texture().get_image().save_jpg(dest+"/%04d.jpg"%f,.994)!=OK:return false
	if sequence!=expected:errors.append("wrong order %s"%[sequence])
	if montage:
		root.queue_redraw()
		for i in 3:await RenderingServer.frame_post_draw
		if root.get_viewport().get_texture().get_image().save_jpg(out+"/shots/"+label+".jpg",.975)!=OK:return false
	print(label," ",STEPS," frames, cels ",sequence,", sob ",sob_move,", errors ",errors.size()," ",errors.slice(0,6))
	return errors.is_empty()
