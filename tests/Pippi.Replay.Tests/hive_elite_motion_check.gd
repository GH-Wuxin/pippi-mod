extends SceneTree
var checks:=0
var failures:=0
var frames:=0
func expect(ok:bool,what:String):
    checks+=1
    if not ok:
        failures+=1
        if failures<18:print("FAIL ",what)
func _initialize():call_deferred("go")
func spawn(kind:String):
    var o=load("res://Pippi/scenes/monsters/hive_elites/"+kind+".tscn").instantiate()
    root.add_child(o)
    var v=o.get_node("%Visuals")
    v.set_process(false)
    return v
func check_run(v,move:String,count:int,hz:int,fast:bool):
    var dt:=1.0/hz
    var goal:=Vector2(-824,-134)
    var spacing:float=(5.0 if move=="stream" else 4.0)/60.0
    var first:=-1
    var frame:=0
    v.status(count-2 if move=="finale" else 0,4,count!=3)
    for index in range(1,count+1):
        # The target's flinch must not move the already displayed pattern.
        var id=v.begin_move(move+str(index),PackedVector2Array([goal+Vector2(12*(index-1),0)]),fast)
        expect(v.hits==count and v.targets[0]==goal,"fixed run")
        while v.winding_up(id) and frame<3*hz:
            frame+=1
            frames+=1
            v._process(dt)
            await process_frame
        if index==1:first=frame
        var due:float=(index-1)*spacing*hz/v.pace
        expect(absf(frame-first-due)<=1.001,move+" accumulated spacing at "+str(hz))
        v.contact(id)
        v.contact(id)
        expect(v.last_note==index and v.recovering(id)==(index==count),"only last note recovers")
        v.art.n=v
        v.art.kind=move
        var pos:Vector2=v.art.route(v.marker,goal,v.cursor_time())
        expect(pos.distance_to(v.art.lane(goal,index))<.01,"pointer at confirmed centre")
        v.art.n=null
    while v.motion!="idle" and frame<4*hz:
        frame+=1
        v._process(dt)
        await process_frame
    expect(v.motion=="idle" and not v.recovering(v.ticket),"returned once")
func go():
    var target:=PackedVector2Array([Vector2(-824,-134),Vector2(-665,-171)])
    for hz in [30,60,120]:
        for fast in [false,true]:
            var dt:float=1.0/hz
            var plate=spawn("plate")
            var fruit=spawn("cherry")
            var cursor=spawn("cursor")
            fruit.get_parent().position=Vector2(122,-314)
            fruit.attach(plate,false)
            plate.status(1,4,true)
            cursor.status(0,4,true)
            for v in [plate,cursor]:
                var moves=["point1","stream1","stream2","stream3","stream4","finale1","finale2","finale3","finale4","finale5","finale6"] if v==cursor else ["catch","swallow","pounce1","pounce2","pounce3","pounce4","toss","graze"]
                for move in moves:
                    var ticket=v.begin_move(move,target,fast)
                    var times:Vector2=v.times()
                    var elapsed:=0.0
                    var contact:=0.0
                    var last:=0.0
                    var pace:float=v.pace
                    var start:Vector2=fruit.marker
                    while v.motion!="idle" and elapsed<3:
                        frames+=1
                        elapsed+=dt
                        v._process(dt)
                        fruit._process(dt)
                        if not v.winding_up(ticket) and not v.landed:
                            contact=elapsed
                            v.contact(ticket)
                            v.contact(ticket)
                            if v==cursor:v.end_run()
                            if move=="swallow":plate.status(2,4,true)
                            if move=="toss":
                                plate.status(1,4,true)
                                fruit.attach(plate,true)
                            if move=="point1":cursor.status(2,4,true)
                            if move=="stream4":cursor.status(4,4,true)
                        var u:float=2 if v.motion=="idle" else v.phase()
                        expect(u>=last and u<=2,move+" phase")
                        last=u
                        await process_frame
                        expect(v.marker.is_finite() and fruit.marker.is_finite(),"finite anchor")
                        if move=="swallow" and v.landed and u<1.12:
                            expect(fruit.marker.distance_to(start)>150,"fruit reaches mouth")
                    expect(contact>0 and absf(contact-times.x/pace)<dt+.0001,move+" contact")
                    expect(absf(elapsed-(times.x+times.y)/pace)<2*dt+.0001,move+" return")
                    expect(not v.recovering(ticket),move+" finished")
            for count in [3,4]:await check_run(cursor,"stream",count,hz,fast)
            for count in [2,4,6]:await check_run(cursor,"finale",count,hz,fast)
            cursor.status(0,4,true)
            expect(cursor.break_age==0 and cursor.old_combo==4,"break on loss")
            cursor._process(.19)
            cursor.status(0,4,true)
            expect(cursor.break_age>.18,"no duplicate break")
            var first=cursor.begin_move("stream1",target,fast)
            cursor._process(1.0)
            cursor.contact(first)
            cursor._process(1.1)
            expect(cursor.motion=="stream" and cursor.cursor_time()==0,"reaction holds the first centre")
            var second=cursor.begin_move("stream2",target,fast)
            expect(cursor.winding_up(second) and cursor.cursor_time()==0,"resume without skipping a note")
            cursor.end_run()
            expect(cursor.hits==1 and cursor.last_note==1,"interruption cancels remaining notes")
            cursor._process(1.1)
            expect(cursor.motion=="idle","interrupted run returns home")
            plate.miss()
            for v in [plate,fruit,cursor]:v.hurt()
            for j in hz:
                for v in [plate,fruit,cursor]:v._process(dt)
                await process_frame
            for v in [plate,fruit,cursor]:
                var id=v.begin_move("point1" if v==cursor else "catch",target,fast)
                v.fall()
                v.contact(id)
                expect(not v.landed and not v.winding_up(id),"interrupted")
            for j in hz:
                for v in [plate,fruit,cursor]:v._process(dt)
                await process_frame
            for v in [plate,fruit,cursor]:
                expect(v.modulate.a==0,"vanished")
                v.get_parent().queue_free()
            await process_frame
            print(hz," fast=",fast)
    print("frames=",frames," checks=",checks," failures=",failures)
    quit(1 if failures else 0)
