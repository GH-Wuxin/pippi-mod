extends SceneTree

const SHOW := preload("res://Pippi/scenes/vfx/folio/folio.gd")
const TRACKS := preload("res://Pippi/scenes/vfx/folio/tracks.gd")

func _initialize() -> void:
	call_deferred("_audit")

func _audit() -> void:
	root.transparent_bg = true
	var stage := SHOW.new()
	root.add_child(stage)
	var registered := {}
	for row in stage.SEQUENCES:
		for id in row.split(" "):
			if registered.has(id):
				push_error("Duplicate card "+id)
				quit(1)
				return
			registered[id]=true
	if registered.size()!=157 or TRACKS.NOTES.size()!=32:
		push_error("Unexpected V7 catalogue size")
		quit(1)
		return
	var samples := 0
	for id in registered.keys() + ["song_change"]:
		var active: bool = TRACKS.NOTES.has(id) or id in ["song_change","box_select","snap_stop","map_editor","reupload","salvage_combo","ending_spike","finger_switch","sidetracked_day","skip_intro","combo_x2"]
		if not active: continue
		for second in [false,true]:
			for t in [0.05,0.19,0.39,0.55,0.74,0.91]:
				stage.sample(id,Vector2(175,210),Vector2(473,254),4 if second else 0, (4+1+2048+1024+17*4096+262144) if second else 4,t)
				await process_frame
				await RenderingServer.frame_post_draw
				samples+=1
				if t == 0.39 and not second and TRACKS.NOTES.has(id):
					var pix = root.get_texture().get_image().get_region(Rect2i(335,120,270,267))
					if pix.get_used_rect().size.x < 45:
						push_error("Invisible effect "+id)
						quit(1)
						return
	for i in 66:
		stage.inscribe(TRACKS.NOTES.keys()[i%32],Vector2(107,183),Vector2(342,241),i,4)
	assert(stage.get_child_count()<=12)
	print("157 unique cards / 32 tracks. Checked ",samples," samples. Canvas count ",stage.get_child_count())
	quit()
