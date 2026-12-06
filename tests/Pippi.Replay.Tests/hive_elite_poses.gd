extends SceneTree
func _initialize():call_deferred("go")
func go():
    root.size=Vector2i(1536,1440)
    root.content_scale_size=root.size
    RenderingServer.set_default_clear_color(Color("282433"))
    var actors=[]
    for i in 9:
        var cursor:=i>=6
        var obj=load("res://Pippi/scenes/monsters/hive_elites/"+("cursor" if cursor else "plate")+".tscn").instantiate()
        root.add_child(obj)
        obj.position=Vector2(256+(i%3)*512,451+floor(i/3)*480)
        obj.scale=Vector2.ONE*.90
        var a=obj.get_node("%Visuals")
        actors.append(a)
        a.set_process(false)
        a.status(1 if i<3 else (2 if i<6 else 0),4,true)
        a._process(1.0)
        if i<3:
            var o=load("res://Pippi/scenes/monsters/hive_elites/cherry.tscn").instantiate()
            root.add_child(o)
            o.position=obj.position+Vector2(122,-314)*.90
            o.scale=obj.scale
            var c=o.get_node("%Visuals")
            actors.append(c)
            c.set_process(false)
            c.attach(a,false)
            c._process(1.0)
        if i in [1,2,3,4,5]:
            var move=["","swallow","swallow","pounce1","catch","pounce2"][i]
            var id=a.begin_move(move,PackedVector2Array([Vector2(-246,-118)]),false)
            a._process(a.times().x*[0,.58,.93,.52,.92,1.0][i])
            if i==5:a.contact(id)
        if cursor:
            a.status([0,4,3][i-6],4,true)
            a._process(.8)
            if i==8:
                a.status(0,4,true)
                a._process(.17)
            if i==7:
                a.begin_move("finale2",PackedVector2Array([Vector2(-152,-121)]),false)
                a._process(.21)
    for j in 4:
        for a in actors:a.queue_redraw()
        await process_frame
        await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(OS.get_environment("B")+"/qa/poses.png")
    print("DONE")
    quit()
