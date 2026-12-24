extends RefCounted

# Sample the same performers at the same key instants before and after
# optimizing the renderer. Never let the actor see a different camera.
const Sim=preload("res://simulation.gd")
const TICKS=[1,11,18,24,32,49,61,76,105]

func check(root,cards:PackedStringArray,out:String,options:PackedStringArray)->bool:
	if options.is_empty():return false
	root.setup_render(1280,720)
	for j in 3:await RenderingServer.frame_post_draw
	var test:=options[0]
	var tag:="light" if "light" in options else "normal"
	if "macro" in options:tag+="-macro"
	var dir:=out+"/tmp/pixels/"+test+"/"+tag
	var ref:=out+"/tmp/pixels/original/"+tag
	if DirAccess.make_dir_recursive_absolute(dir)!=OK:return false
	var total:=0
	var changed:=[]
	var deviations:=0
	var max_per_sheet:=0
	var largest:=0
	var checking:=test!="original"
	var step:=float(1.0/60)
	for first in range(0,cards.size(),8):
		var actors:=[]
		var cells:=[]
		for n in range(first,mini(cards.size(),first+8)):
			var cell:=Control.new()
			cell.size=Vector2(320,360)
			cell.clip_contents=true
			cell.position=Vector2((n-first)%4,(n-first)/4)*cell.size
			root.add_child(cell)
			cells.append(cell)
			var sim:=Sim.new()
			cell.add_child(sim)
			sim.scale=Vector2.ONE*.83
			sim.position=Vector2(110,323)
			sim.start(cards[n],options)
			actors.append(sim)
		for tick in TICKS:
			for s:Sim in actors:
				while s.frame<tick:s.step(step)
				if "macro" in options:
					s.scale=Vector2.ONE*2.34
					s.position=Vector2(152,168)-(s.actor.d.handN.lerp(s.actor.d.handF,.46)+s.body._footwork.offset)*s.scale
					s.body._stylus.register_pose()
			await RenderingServer.frame_post_draw
			var im:Image=root.get_viewport().get_texture().get_image()
			var name:="/%03d-%03d.png"%[first,tick]
			if checking:
				var before:=Image.load_from_file(ref+name)
				if before==null or before.is_empty():return false
				var a:=before.get_data()
				var b:=im.get_data()
				if a!=b:
					if before.get_format()!=im.get_format() or a.size()!=b.size():return false
					var stride:=a.size()/(1280*720)
					var count:=0
					for offset in range(0,a.size(),stride*128):
						var hi:=mini(offset+stride*128,a.size())
						if a.slice(offset,hi)==b.slice(offset,hi):continue
						for pos in range(offset,hi,stride):
							var error:=0
							for k in stride:error=maxi(error,absi(a[pos+k]-b[pos+k]))
							if error!=0:
								count+=1
								largest=maxi(largest,error)
					max_per_sheet=maxi(max_per_sheet,count)
					deviations+=count
					changed.append([name,count])
					if im.save_png(dir+name)!=OK:return false
			elif im.save_png(dir+name)!=OK:return false
			total+=actors.size()
		for cell in cells:cell.free()
	var log:={"mode":tag,"version":test,"samples":total,"different_sheets":changed,
		"changed_pixels":deviations,"max_per_sheet":max_per_sheet,"max_component_error":largest}
	FileAccess.open(out+"/reports/pixels-"+test+"-"+tag+".json",FileAccess.WRITE).store_string(JSON.stringify(log))
	print("Sampled ",total," poses, ",changed.size()," different sheets, pixels ",deviations,
		", most on any sheet ",max_per_sheet,", maximum component difference ",largest)
	# Reusing a circle mesh instead of the engine's CPU-generated polygon
	# can shift rasterization on a silhouette boundary by one pixel.
	if "exact" in options:return changed.is_empty()
	return max_per_sheet<=8 and deviations<=total
