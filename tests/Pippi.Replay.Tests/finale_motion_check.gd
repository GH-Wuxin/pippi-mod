extends SceneTree
const DIR="res://Pippi/scenes/monsters/"
const plans={
 "short":["drop","jack6"],"long":["hold","lift","loose","tail"],"mage":["early","late","tune"],
 "guardd":["key","hold","jack3","lift","faster"],
 "ryuta":["stomp","cheer4","cheer7","shout","bow","rally"],
 "agent":["point","dance6","pose","freeze","spin"],
 "chirou":["don","rim5","cut","gem5","perfect","facet"],
 "taiko":["pair2","roll8","balloon","crush2","vent","bass","jab"]}
const info={"short":[5],"long":[1,0],"guardd":[0,3,1],"mage":[],"ryuta":[4,2],"agent":[4,3],"chirou":[5,2,1,18,1],"taiko":[6,3,2,2]}
var count:=0
var bad:=0
func _initialize():call_deferred("go")
func check(ok:bool,what:String):
    count+=1
    if not ok:
        bad+=1
        if bad<12:print("FAIL ",what)
func spawn(k:String):
    var o=load(DIR+"finale/"+k+".tscn").instantiate()
    root.add_child(o)
    var v=o.get_node("%Visuals")
    v.set_process(false)
    v.status("LATE_MOVE",PackedInt32Array(info[k]),true,false)
    v._process(1)
    return v
func poses():
    root.size=Vector2i(1800,1600)
    root.content_scale_size=root.size
    RenderingServer.set_default_clear_color(Color("252334"))
    for j in 16:
        var k=plans.keys()[j%8]
        var v=spawn(k)
        v.get_parent().position=Vector2(231+450*(j%4),375+400*floori(j/4.0))
        v.get_parent().scale=Vector2.ONE*.82
        if j>=8:
            var key=["jack","lift","late","key","shout","pose","rim","pair"][j-8]
            v.sequence(1,1,key)
            var id=v.begin_move(key,PackedVector2Array(),false)
            v._process(v.TIMES[key].x)
            v.contact(id)
        v.queue_redraw()
    for j in 4:
        await process_frame
        await RenderingServer.frame_post_draw
    root.get_texture().get_image().save_png(OS.get_environment("B")+"/qa/poses.png")
    print("POSES DONE")
func go():
    if OS.get_environment("POSES")=="1":
        await poses()
        quit();return
    var goal:=PackedVector2Array([Vector2(-691,-149),Vector2(-966,-121)])
    for hz in [30,60,120]:
        for fast in [false,true]:
            var dt:float=1.0/hz
            for k in plans:
                var v=spawn(k)
                for move in plans[k]:
                    var key:String=move.rstrip("0123456789")
                    var total:=maxi(1,move.substr(key.length()).to_int())
                    var frames:=0
                    var first:=0
                    var id:=0
                    for j in total:
                        v.sequence(j+1,total,key)
                        id=v.begin_move(key,goal,fast)
                        check(id>0,key)
                        while v.winding_up(id) and frames<hz*4:
                            frames+=1
                            v._process(dt)
                            await process_frame
                        check(frames<hz*4,key+" bounded")
                        if j==0:first=frames
                        check(absf(frames-first-j*v.spacing*hz/v.pace)<1.001,key+" interval")
                        v.contact(id);v.contact(id)
                        check(v.landed,key+" contact")
                    v.end_sequence(id)
                    while v.recovering(id) and frames<hz*5:
                        frames+=1
                        v._process(dt)
                        await process_frame
                    check(v.motion=="idle",key+" return")
                v.fall();v._process(.95)
                check(v.modulate.a==0,k+" death")
                v.get_parent().queue_free()
                await process_frame
            print(hz," fast=",fast)
    print("checks=",count," failures=",bad)
    quit(1 if bad else 0)
