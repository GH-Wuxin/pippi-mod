extends RefCounted

# Compare draw/step cost with the same window size and fixed simulation clock.
# Wall time is measured after actual rendering. No readbacks inside the loop.
const Sim=preload("res://simulation.gd")
const DECK=[&"hand_speed",&"repeat_slider",&"number_one",&"full_screen_jump",
	&"spun_out_mod",&"touch_device_mod",&"stream",&"miss",&"galaxy_collapse"]
const WARMUP:=75
const ENCORE=[&"nightcore_mod",&"hidden_mod",&"ascension_to_heaven",&"yomi_yori",
	&"collab",&"through_the_fire_and_flames",&"score_v2_mod",&"ange_du_blanc_pur",
	&"bassdrop_freaks",&"operation_zenithfall",&"first_storm",&"disco_prince"]
const CONTACT=[&"stack",&"cross_screen",&"tempo_brake",&"kyu_kurarin",
	&"through_the_fire_and_flames",&"reupload",&"slash_alt",&"heat_abnormal",
	&"pen_defense",&"defend_pippi",&"map_editor",&"hard_rock_mod"]
var frames:=360
var deck:=DECK
var plain:=false
var hidden_body:=false

func measure(root:Node,count:int,playing:int,paint:bool)->Dictionary:
	var performers:=[]
	var turn:=[]
	for who in count:
		var sim:=Sim.new()
		root.add_child(sim)
		sim.position=Vector2(510 if count==1 else (98+245*who),492)
		sim.scale=Vector2.ONE*(.83 if count==1 else .69)
		sim.actor.visible=not hidden_body
		sim.done=true
		for f in 11*who:sim.advance()
		performers.append(sim)
		turn.append(who)
	var options:=PackedStringArray(["paint"] if paint else [])
	if plain:options.append("clean")
	var wall:=PackedFloat64Array()
	var updates:=PackedFloat64Array()
	await RenderingServer.frame_post_draw
	var before:=Time.get_ticks_usec()
	for f in WARMUP+frames:
		var t:=Time.get_ticks_usec()
		for who in count:
			var sim:Sim=performers[who]
			if who<playing and sim.end():
				sim.start(deck[turn[who]%deck.size()],options)
				turn[who]+=1
			sim.advance()
		var advanced:=Time.get_ticks_usec()-t
		await RenderingServer.frame_post_draw
		var now:=Time.get_ticks_usec()
		if f>=WARMUP:
			wall.append((now-before)*.001)
			updates.append(advanced*.001)
		before=now
	for sim in performers:sim.free()
	wall.sort()
	updates.sort()
	var stats={
		"players":count, "active":playing, "paint":paint, "frames":wall.size(),
		"hidden_body":hidden_body, "plain":plain,
		"update_median_ms":updates[frames/2], "median_ms":wall[frames/2],
		"p95_ms":wall[floori(.95*frames)], "p99_ms":wall[floori(.99*frames)]}
	print("%d actors, %d playing, painted %s, median step %.2f ms, total %.2f ms, p95 %.2f ms, p99 %.2f ms"%[
		count,playing,paint,stats.update_median_ms,stats.median_ms,stats.p95_ms,stats.p99_ms])
	return stats

func check(root,out:String,options:PackedStringArray)->bool:
	root.setup_render(1280,720)
	for i in 4:await RenderingServer.frame_post_draw
	var data:=[]
	if "encore" in options:deck=ENCORE
	if "contact" in options:deck=CONTACT
	plain="clean" in options
	var configs:=[[1,1,false],[5,0,false],[5,1,false],[5,5,false],[5,5,true]]
	if "contact" in options:
		frames=462
		configs=[[1,1,true],[5,1,true],[5,5,true]]
	if "compare" in options:
		configs=[[5,1,false],[5,5,false]]
	if "quick" in options:
		frames=150
		configs=[[5,1,false],[5,5,false]]
	# Reverse the A/B order on the second pass to reduce thermal drift.
	# Plain leaves the held prop, motion, facial animation and target effects intact.
	# Hidden runs the same motions, but hides the character canvas entirely.
	if "paired" in options:
		frames=268
		configs=[]
		for active in [1,5]:
			for pass_id in [0,1,2,2,1]:
				hidden_body=pass_id==0
				plain=pass_id==1
				data.append(await measure(root,5,active,false))
	for config in configs:
		data.append(await measure(root,config[0],config[1],config[2]))
	var tag:="default" if options.is_empty() else options[0]
	var f:=FileAccess.open(out+"/reports/throughput-"+tag+".json",FileAccess.WRITE)
	f.store_string(JSON.stringify(data,"  "))
	f.close()
	return true
