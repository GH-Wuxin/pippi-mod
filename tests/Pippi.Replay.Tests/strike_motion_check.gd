extends SceneTree
# Sample the real render transforms, including body tilt and the wrist joint.
# No time remapping is done in this test.
class Probe extends "res://Pippi/scenes/monsters/act2/paint.gd":
    var tip:=Vector2.ZERO
    var target:=Vector2.ZERO
    var finger:=Vector2.ZERO
    var press_y:=0.0
    var side:=-1
    var centre:=Vector2.ZERO
    func giant_joint_probe(p:Vector2,angle:float,s:float,x:float,y:float)->Vector2:
        return p+Vector2(x*(1-squash),y*(1+squash)).rotated(deg_to_rad(angle))*s
    func piece(bounds:Rect2,pivot:Vector2,at:Vector2,s:float,angle:=0.0,x:=1.0,y:=1.0,_tint:=Color.WHITE,_outline:=PackedVector2Array()):
        if pivot==Vector2(163,166):
            target=giant_joint_probe(at,angle,s/.79,-101 if side<0 else -27,26)
        if pivot==Vector2(100,360) and y==side:
            tip=at+Vector2(342.1*s*x,0).rotated(deg_to_rad(angle))
        if pivot==Vector2(448,412):finger=at-Vector2(-6,-34).rotated(deg_to_rad(angle))
        if pivot==Vector2(124,129) or pivot==Vector2(380,129):press_y=at.y
        if pivot==Vector2(382,134) or pivot==Vector2(130,133):centre=at
var result={}
var failures:=0
func check(ok:bool,why:String):
    if not ok:
        print("FAIL ",why)
        failures+=1
func _initialize():call_deferred("run")
func run():
    for spec in [["giant","boom",-1],["giant","boom",1],["giant","accent1",-1],["giant","accent2",1],["cherry","dive1",-1],["orange","drop",-1],["key_z","press",-1],["key_x","tap",-1]]:
        var a=load("res://Pippi/scenes/monsters/act2/"+spec[0]+".tscn").instantiate()
        root.add_child(a)
        var v=a.get_node("%Visuals")
        var probe=Probe.new()
        v.art=probe
        probe.side=spec[2]
        v.set_process(false)
        v.state(spec[0]=="key_x",true,false,3,"",true,null)
        v._process(.83)
        var ticket=v.begin_move(spec[1],PackedVector2Array([Vector2(-720,-118)]),false)
        var duration:float=v.TIMES[v.motion].x
        # Place sample zero so the final 1/120 s interval ends exactly on contact.
        var initial:float=duration-(ceili(duration*120-1e-6)-1)/120.0+1e-8
        var frames=[]
        var strict:=OS.get_environment("BASELINE")!="1"
        var k:=0
        var contact:=-1
        while v.motion!="idle" and k<220:
            v._process(initial if k==0 else 1.0/120.0)
            if not v.winding_up(ticket) and not v.landed:
                contact=k
                v.contact(ticket)
            await process_frame
            await process_frame
            var p:Vector2=probe.tip if spec[0]=="giant" else probe.centre
            if spec[0].begins_with("key"):p=probe.finger
            frames.append([p.x,p.y,probe.target.x,probe.target.y,probe.press_y])
            k+=1
        var key:String=spec[1]+str(spec[2])
        result[key]={"contact":contact,"frames":frames}
        check(contact>6 and k<220,"completed "+key)
        var t=frames[contact]
        var err:=Vector2(t[0]-t[2],t[1]-t[3]).length()
        var early:=travel(frames,contact-8,contact-4)
        var late:=travel(frames,contact-4,contact)
        var last:=travel(frames,contact-1,contact)
        print(key," earlier 33ms=",snappedf(early,.1)," final 33ms=",snappedf(late,.1)," last step=",snappedf(last,.1)," gap=",snappedf(err,.1) if spec[0]=="giant" else "-")
        if strict:
            if spec[0]=="giant":
                check(err<1.0,key+" lands on drumhead")
                check(late>early*1.12 and last>1,key+" accelerates to contact")
                check(travel(frames,contact,contact+2)<late*.28,key+" short compression")
            if spec[0] in ["cherry","orange"]:
                check(late>early*1.10 and last>12,key+" no braking on approach")
            if spec[0].begins_with("key"):
                check(absf(t[1]-t[4]+42)<.1,key+" pressed at contact")
                for f in frames.slice(0,contact):
                    if f[4]>-105:check(absf(f[1]-f[4]+42)<.1,key+" finger drives depressed key")
        a.queue_free()
        await process_frame
    var tag:="old" if OS.get_environment("BASELINE")=="1" else "new"
    var dir:=OS.get_environment("TRACE_DIR")
    if not dir.is_empty():
        var f=FileAccess.open(dir+"/"+tag+"-positions.json",FileAccess.WRITE)
        f.store_string(JSON.stringify(result));f.close()
    print("failures=",failures)
    quit(1 if failures else 0)
func travel(rows:Array,a:int,b:int)->float:
    var d:=0.0
    for i in range(a,b):
        d+=Vector2(rows[i+1][0]-rows[i][0],rows[i+1][1]-rows[i][1]).length()
    return d
