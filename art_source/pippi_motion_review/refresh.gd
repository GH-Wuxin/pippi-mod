extends RefCounted

# Observe actual CanvasItem draws, independently of the performer's decision
# to retain a former frame. Include a transition back to a one-player scene.
const Sim=preload("res://simulation.gd")
const KEYS=[&"hand_speed",&"repeat_slider",&"miss",&"spun_out_mod",&"overaim"]
var painted:=PackedInt32Array([0,0,0,0,0])
var snapshots:=[{},{},{},{},{}]
var age:=PackedInt32Array([0,0,0,0,0])
var seen:=0
var held:=0
var playing:=0
var airborne:=0
var max_gap:=0
var max_error:=0.0
var errors:=0

func drawn(who:int):
	painted[who]+=1

func assess(sim:Sim,who:int,solo:bool):
	var actor:=sim.actor
	var marks:Dictionary=snapshots[who]
	var flying:=sim.detach_pen()
	var busy:=actor.play.active() or not actor.transition.is_empty()
	var visible_change:=busy or flying or actor.rig.is_open or actor.hurt>0.0
	seen+=1
	if busy:playing+=1
	if flying:airborne+=1
	if painted[who]>0:
		age[who]=0
		for k in actor.REST_MARKS:marks[k]=actor.d[k]
		marks[&"lids"]=actor.look.lids
		marks[&"pupil"]=actor.look.offset
		marks[&"mouth"]=Vector3(actor.mood.jaw,actor.mood.smile,actor.mood.width)
		marks[&"worn"]=actor.worn
		painted[who]=0
		return
	held+=1
	age[who]+=1
	max_gap=maxi(max_gap,age[who])
	var error:=0.0
	var view:=actor.get_global_transform_with_canvas()
	for k in actor.REST_MARKS:
		if not marks.has(k):
			errors+=1
			return
		error=maxf(error,view.basis_xform(Vector2(actor.d[k])-Vector2(marks[k])).length())
	max_error=maxf(max_error,error)
	var expression:=(absf(actor.look.lids-float(marks.lids))>=.011
			or actor.look.offset.distance_squared_to(marks.pupil)>=.36
			or Vector3(actor.mood.jaw,actor.mood.smile,actor.mood.width).distance_squared_to(marks.mouth)>=.01
			or bool(marks.worn)!=actor.worn)
	if solo or visible_change or expression or age[who]>2 or error>.3501:
		if errors<4:print("Unexpected hold ",who," ",sim.frame," ",actor.play.id," ",age[who]," ",error)
		errors+=1

func check(root,out:String)->bool:
	root.setup_render(1280,720)
	var group:Array[Sim]=[]
	for i in KEYS.size():
		var sim:=Sim.new()
		root.add_child(sim)
		sim.position=Vector2(101+240*i,493)
		sim.scale=Vector2.ONE*.69
		sim.done=true
		sim.actor.draw.connect(drawn.bind(i))
		group.append(sim)
	await RenderingServer.frame_post_draw
	# The first rendered pose is already a valid reference for quiet partners.
	for i in group.size():assess(group[i],i,false)
	for tick in 570:
		for i in group.size():
			var performer:=group[i]
			if tick==345+9*i:performer.start(KEYS[i])
			if tick==182 and i==1:performer.body.set_low_health(true)
			if tick==238 and i==1:performer.body.set_low_health(false)
			performer.advance()
		await RenderingServer.frame_post_draw
		for i in group.size():assess(group[i],i,false)
	for i in range(1,group.size()):group[i].free()
	var last:=group[0]
	for tick in 80:
		last.advance()
		await RenderingServer.frame_post_draw
		assess(last,0,true)
	last.free()
	var data={"samples":seen,"held":held,"active":playing,"pen_detached":airborne,
		"max_held_frames":max_gap,"max_joint_error_pixels":max_error,"errors":errors}
	print("Refresh ",data)
	var f:=FileAccess.open(out+"/reports/refresh.json",FileAccess.WRITE)
	f.store_string(JSON.stringify(data,"  "))
	f.close()
	return held>0 and playing>0 and airborne>0 and errors==0
