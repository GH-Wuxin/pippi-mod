extends SceneTree
# Load the two scenes independently, as the game's background loader does.
const ROOM := "res://Pippi/scenes/monsters/taiko_works/drum_loft.tscn"
const ENEMY := "res://Pippi/scenes/monsters/finale/taiko.tscn"
var checked := 0
var failures := 0

func _initialize() -> void:
	call_deferred("run")

func check(ok: bool, label: String) -> void:
	checked += 1
	if not ok:
		failures += 1
		print("FAIL ",label)

func encounter() -> Node2D:
	var parent := Node2D.new()
	root.add_child(parent)
	var field := Node2D.new()
	field.name = "CombatSceneContainer"
	parent.add_child(field)
	field.add_child(load(ROOM).instantiate())
	field.add_child(load(ENEMY).instantiate())
	return field

func run() -> void:
	var field := encounter()
	var other := encounter()
	var loft = field.get_node("TaikoDrumLoft")
	var quiet = other.get_node("TaikoDrumLoft")
	var boss = field.get_node("FinaleActor/Visuals")
	boss.set_process(false)
	loft.set_process(false)
	await process_frame
	check(loft.listener == boss, "bind own actor")
	check(quiet.listener != boss, "other room isolated")
	check(loft.z_index < -30 and loft.mouse_filter == Control.MOUSE_FILTER_IGNORE,"behind playfield")
	check(loft.light != quiet.light,"independent lamp materials")
	boss.status("CRUSH_MOVE",PackedInt32Array([5,3,2,2]),false,true)
	boss._process(.7)
	loft._process(.7)
	boss.cue("pop")
	check(loft.heat==0 and loft.charge==0 and loft._exhaust==0,"masked indicators")
	boss.status("CRUSH_MOVE",PackedInt32Array([5,3,2,2]),false,false)
	loft._process(.7)
	check(loft.heat==2 and loft.charge==1,"loaded chamber")
	boss.status("CRUSH_MOVE",PackedInt32Array([5,5,2,2]),false,false)
	boss.cue("pop")
	check(loft.charge==0 and loft._exhaust==1,"release")
	boss.status("",PackedInt32Array([0,0,1,1]),false,false)
	var hits := 0
	for rate in [30,60,120]:
		for fast in [false,true]:
			var dt: float = 1.0/rate
			for plan in [["pair",2],["roll",8],["balloon",1],["crush",2],["crush",1],["bass",1]]:
				var key: String = plan[0]
				var count: int = plan[1]
				var id := 0
				for i in range(1,count+1):
					boss.sequence(i,count,key)
					id = boss.begin_move(key,PackedVector2Array(),fast)
					var step := 0
					while boss.winding_up(id) and step < 2*rate:
						boss._process(dt)
						loft._process(dt)
						step += 1
					check(loft.strikes == hits,key+" silent windup")
					boss.contact(id)
					boss.contact(id)
					hits += 1
					check(loft.strikes == hits,key+" one event per beat")
					if key == "bass":
						check(loft.chimes._age == Vector2.ZERO,"bass uses both mallets")
					elif key != "balloon":
						check(loft.chimes._age[i%2] == 0.0,key+" uses correct mallet")
				boss.end_sequence(id)
				for step in rate:
					if not boss.recovering(id): break
					boss._process(dt)
					loft._process(dt)
				check(boss.motion=="idle",key+" recovered")
	check(quiet.strikes==0,"no events crossed rooms")
	boss.fall()
	for j in 324:
		boss._process(1./60.)
		loft._process(1./60.)
	check(loft.shutdown>=5.3 and quiet.shutdown==0,"only the defeated room stops")
	check(absf(loft.chimes._swing(0)+1.88)<.001 and absf(loft.chimes._swing(1)+1.88)<.001,"mallets at rest")
	print("Taiko loft checks=",checked," beats=",hits," failures=",failures)
	quit(1 if failures else 0)
