extends SceneTree
var errors:=0
var checks:=0
var frames:=0
func expect(ok:bool,what:String):
    checks+=1
    if not ok:
        errors+=1
        if errors<10:print("FAIL ",what)
func _initialize():call_deferred("go")
func go():
    var scene=load("res://Pippi/scenes/monsters/main_menu/menu.tscn")
    for hz in [30,60,120]:
        for fast in [false,true]:
            var a=scene.instantiate()
            root.add_child(a)
            var v=a.get_node("%Visuals")
            v.set_process(false)
            var dt:float=1.0/hz
            expect(not v.waiting,"standalone bestiary is open")
            v.select_row(0,false,false,true,true)
            expect(v.waiting,"room starts with cookie alone")
            v.enter_menu(.98,fast)
            expect(not v.waiting,"open on welcome")
            v.select_row(0,false,true,true)
            for j in ceili(2.35*hz):
                v._process(dt)
                if j==int(.6*hz):expect(not v.greeted and not v.ordered,"leave room for banner")
                await process_frame
            expect(v.greeted and v.ordered,"welcome and slide")
            expect(v.visible_row()==0 and v.pointer==1.0,"open Play")
            for row in 3:
                v.select_row(row,true,true,true)
                v._process(.2)
                expect(v.visible_row()==(row+1)%3 and v.row==row,"aim")
                v.select_row(row,false,true,true)
                v._process(.2)
                expect(v.visible_row()==row,"cancel")
            v.select_row(-1,false,false,true)
            v._process(.24)
            expect(v.pointer==0 and v.lit.max()==0,"FL")
            v.select_row(3,false,false,true,false,3)
            expect(v.visible_row()==3 and v.filled==3 and not v.voice_started,"locked Exit without farewell")
            for k in v.TIMES:
                var id=v.begin_move(k,PackedVector2Array([Vector2(-720,-119)]),fast)
                var elapsed:=0
                var impact:=0
                var last:=0.0
                while v.motion!="idle" and elapsed<2*hz:
                    elapsed+=1
                    frames+=1
                    v._process(dt)
                    if not v.winding_up(id) and not v.landed:
                        impact=elapsed
                        v.contact(id)
                        v.contact(id)
                    await process_frame
                    var p=2 if v.motion=="idle" else v.phase()
                    expect(p>=last and p<=2,k+" phase")
                    expect(v.art.centre.is_finite() and v.art.scale>0,k+" geometry")
                    last=p
                var speed=1.55 if fast else 1.0
                var times=v.TIMES[k]
                expect(impact>0 and absf(impact*dt-times.x/speed)<=dt+.0001,k+" contact")
                expect(absf(elapsed*dt-(times.x+times.y)/speed)<=2*dt+.0001,k+" duration")
            var id=v.begin_move("edit",PackedVector2Array(),fast)
            v.fall()
            for j in ceili(2.34*hz):
                v._process(dt)
                await process_frame
            expect(v.visible_row()==3 and v.voice_started,"Exit and voice")
            expect(not v.winding_up(id) and not v.recovering(id),"interrupted")
            a.queue_free()
            await process_frame
            var instant=scene.instantiate()
            root.add_child(instant)
            var skip=instant.get_node("%Visuals")
            skip.fall(true)
            expect(skip.voice_started and skip.visible_row()==3,"instant exit starts immediately")
            instant.queue_free()
            await process_frame
            print(hz," fast=",fast)
    print("frames=",frames," checks=",checks," failures=",errors)
    quit(0 if errors==0 else 1)
