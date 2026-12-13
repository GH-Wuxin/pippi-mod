extends SceneTree
const DIR="res://Pippi/scenes/monsters/"
const plans={
 "short":["drop","jack6"],"long":["hold","lift","loose","tail"],"mage":["early","late","tune"],
 "guardd":["key","hold","jack3","lift","faster"],
 "ryuta":["stomp","cheer4","cheer7","shout","bow","rally"],
 "agent":["point","dance6","pose","pose+dance","freeze","spin"],
 "chirou":["don2","rim5","cut","gem5","perfect","facet","gem+facet","facet+gem"],
 "taiko":["pair2","roll8","balloon","crush2","vent","bass","jab"]}
const info={"short":[5],"long":[1,0],"guardd":[0,3,1],"guardf":[1,1,4],"guardj":[2,4,1],"guardk":[3,3,4],"mage":[],"ryuta":[4,2],"agent":[4,3],"chirou":[5,2,1,18,1],"taiko":[6,3,2,2]}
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
    v._process(1.5)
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
# A follow-up begins on the actual impact pose, including mixed moves.
# Advancing even a zero delta can consume the previous frame's remainder.
func landmarks(v)->Array:
    match v.species:
        "agent":return [v.live_body.hip,v.live_body.mic.position,v.live_body.fingertip]
        "chirou":return [v.limbs.near_tip,v.limbs.far_tip,v.limbs.p.hip]
        "taiko":return [v.live_body._arm[0].fist,v.live_body._arm[1].fist]
        "ryuta":return [v.live_body._joint.WristN.global_position,v.live_body._joint.WristF.global_position]
        "guardd":return [v.live_body.rig.pos("CapHinge"),v.live_body.rig.pos("WristL"),v.live_body.rig.pos("WristR")]
    return []

func check_transition(v,previous:Array,label:String):
    if previous.is_empty():return
    if v.species=="chirou":v.sample_visual()
    var current:=landmarks(v)
    for i in previous.size():
        check(previous[i].distance_to(current[i])<.08,label+" join "+str(i))

func check_guards():
    for lane in "dfjk":
        var v=spawn("guard"+lane)
        var rig=v.live_body.rig
        var left:Vector2=rig.pos("ToeL")
        var right:Vector2=rig.pos("ToeR")
        var prior:=[]
        var still:=0
        var longest:=0
        var slide:=0.0
        for step in 480:
            v._process(1./60.)
            var now:=[rig.pos("CapHinge"),rig.pos("WristL"),rig.pos("WristR")]
            var change:=0.0
            for j in prior.size():change=maxf(change,prior[j].distance_to(now[j]))
            still=still+1 if change<.0001 else 0
            longest=maxi(longest,still)
            slide=maxf(slide,maxf(left.distance_to(rig.pos("ToeL")),right.distance_to(rig.pos("ToeR"))))
            prior=now
        check(slide<.01,lane+" planted toes")
        check(longest<6,lane+" idle motion")
        v.get_parent().queue_free()
        await process_frame

func check_exit(v,k:String):
    var hand:=Vector2.ZERO
    var grip:=Vector2.ZERO
    if k=="agent":
        v.sequence(1,1,"spin")
        v.begin_move("spin",PackedVector2Array(),false)
        v._process(.75*v.TIMES.spin.x)
        hand=v.live_body.mic.position
        grip=v.live_body.mic.global_position-v.live_body.body.bones.far_hand.global_position
    v.fall()
    check(v.dead and not v.landed,k+" interruption")
    if v.live_body:check(not v.live_body.visible,k+" old body hidden")
    if k=="agent":
        check(v._exit_show.hand.position.distance_to(hand)<.01,"microphone transfer")
        check(v._exit_show.body.open_palm.visible,"flourish handoff")
        v._process(.04)
        var wrist:Vector2=v._exit_show.body.bones.far_hand.global_position
        check((wrist+grip).distance_to(v._exit_show.hand.global_position)<.02,"grip during interrupted pose")
        v._process(1.06)
        check(v._exit_show.releases==1,"microphone released once")
    elif k=="chirou":
        v._process(2.15)
        check(v.modulate.a==0,"Chirou fade")
    else:
        var exit_clip=v.authored_defeat
        check(exit_clip!=null and exit_clip.visible,k+" authored defeat")
        if exit_clip:
            v._process(exit_clip._length+.01)
            check(exit_clip.sample(v.death_age),k+" final frame")

func go():
    if OS.get_environment("POSES")=="1":
        await poses()
        quit();return
    await check_guards()
    var goal:=PackedVector2Array([Vector2(-691,-149),Vector2(-966,-121)])
    for hz in [30,60,120]:
        for fast in [false,true]:
            var dt:float=1.0/hz
            for k in plans:
                var v=spawn(k)
                check(v.limbs!=null if k=="chirou" else v.live_body!=null,k+" active rig")
                for move in plans[k]:
                    var phrase:=String(move).split("+")
                    var key:String=phrase[0].rstrip("0123456789")
                    var total:=maxi(phrase.size(),phrase[0].substr(key.length()).to_int())
                    var frames:=0
                    var first:=0
                    var id:=0
                    var previous:=[]
                    for j in total:
                        if phrase.size()>1:key=phrase[j]
                        v.sequence(j+1,total,key)
                        id=v.begin_move(key,goal,fast)
                        check(id>0,key)
                        check_transition(v,previous,key)
                        while v.winding_up(id) and frames<hz*4:
                            frames+=1
                            v._process(dt)
                            await process_frame
                        check(frames<hz*4,key+" bounded")
                        if j==0:first=frames
                        check(absf(frames-first-j*v.spacing*hz/v.pace)<1.001,key+" interval")
                        v.contact(id);v.contact(id)
                        check(v.landed,key+" contact")
                        previous=landmarks(v)
                    v.end_sequence(id)
                    while v.recovering(id) and frames<hz*5:
                        frames+=1
                        v._process(dt)
                        await process_frame
                    check(v.motion=="idle",key+" return")
                check_exit(v,k)
                v.get_parent().queue_free()
                await process_frame
            print(hz," fast=",fast)
    print("checks=",count," failures=",bad)
    quit(1 if bad else 0)
