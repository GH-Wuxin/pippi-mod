extends "res://Pippi/scenes/monsters/finale/actor.gd"
## Agent J only. Do not time or gate combat on this optional presentation.
const ExitShow = preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/exit_show.gd")
var _exit_show: Node2D
func _draw():
	if not dead:
		super._draw()

func fall():
	if dead: return
	var grip := Vector2(88,-301)
	var angle := deg_to_rad(-158.0)
	var start := {}
	if live_body:
		grip = live_body.mic.position
		angle = live_body.mic.rotation
		for slot in live_body.body.bones:
			var bone: Bone2D = live_body.body.bones[slot]
			start[slot] = global_transform.affine_inverse() * bone.global_transform
	super.fall()
	_exit_show = ExitShow.new()
	_exit_show.name = "AgentJLastBeat"
	add_child(_exit_show)
	_exit_show.body.entry_pose = start
	_exit_show.body.entry_open = live_body != null and live_body.body.open_palm.visible
	_exit_show.begin(grip,angle)
	queue_redraw()

func _process(dt:float):
	if not dead:
		super._process(dt)
		return
	death_age+=dt
	if _exit_show!=null:
		_exit_show.sample(death_age)
	if death_age>=1.05: set_process(false) # keep the authored grounded hold until native removal.
