extends Node2D
const Sim=preload("res://simulation.gd")
const Deck=Sim.Deck
const Audit=preload("res://audit.gd")
const Performer=preload("res://Pippi/scenes/creature_visuals/performer/actor.gd")
const Score=preload("res://Pippi/scenes/creature_visuals/performer/score.gd")
const MARKS:=[Vector2(179,-152),Vector2(179,-152),Vector2(143,-210),Vector2(120,-115),Vector2(171,-166),Vector2(95,-173),Vector2(171,-166)]
var job:="audit"
var cards:=PackedStringArray()
var options:=PackedStringArray()
var out:=""
func _ready():
	out=ProjectSettings.globalize_path("res://").path_join("..").simplify_path()
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--job="):job=arg.get_slice("=",1)
		if arg.begins_with("--cards="):cards=arg.get_slice("=",1).split(",",false)
		if arg.begins_with("--options="):options=arg.get_slice("=",1).split(",",false)
	call_deferred("dispatch")

func dispatch():
	print("Rehearsal ",job," ",cards.slice(0,2)," ",options)
	if cards.is_empty() or cards[0]=="all":cards=PackedStringArray(Deck.CARDS.keys())
	var ok:=false
	match job:
		"health":ok=await preload("res://health.gd").new().run(self,out,options)
		"auto":ok=preload("res://auto.gd").new().check(self,options)
		"gold":ok=gold()
		"wash":ok=await preload("res://wash.gd").new().check(self,out)
		"refresh":ok=await preload("res://refresh.gd").new().check(self,out)
		"pixels":ok=await preload("res://pixels.gd").new().check(self,cards,out,options)
		"throughput":ok=await preload("res://throughput.gd").new().check(self,out,options)
		"audit":ok=Audit.audit(self,cards,options,out)
		"joins":ok=preload("res://transitions.gd").new().run(self,cards,options,out)
		"anatomy":ok=preload("res://anatomy.gd").check(self,cards,options,out)
		"layout","sheet":ok=await sheet()
		"frames","stills","preflight":ok=await capture()
		_:push_error("Unknown test "+job)
	get_tree().quit(0 if ok else 1)

func gold()->bool:
	var prior=load("res://reference/focused.gd").new()
	var actor=Performer.new()
	add_child(prior)
	add_child(actor)
	var idx:=0
	var largest:=0.0
	var eye:=0.0
	var changed:=""
	for c in Score.FRAMES.size():
		for k in Score.FRAMES[c]:
			prior.focus.target_local=MARKS[c]
			actor.look.target_local=MARKS[c]
			prior.face_frame=idx
			prior.pose(c,k)
			actor.sample(c,k,idx)
			for key in prior.d:
				var d:float=prior.d[key].distance_to(actor.d[key])
				if d>largest:
					largest=d
					changed="%s, %d, %s"%[Score.IDS[c],k,key]
			for side in [true,false]:
				eye=maxf(eye,prior.iris_center(side).distance_to(actor.iris_center(side)))
			eye=maxf(eye,absf(prior.look.lids-actor.look.lids))
			eye=maxf(eye,absf(prior.mood.jaw-actor.mood.jaw))
			idx+=1
	print("Reference %d frames, %d bones. Max joint shift %.5f at %s. Eye and mouth %.5f"%[idx,actor.rig.nodes.size(),largest,changed,eye])
	return idx==714 and actor.rig.nodes.size()==43 and largest<.001 and eye<.001

var face:=SystemFont.new()
var notes:Array=[]
func setup_render(w:int,h:int):
	var wh:=Vector2i(w,h)
	get_window().size=wh
	get_window().content_scale_size=wh
	face.font_names=PackedStringArray(["Microsoft YaHei UI","Microsoft YaHei","SimHei"])
	face.antialiasing=TextServer.FONT_ANTIALIASING_GRAY
	face.multichannel_signed_distance_field=false
	RenderingServer.set_default_clear_color(Color("413e50"))

func _draw():
	for entry in notes:
		var area:Rect2=entry[0]
		var s=entry[1]
		draw_rect(area,Color("585768"))
		draw_line(area.position,area.position+Vector2(area.size.x,0),Color("342b40"))
		draw_line(area.position,area.position+Vector2(0,area.size.y),Color("342b40"))
		draw_string(face,area.position+Vector2(10,21),s,HORIZONTAL_ALIGNMENT_LEFT,-1,14,Color("fee8d9"))

func sheet()->bool:
	var entries:=[]
	var frames:=[]
	for opt in options:
		if opt.is_valid_int() and opt not in ["30","120"]:frames.append(opt.to_int())
	var hand:="hand" in options
	var wide:="wide" in options
	var reference:="art" in options
	var cols:=3 if cards.size()==3 and frames.is_empty() else 4
	if cards.size()==1 and frames.is_empty():
		var test:=Sim.new()
		add_child(test)
		test.start(cards[0],options)
		test.finish()
		for i in 12:frames.append(roundi((i+.33)*test.frame/12))
		test.free()
	if not frames.is_empty():
		for id in cards:
			for f in frames:entries.append([id,f])
	else:
		for id in cards:entries.append([id,-1])
	if reference:cols=3
	var rows:=ceili(float(entries.size())/cols)
	var cell:=Vector2(438 if wide else 360,356)
	if "small" in options:cell*=.75
	if reference:cell=Vector2(419,201)
	setup_render(int(cell.x*cols),int(cell.y*rows))
	for i in entries.size():
		var at:=Vector2(i%cols,i/cols)*cell
		var id=entries[i][0]
		var n=entries[i][1]
		var sim:=Sim.new()
		add_child(sim)
		var s:=cell.y/356.0
		var box=Control.new()
		box.position=at
		box.size=cell
		box.clip_contents=true
		add_child(box)
		sim.reparent(box,false)
		sim.scale=Vector2.ONE*s*(.68 if wide else .97)
		sim.position=Vector2(.188 if wide else .296,.942)*cell
		if reference:
			var path:="res://Pippi/images/card_portraits/"+String(id)+".png"
			if not ResourceLoader.exists(path):
				push_error("Missing card image "+path)
				return false
			var art:=TextureRect.new()
			art.texture=load(path)
			art.position=Vector2(9,45)
			art.scale=Vector2.ONE*.7
			art.size=Vector2(250,175)
			art.expand_mode=TextureRect.EXPAND_IGNORE_SIZE
			art.stretch_mode=TextureRect.STRETCH_KEEP_ASPECT_CENTERED
			box.add_child(art)
			sim.position=Vector2(265,186)
			sim.scale=Vector2.ONE*.528
		sim.start(id,options)
		if n>=0:
			for f in n:sim.advance()
		else:
			for f in 120:
				if not sim.actor.play.active() or sim.actor.play.tick>=sim.actor.play.track.contact:break
				sim.advance()
		if hand:
			var center:Vector2=sim.actor.d.handN.lerp(sim.actor.d.handF,.45)
			if "macro" in options:center=sim.actor.d.handF
			var old:=sim.global_transform.affine_inverse()
			sim.scale=Vector2.ONE*(6.85 if "macro" in options else 2.08)*s
			sim.position=cell*.5-(center+sim.body._footwork.offset)*sim.scale
			var ext=sim.body._tossed_stylus
			if ext.visible:
				ext._point=sim.global_transform*old*ext._point
				ext._start=sim.global_transform*old*ext._start
				ext._velocity*=sim.scale.x/float(ext._world_scale)
				ext._world_scale=sim.scale.x
			sim.body._stylus.register_pose()
		notes.append([Rect2(at,cell),"%s   %d   / %.1f"%[Deck.CARDS[id][0],sim.frame,sim.actor.play.tick]])
	queue_redraw()
	print("Layout complete. Waiting for the composition.")
	if job=="layout":return true
	for i in 3:await RenderingServer.frame_post_draw
	var page:=get_viewport().get_texture().get_image()
	var suffix:="-"+"-".join(options.slice(0,2)) if not options.is_empty() else ""
	var path:=out+"/shots/"+cards[0]+suffix+".jpg"
	print("Sheet ",page.get_size()," ",path)
	return page.save_jpg(path,.954)==OK

func capture()->bool:
	var stage=preload("res://theatre.gd")
	var suffix:=""
	if "light" in options:suffix+="-light"
	if "plus" in options:suffix+="-plus"
	if "fast" in options:suffix+="-fast"
	if "worn" in options:suffix+="-worn"
	if "paint" in options:suffix+="-paint"
	if "solo" in options:suffix+="-solo"
	if "demo" in options:suffix+="-demo"
	for phase in ["take0","take1","take2"]:
		if phase in options:suffix+="-"+phase
	var detail:="detail" in options
	if detail and not "120" in options:return false
	if detail:suffix+="-detail"
	if job!="preflight":
		setup_render(stage.W,stage.H)
		for i in 3:await RenderingServer.frame_post_draw
	var n:=0
	var total:=0
	var begin:=Time.get_ticks_msec()
	for key in cards:
		if "special" in options and not Sim.Catalog.Light.MOVES.has(key):continue
		var scene=stage.new()
		add_child(scene)
		scene.configure(key,options)
		var folder:=out+"/frames/"+key+suffix
		var journal:=out+"/reports/"+("detail-" if detail else "capture-")+key+suffix+".json"
		if job=="frames" and DirAccess.make_dir_recursive_absolute(folder)!=OK:return false
		var last:=-1
		for j in 1800:
			scene.tick(options)
			var at:bool=scene.actual_contact>=0 and last==-1
			if at:last=j
			if job=="frames" or (job=="stills" and (at or key=="idle" and j==232)):
				await RenderingServer.frame_post_draw
				var frame:=get_viewport().get_texture().get_image()
				if frame.get_width()!=stage.W or frame.get_height()!=stage.H:
					push_error("Viewport changed to "+str(frame.get_size()))
					return false
				var path:String=folder+("/%04d.jpg"%j) if job=="frames" else out+"/shots/"+key+suffix+"-still.jpg"
				if frame.save_jpg(path,.994)!=OK:return false
			scene.current_frame+=1
			total+=1
			if scene.finish_frame>=0 and j>=scene.finish_frame:break
		if scene.finish_frame<0 or (scene.actual_contact<0 and key!="idle"):
			push_error("Motion did not complete: "+key)
			return false
		var meta:Dictionary=scene.summary()
		if job=="frames":
			var file:=FileAccess.open(journal,FileAccess.WRITE)
			if file==null:return false
			file.store_string(JSON.stringify(meta))
			file.close()
		n+=1
		var d:=Time.get_ticks_msec()-begin
		print("%3d. %-26s %3d frames / %d total / %.1f fps"%[n,key+suffix,scene.current_frame,total,1000.0*total/maxi(1,d)])
		scene.free()
		if detail:get_viewport().canvas_transform=Transform2D.IDENTITY
	print("Finished ",n," clips. ",total," frames.")
	return n>0
