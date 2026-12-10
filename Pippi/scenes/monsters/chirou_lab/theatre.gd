extends Control
const SCORE=preload("res://Pippi/scenes/monsters/chirou_lab/stage_score.gd")
const ART="res://Pippi/scenes/monsters/chirou_lab/facet-theatre.jpg"
var decals:Dictionary={}
var seen:=Rect2()
var tex:Texture2D
var kind:="idle";var phase:=0.;var elapsed:=0.;var beat:=1;var since_hit:=20.;var after:=0.
func _ready():
	mouse_filter=Control.MOUSE_FILTER_IGNORE
	tex=load(ART)
	for id in ["organ-case","organ-left","organ-right"]:decals[id]=load("res://Pippi/scenes/monsters/chirou_lab/"+id+".png")
	add_to_group("chorus_chirou_clockwork_stage");set_process(true)
	get_viewport().size_changed.connect(reframe)
	reframe.call_deferred()
func reframe():
	if not is_inside_tree():return
	# BaseLib intentionally installs a 2880x1350 overscan layer in its 1920x1080
	# combat canvas. Map the stage to the initial *visible* field and only reframe
	# on a resize, not per camera motion (the hall should not stick to the HUD).
	var vi:=get_viewport_rect()
	var inv:=get_global_transform_with_canvas().affine_inverse()
	var aa:=inv*vi.position;var bb:=inv*vi.end
	seen=Rect2(aa,bb-aa).abs()
	queue_redraw()
func cue(k:String,p:float,n:int):
	kind=k;phase=p;beat=n
func impact():since_hit=0.
func _process(dt:float):
	elapsed+=dt;since_hit+=dt;after=SCORE.gate_step(after,kind,phase,dt);queue_redraw()
func v(x:Array)->Vector2:return Vector2(x[0],x[1])
func c(x:Array)->Color:return Color(x[0],x[1],x[2],x[3])
func _draw():
	if not tex:return
	var f:=seen if seen.size.x>1. and seen.size.y>1. else Rect2(Vector2.ZERO,size)
	var fit:=maxf(f.size.x/1120.,f.size.y/624.);var off:=f.position+(f.size-Vector2(1120,624)*fit)*.5
	draw_set_transform(off,0,Vector2.ONE*fit)
	draw_texture_rect(tex,Rect2(0,0,1120,624),false)
	for cmd in SCORE.compose(kind,phase,elapsed,beat,since_hit,after):
		match cmd[0]:
			"i":
				var dest:Array=cmd[2];draw_texture_rect(decals[cmd[1]],Rect2(dest[0],dest[1],dest[2],dest[3]),false)
			"l":draw_line(v(cmd[1]),v(cmd[2]),c(cmd[3]),cmd[4],true)
			"p":
				var pts:=PackedVector2Array()
				for q in cmd[1]:pts.append(v(q))
				draw_colored_polygon(pts,c(cmd[2]))
			"a":
				var pts:=PackedVector2Array();var cent:=v(cmd[1]);var radius:=v(cmd[2]);var n:=maxi(7,ceili(absf(cmd[4]-cmd[3])*12))
				for i in (n+1):pts.append(cent+Vector2.from_angle(lerpf(cmd[3],cmd[4],float(i)/n))*radius)
				draw_polyline(pts,c(cmd[5]),cmd[6],true)
