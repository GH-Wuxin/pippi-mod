extends RefCounted

# A screen-space bug can look fine at (0,0) and erase the entire actor
# when a battle camera zooms, a player faces left or another joins.
const Sim=preload("res://simulation.gd")

func frame_of(root:Node)->Image:
	for i in 3:await RenderingServer.frame_post_draw
	return root.get_viewport().get_texture().get_image()

func check(root,out:String)->bool:
	root.setup_render(1440,412)
	RenderingServer.set_default_clear_color(Color.BLACK)
	var layer:=CanvasLayer.new()
	root.add_child(layer)
	layer.transform=Transform2D(0.0,Vector2(.94,.94),0.0,Vector2(9,7))
	var rigs:=[]
	for i in 4:
		var sim:=Sim.new()
		layer.add_child(sim)
		sim.position=Vector2(145+380*i+(94 if i%2 else 0),384)
		var s:=.76 if i>=2 else 1.08
		sim.scale=Vector2(-s if i%2 else s,s)
		sim.rotation=0.095 if i==3 else 0
		sim.start(&"defend_pippi",PackedStringArray(["clean"]))
		for step in 23:sim.advance()
		rigs.append(sim.body)
	var before:=await frame_of(root)
	for rig in rigs:rig.paint_body(Vector4.ZERO,Vector2(1,0),0)
	var ink:=await frame_of(root)
	for rig in rigs:rig.paint_body(Vector4.ZERO,Vector2.ZERO,0)
	var after:=await frame_of(root)
	var result:=true
	var pair:=Image.create_empty(1440,824,false,before.get_format())
	pair.blit_rect(before,Rect2i(0,0,1440,412),Vector2i.ZERO)
	pair.blit_rect(ink,Rect2i(0,0,1440,412),Vector2i(0,412))
	pair.save_png(out+"/shots/hidden-wash.png")
	for i in rigs.size():
		var inv:Transform2D=rigs[i]._stylus.get_global_transform_with_canvas().affine_inverse()
		var behind:=Vector2.ZERO
		var front:=Vector2.ZERO
		var reset:=0.0
		for y in 408:
			for x in range(360*i,360*(i+1)):
				var raw:=before.get_pixel(x,y).get_luminance()
				reset+=absf(raw-after.get_pixel(x,y).get_luminance())
				if raw<.23:continue
				var local:=inv*Vector2(x+.5,y+.5)
				var measure:=Vector2(raw,ink.get_pixel(x,y).get_luminance())
				var at:=local.x+.14*(local.y+123)
				if at < -25:behind+=measure
				if at > 50:front+=measure
		var kept:=behind.y/maxf(1,behind.x)
		var cut:=front.y/maxf(1,front.x)
		var loss:=reset/maxf(1,behind.x+front.x)
		print("Hidden %d: rear %.3f front %.3f reset %.5f weights=%d/%d"%[i,kept,cut,loss,behind.x,front.x])
		if minf(behind.x,front.x)<15 or kept<.6 or cut>.45 or loss>.01:result=false
	return result
