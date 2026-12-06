extends SceneTree
func _initialize():call_deferred("go")
func go():
    root.size=Vector2i(1440,1170)
    root.content_scale_size=root.size
    RenderingServer.set_default_clear_color(Color("24222d"))
    var vs=[]
    var poses=[["idle",0,true],["lift",.98,true],["accent1",1.0,true],["accent2",1.0,true],["boom",.87,true],["boom",1.0,true],["idle",0,false],["accent1",1.0,false],["idle",0,false]]
    for i in poses.size():
        var a=load("res://Pippi/scenes/monsters/act2/giant.tscn").instantiate()
        root.add_child(a)
        a.position=Vector2(248+(i%3)*480,354+floor(i/3)*390)
        a.scale=Vector2.ONE*1.10
        var v=a.get_node("%Visuals")
        vs.append(v)
        v.set_process(false)
        v.state(false,true,false,3,"",true,null)
        v._process(1)
        if not poses[i][2]:
            v.state(false,false,false,3,"",true,null)
            v.loss_age=.36 if i==6 else 2
        if poses[i][0]!="idle":
            v.begin_move(poses[i][0],PackedVector2Array(),false)
            v._process(poses[i][1]*v.TIMES[v.motion].x)
            if poses[i][1]>=1:v.contact(v.ticket)
        v.queue_redraw()
    await process_frame
    await RenderingServer.frame_post_draw
    for v in vs:v.queue_redraw()
    await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(OS.get_environment("B")+"/qa/poses.png")
    print("DONE")
    quit()
