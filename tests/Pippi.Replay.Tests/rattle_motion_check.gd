extends SceneTree
# No game client or speaker is needed. The recorded battles separately verify
# native damage, resource playback and the immediately updated attack intent.
var errors:=0
var samples:=0
var checks:=0
func expect(ok:bool,label:String):
    checks+=1
    if not ok:
        errors+=1
        if errors<10:print("FAIL ",label)

func _initialize():call_deferred("go")

func go():
    var scene=load("res://Pippi/scenes/monsters/ensemble/rattle_oni.tscn")
    for hz in [30,60,120]:
        for fast in [false,true]:
            var a=scene.instantiate()
            root.add_child(a)
            var v=a.get_node("%Visuals")
            v.set_process(false)
            var dt:float=1.0/hz
            v.pattern(5,5,0,false,false)
            v._process(.3)
            expect(v.show_lights==Vector2.ONE,"both choices open")
            for i in 5:
                v.tap(1+i%2,i==4)
                v.pattern(4-i,5,2-i%2,i==4,false)
                for j in ceili(hz*.63):
                    v._process(dt)
                    await process_frame
                expect(v.remaining==4-i,"rim count")
                if i<4:expect(v.show_lights[1-i%2]>.99 and v.show_lights[i%2]<.01,"next color")
            expect(v.knot>.999,"tied but still reversible")
            expect(v.find_children("*","Label",true,false).is_empty(),"no progress labels")
            for move in ["opening","roll_red","roll_blue","muffle","unwind","opening","roll_red","roll_blue","thunder","unwind"]:
                var id=v.begin_move(move,PackedVector2Array([Vector2(-810,-119)]),fast)
                var frames=0
                var impact=0
                var last=0.0
                while v.motion!="idle" and frames<2*hz:
                    v._process(dt)
                    frames+=1
                    if not v.winding_up(id) and not v.landed:
                        impact=frames
                        v.contact(id)
                        v.contact(id)
                        if move=="unwind":v.pattern(5,5,0,false,false)
                    await process_frame
                    var phase=2.0 if v.motion=="idle" else v.phase()
                    expect(phase>=last and phase<=2,move+" phase")
                    last=phase
                    for i in 2:expect(v.rig.balls[i].is_finite() and v.rig.mounts[i].is_finite(),move+" cord")
                    samples+=1
                var rate=1.54 if fast else 1.0
                var t=v.DUR[move]
                expect(impact>0 and absf(impact*dt-t.x/rate)<=dt+.0001,move+" contact")
                expect(absf(frames*dt-(t.x+t.y)/rate)<=2*dt+.0001,move+" recovery")
                if move=="muffle":expect(v.knot>.999,"stays tied through muffled hit")
                if move=="unwind":expect(v.knot<.001,"released")
            v.pattern(28,28,0,false,false)
            v._process(.1)
            await process_frame
            v.pattern(17,28,1,false,true)
            v._process(.21)
            expect(v.show_lights==Vector2.ZERO,"masked")
            var id=v.begin_move("thunder",PackedVector2Array(),fast)
            v.fall()
            v._process(1.15)
            expect(not v.winding_up(id) and not v.recovering(id) and v.self_modulate.a<.01,"death interruption")
            a.queue_free()
            await process_frame
            print("hz=",hz," fast=",fast," ok")
    print("samples=",samples," checks=",checks," failures=",errors)
    quit(0 if errors==0 else 1)
