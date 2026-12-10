extends "res://Pippi/scenes/monsters/finale/actor.gd"
## Agent J only. Do not time or gate combat on this optional presentation.
const ExitShow = preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/exit_show.gd")
var _exit_show: Node2D
var _last_grip := Vector2(88,-301)
var _last_angle := deg_to_rad(-158.0)
func _draw():
	if dead: return
	super._draw()
	# The stock renderer's sampled final shoulder, including active interrupted attacks.
	if sheet == null: return
	var v:Vector2=(Vector2(515,252)-Vector2(428,1006))*.341
	var w:=clampf(-v.y/195.,0.,1.)
	var p:Vector2=v+art.shift*w+Vector2(art.hip*sin(w*PI)-v.y*art.lean*w,0.)
	var ready=.5+.5*art.breath
	var a:float=-12+7*ready
	if motion in ["pose","shout","rally"]:a-=21*art.pressure
	if motion in ["dance","cheer"]:
		var drive:=1.0 if beat_no%2==1 else -1.0
		if beat_no!=1 and art.u<1:drive*=lerpf(-1,1,smoothstep(.08,.86,art.u))
		a-=14*drive*art.pressure
	if motion=="spin":a+=14*sin(PI*art.enter)*art.lift
	var rot:=deg_to_rad(a)
	var frame:=Transform2D(deg_to_rad(2*art.hit),Vector2(17*art.hit,0))
	_last_grip=frame*(p+((Vector2(1108,386)-Vector2(1342,471))*Vector2(-.305,.305)).rotated(rot))
	_last_angle=Vector2(-.875,-.484).angle()+rot+deg_to_rad(2*art.hit)
func fall():
	if dead:return
	super.fall() # authentic death sound, invalidates active run, idempotent.
	_exit_show=ExitShow.new()
	_exit_show.name="AgentJLastBeat"
	add_child(_exit_show)
	_exit_show.begin(_last_grip,_last_angle)
	queue_redraw()
func _process(dt:float):
	if not dead:
		super._process(dt)
		return
	death_age+=dt
	if _exit_show!=null:
		_exit_show.sample(death_age)
	if death_age>=1.05: set_process(false) # keep the authored grounded hold until native removal.
