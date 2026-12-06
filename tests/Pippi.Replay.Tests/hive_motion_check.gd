extends SceneTree

const MOVES={"cherry":["run","dive1","dive2","dive3"],"orange":["climb","roll","drop"],
    "banana":["ripen","rain1","rain2","rain3","rain4","one"],"giant":["lift","accent1","accent2","accent3","boom"],
    "roll_grub":["grow","beat1","beat4","beat7"],"key_z":["press","release","solo","tap"],
    "key_x":["release","press","tap","solo"],"ghost":["rise","fade","dig"]}
var checks:=0
var errors:=0
var frames:=0
func expect(ok:bool,what:String):
    checks+=1
    if not ok:
        errors+=1
        if errors<12:print("FAIL ",what)
func _initialize():call_deferred("test")
func test():
    for hz in [30,60,120]:
        for fast in [false,true]:
            for species in MOVES:
                var a=load("res://Pippi/scenes/monsters/act2/"+species+".tscn").instantiate()
                root.add_child(a)
                var v=a.get_node("%Visuals")
                v.set_process(false)
                v.state(species=="key_x",true,false,3,"",true,null)
                var dt:float=1.0/hz
                for k in MOVES[species]:
                    var id=v.begin_move(k,PackedVector2Array([Vector2(-655,-124),Vector2(-839,-173)]),fast)
                    var step=0
                    var last=0.0
                    var strike=0
                    var times:Vector2=v.TIMES[v.motion]
                    while v.motion!="idle" and step<hz*3:
                        step+=1
                        frames+=1
                        v._process(dt)
                        if not v.winding_up(id) and not v.landed:
                            strike=step
                            v.contact(id)
                            v.contact(id)
                        var phase=2.0 if v.motion=="idle" else v.phase()
                        expect(phase>=last and phase<=2,"phase "+k)
                        last=phase
                        await process_frame
                        expect(v.marker.is_finite(),"anchor "+k)
                    var speed=1.55 if fast else 1.0
                    expect(strike>0 and absf(strike*dt-times.x/speed)<dt+.0001,"contact "+k)
                    expect(absf(step*dt-(times.x+times.y)/speed)<2*dt+.0001,"length "+k)
                    expect(not v.recovering(id),"idle "+k)
                v.state(true,false,species=="ghost",7,"",true,null)
                if species=="ghost":v.republish()
                v.hurt()
                for j in hz:
                    v._process(dt)
                    await process_frame
                expect(v.segments==7,"full roll")
                var id=v.begin_move(MOVES[species][0],PackedVector2Array(),fast)
                v.heroes=PackedVector2Array([Vector2(-640,-120)])
                v.fall()
                v.contact(id)
                expect(not v.winding_up(id) and not v.recovering(id),"death interrupts")
                for j in ceili(hz*1.06):
                    v._process(dt)
                    await process_frame
                expect(v.modulate.a==0,"vanish")
                a.queue_free()
                await process_frame
            print(hz," fast=",fast)
    print("frames=",frames," checks=",checks," failures=",errors)
    quit(0 if errors==0 else 1)
