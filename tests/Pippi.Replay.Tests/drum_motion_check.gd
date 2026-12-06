extends SceneTree

# Run from the imported project with --headless --audio-driver Dummy --script
# res://tests/Pippi.Replay.Tests/drum_motion_check.gd. No game client is needed.
var failures := 0
var checks := 0

func _initialize() -> void:
    call_deferred("_run")

func check(value: bool, label: String) -> void:
    checks += 1
    if not value:
        failures += 1
        if failures < 12: print("FAIL ",label)

func points(b) -> Array:
    var m = b.joints
    var result = [Vector2(m.body.x,m.body.y)]
    for i in 2:
        if b.blue:
            b.rig.bend_ear(i,m)
            result.append(b.rig.tips[i])
        else:
            result.append(Vector2(m.feet[i].x,m.feet[i].y))
    return result

func _run() -> void:
    for color in ["red","blue"]:
        var scene = load("res://Pippi/scenes/monsters/"+color+"_drum_beast.tscn")
        var a = scene.instantiate()
        root.add_child(a)
        var b = a.get_node("Visuals")
        b.set_process(false)
        var kinds = ["don","gather","big"] if color=="red" else ["brace","left","right","rim"]
        for fps in [30,60,120]:
            for fast in [false,true]:
                for kind in kinds:
                    var id = b.begin_move(kind,PackedVector2Array(),fast)
                    var previous = points(b)
                    var peak := 0.0
                    var contacts := 0
                    var frames := 0
                    while b.motion != "idle" and frames < 2*fps:
                        b._process(1.0/fps)
                        if not b.winding_up(id) and not b.landed:
                            b.contact(id)
                            contacts += 1
                            var p = points(b)
                            if kind=="brace": check(p[1].x > 10 and p[2].x < -10,"ears cross")
                            if kind in ["left","right","rim"]:
                                for i in 2:
                                    if (i==0 and kind=="right") or (i==1 and kind=="left"): continue
                                    var tip: Vector2 = p[i+1]
                                    check(absf(absf(tip.x)-36)<10 and absf(tip.y)<12,"ear lands on rim")
                            if kind=="big": check(absf(p[1].y)+absf(p[2].y)<.001,"both feet land together")
                        var current = points(b)
                        for i in 3:
                            check(current[i].is_finite(),"finite joint")
                            peak = maxf(peak,current[i].distance_to(previous[i]))
                        previous = current
                        frames += 1
                    check(contacts==1 and b.motion=="idle","one contact and complete recovery")
                    if fps==60: print(color," ",kind," fast=",fast," frames=",frames," peak joint travel=",snappedf(peak,.01))
        for kind in kinds:
            # Compare both sides of the return to idle with the same breathing phase.
            b.joints.sample(b.blue,kind,b.END[kind],1.7,9,0)
            var end = points(b)
            b.joints.sample(b.blue,"idle",0,1.7,9,0)
            var idle = points(b)
            for i in 3: check(end[i].distance_to(idle[i])<.001,"continuous return to idle")
        var ticket = b.begin_move(kinds[0],PackedVector2Array(),false)
        b._process(.14)
        var before = points(b)
        b.fall()
        b.contact(ticket)
        var after = points(b)
        for i in 3: check(before[i].distance_to(after[i])<.001,"fall starts at interrupted pose")
        b._process(.87)
        check(b.motion=="dead" and b.fade==0.0,"death completes")
        a.queue_free()
        await process_frame
    print("DONE checks=",checks," failures=",failures)
    quit(1 if failures else 0)
