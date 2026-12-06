extends SceneTree

# Run with --headless --audio-driver Dummy from the imported project.
const MOVES={
    "serpent":["slide","reverse","bite","snap"],"tick":["polish","shine","bounce"],
    "stack":["jump","base","restack"],"mouse":["keep","cover","stamp"],
    "bird":["whistle","peck"],"monkey":["clap","overhead","down","encore"],
    "clam":["open","crash"],"clover":["leap","hop","hop_back","wind","finale","finale_back","wither"]}
var checks:=0
var errors:=0
var samples:=0
func check(ok:bool,msg:String):
    checks+=1
    if not ok:
        errors+=1
        if errors<12: print("FAIL ",msg)

func _initialize(): call_deferred("run")

func run():
    for s in MOVES:
        var scene=load("res://Pippi/scenes/monsters/ensemble/"+s+".tscn")
        for hz in [30,60,120]:
            for fast in [false,true]:
                for move in MOVES[s]:
                    var a=scene.instantiate()
                    root.add_child(a)
                    var v=a.get_node("%Visuals")
                    v.set_process(false)
                    v.sync(4,"",false)
                    var ticket=v.begin_move(move,PackedVector2Array([Vector2(-640,-102)]),fast)
                    check(ticket>0,move+" ticket")
                    var hits=0
                    var last=0.0
                    var dt=1.0/hz
                    var frames=0
                    var impact=0
                    while v.motion!="idle" and frames<2*hz and (v.winding_up(ticket) or not v.landed or v.recovering(ticket)):
                        v._process(dt)
                        frames+=1
                        if not v.winding_up(ticket) and not v.landed:
                            hits+=1
                            impact=frames
                            v.contact(ticket)
                            v.contact(ticket)
                            check(v.echo==move and is_equal_approx(v.phase(),1.0),move+" contact")
                        var q=2.0 if v.motion=="idle" else v.phase()
                        check(q>=last and q<=2,move+" phase")
                        last=q
                        samples+=1
                        await process_frame
                        check(v.art.anchor.is_finite(),move+" anchor")
                    var duration=v.TIMES[move]
                    var speed=1.54 if fast else 1.0
                    check(hits==1 and absf(impact*dt-duration.x/speed)<=dt+.0001,move+" wind-up")
                    check(absf(frames*dt-(duration.x+duration.y)/speed)<=2*dt+.0001,move+" recovery")
                    check(v.spent if move=="wither" else v.motion=="idle",move+" finish")
                    if move=="jump": check(v.launches==1,"duplicate contact")
                    v.fall()
                    v._process(.87)
                    check(not v.recovering(ticket) and not v.winding_up(ticket) and v.self_modulate.a<.01,move+" death")
                    a.queue_free()
                    await process_frame
        print(s," ok")
    print("samples=",samples," checks=",checks," failures=",errors)
    quit(0 if errors==0 else 1)
