extends Control
## Moon escapement. The theatre is a single, encounter-local canvas, relative
## Z=-30 from theatre.tscn. Every ornament stays on this item; only the painted
## hall is a separate child (-1). Nothing in this script owns battle timing.
const DIR := "res://Pippi/scenes/monsters/chirou_lab/"
const SCORE = preload(DIR+"stage_score.gd")
const ART = preload(DIR+"facet-theatre.jpg")
const GLASS = preload(DIR+"moon_glass.gdshader")
const BRASS = preload(DIR+"astrolabe.svg")
const CASE = preload(DIR+"organ-case.png")
const LEFT = preload(DIR+"organ-left.png")
const RIGHT = preload(DIR+"organ-right.png")
const SPACE := Vector2(1120,624)
const CENTER := Vector2(596,186)
const GOLD := Color("ffcd80")
const CYAN := Color("64e4ff")
const RED := Color("ff7390")
const CREAM := Color("ffeccc")
const DIAL := Rect2(0,0,128,128)
const GEAR := Rect2(128,0,128,128)
const ROSE := Rect2(256,0,128,128)
const SOFT := Rect2(384,0,128,128)
const GLINT := Rect2(0,192,64,64)
const PIVOT := Rect2(64,192,64,64)
const ROD := Rect2(256,256,128,16)
const CHAIN := Rect2(256,278,128,16)
const MOUNT := Rect2(256,128,128,128)
const FINIAL := Rect2(384,128,128,128)
const FOOT := Rect2(256,324,128,40)
const RIM_BACK := Rect2(0,256,256,64)
const RIM_FRONT := Rect2(0,320,256,64)

# The live actor calls cue/impact after its existing pose and contact decisions.
# No prediction, no turn or RNG access. Even an FL-hidden score stays hidden.
var kind := "idle"
var phase := 0.0
var beat := 1
var since_hit := 20.0
var elapsed := 0.0
var after := 0.12
var seen := Rect2()
var _plate := Sprite2D.new()
var _light := ShaderMaterial.new()
var _fit := 1.0
var _off := Vector2.ZERO
var _accum := 0.0
var _angle := 0.0
var _wheel := .0
var _closed := 0.0
var _pulse := 0.0
var _kick := 0.0
var _cool := 0.0
var _gilt := 0.0
var _hit_color := GOLD
var _ray := Vector2.ZERO
var _brass := Color.WHITE
var _spark := 0.0

func _ready():
	mouse_filter=Control.MOUSE_FILTER_IGNORE
	texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_plate.name="OpalineGlass"
	_plate.texture=ART
	_plate.z_index=-1
	_light.shader=GLASS
	_plate.material=_light
	add_child(_plate)
	add_to_group("chorus_chirou_clockwork_stage")
	get_viewport().size_changed.connect(reframe)
	reframe()
	reframe.call_deferred()
	_sample(0.0)

func reframe():
	if not is_inside_tree():return
	# BaseLib's overscan container is NOT the visible field. Preserve the
	# original framing, even during camera motion; refit only on resize.
	var view:=get_viewport_rect()
	var inv:=get_global_transform_with_canvas().affine_inverse()
	var a:=inv*view.position
	seen=Rect2(a,inv*view.end-a).abs()
	var field:=seen if seen.size.x>1.0 and seen.size.y>1.0 else Rect2(Vector2.ZERO,size)
	_fit=maxf(field.size.x/SPACE.x,field.size.y/SPACE.y)
	_off=field.get_center()-SPACE*_fit*.5
	_plate.position=field.get_center()
	_plate.scale=Vector2.ONE*_fit*1.12
	queue_redraw()

func cue(k:String,p:float,n:int):
	kind=k
	phase=p
	beat=n

func impact():
	if kind=="defeat":return
	since_hit=0.0
	_cool=1.0 if kind=="rim" or (kind=="gem" and beat%2==0) else 0.0
	_gilt=1.0 if kind in ["cut","perfect","facet"] else 0.0
	_hit_color=GOLD if _gilt>0.0 else (CYAN if _cool>0.0 else RED)
	_kick=minf(1.0,_kick+.68)

func _process(dt:float):
	if not is_visible_in_tree():return
	_accum+=dt
	var period:=1.0/60.0 if since_hit<.8 or kind not in ["idle","hurt"] else 1.0/30.0
	if _accum+.000001<period:return
	var steps:=floorf((_accum+.000001)/period)
	_accum=maxf(0.0,_accum-period*steps)
	_sample(period*steps)

func _sample(dt:float):
	_closed=smoothstep(.3,1.88,phase) if kind=="defeat" else 0.0
	var live:=1.0-_closed
	elapsed+=dt*live
	since_hit+=dt
	after=SCORE.gate_step(after,kind,phase,dt)
	_pulse=exp(-5.1*since_hit) if since_hit<1.1 else 0.0
	_kick*=exp(-dt*3.7)
	# Integrated speeds preserve phase when the tempo changes or the door
	# closes. The brass wheel coasts to a halt as the performer bows out.
	_angle+=dt*(.545+after*.49+_kick*1.26)*live
	_wheel+=dt*(.13+after*.47+_kick*1.34)*live
	_ray=Vector2(sin(elapsed*.763+.1),sin(elapsed*.593+1.9))
	_spark=.5+.5*sin(elapsed*1.18)
	_brass=Color("dedbf1f0").lerp(Color("676686ee"),_closed)
	_light.set_shader_parameter("sky",Vector4(_angle*.67,sin(_angle+.6),after,_closed))
	_light.set_shader_parameter("swing",Vector4(_ray.x,_ray.y,_spark,0.))
	_light.set_shader_parameter("echo",Vector4(minf(since_hit,1.),_pulse,_cool,_gilt))
	queue_redraw()
	if _closed>=1.0:set_process(false)

# Atlas authored at three times its design size. All elements are transparent,
# single-source sprites, with no per-frame vector tessellation or asset loads.
func _decal(tile:Rect2,at:Vector2,extent:Vector2,rot:=0.0,tint:=Color.WHITE,flip:=false):
	if tint.a<.003:return
	var s:=Vector2(-_fit,_fit) if flip else Vector2.ONE*_fit
	draw_set_transform(_off+at*_fit,rot,s)
	var src:=Rect2(tile.position*3.,tile.size*3.)
	draw_texture_rect_region(BRASS,Rect2(-extent*.5,extent),src,tint)

func _glow(at:Vector2,extent:Vector2,tint:Color,alpha:float,rot:=.0):
	_decal(SOFT,at,extent,rot,Color(tint,alpha*(1.-_closed)))

func _bar(tile:Rect2,a:Vector2,b:Vector2,w:float,col:Color):
	var v:=b-a
	_decal(tile,(a+b)*.5,Vector2(v.length()*1.045,w),v.angle(),col)

func _draw():
	_dust()
	_gallery()
	_pendulum(0)
	_pendulum(1)
	_orrery()

func _gallery():
	# Keep the original cabinet, ground it on a raised brass foot, and let
	# the organ pipes and the floor pick up the same sequence of notes.
	var x:=398.
	var y:=317.
	var door:=clampf(.085+.057*sin(elapsed*1.1)+after*.82+_kick*.16,0.,.96)*(1.-_closed)
	_decal(SOFT,Vector2(x,385.),Vector2(166,19),0.,Color("0a0e1af0"))
	_decal(FOOT,Vector2(x,379.),Vector2(103,19),0.,_brass)
	draw_set_transform(_off,0,Vector2.ONE*_fit)
	draw_texture_rect(CASE,Rect2(x-46,y-59,92,118),false,_brass)
	for i in 9:
		var v:=float(i-4)
		var a:=.5+.5*sin(elapsed*3.4+v*.94)
		var amp:=(.13+.10*a+after*.44+_pulse*.26)*door
		_glow(Vector2(x+v*6.9,338.+absf(v)*3.9),Vector2(8.5,90.-absf(v)*8.),GOLD,amp)
	var wing:=40.4*(1.-door)
	draw_set_transform(_off,0,Vector2.ONE*_fit)
	draw_texture_rect(LEFT,Rect2(x-40,y-49,wing,97),false,_brass)
	draw_texture_rect(RIGHT,Rect2(x+40-wing,y-49,wing,97),false,_brass)
	_glow(Vector2(x,370.),Vector2(103,13),GOLD,.09+.50*door)
	_glow(Vector2(x,397.),Vector2(103,15),GOLD,door*.27)

func _pendulum(j:int):
	# Clamp to capitals in the painting instead of attaching strings to air.
	var is_blue:=j==0
	var pivot:=Vector2(217,218) if is_blue else Vector2(967,212)
	var side:=1.0 if is_blue else -1.0
	var tint:=CYAN if is_blue else RED
	_decal(MOUNT,pivot+Vector2(20.*side,9.77),Vector2(50,50),0.,_brass,not is_blue)
	_decal(PIVOT,pivot,Vector2(10,10),0.,_brass)
	var t:=elapsed*(1.86 if is_blue else 1.61)+j*1.22
	var arc:=side*(.15*sin(t)+.053*sin(t*.57)+.079*after+_kick*.17*sin(since_hit*10.))*(1.-_closed)
	var dir:=Vector2(sin(arc),cos(arc))
	var bob:=pivot+dir*(80. if is_blue else 72.)
	var hinge:=bob-dir*15.3
	_bar(CHAIN,pivot,hinge,6.3,_brass)
	_decal(PIVOT,hinge,Vector2(6,6),0.,_brass)
	var flash:=pow(maxf(0.,cos(t-.82)),9.)*.51+.41*_pulse
	_glow(bob,Vector2(54,81),tint,.17+flash*.44+after*.23,-arc)
	_decal(Rect2(192 if is_blue else 128,128,64,128),bob,Vector2(22,39),-arc,_brass)
	_decal(GLINT,bob-dir*5.+Vector2(-2,0),Vector2(17,26),-.27,Color(CREAM,flash*(1.-_closed)))
	_glow(Vector2(bob.x,407.),Vector2(48,14),tint,.077+flash*.13)

func _orrery():
	var tilt:=-.23+.19*sin(elapsed*.49)+after*.08
	var span:=Vector2(211.,83.+sin(elapsed*.61)*23.+after*19.)
	var offset:=Vector2(0,span.y*.25).rotated(tilt)
	var rail:=Vector2(span.x,span.y*.5)
	# Depth-sorted supports and planets: a gem passes behind the clock, then
	# emerges at the far shoulder and occludes the nearer ring on the return.
	_decal(RIM_BACK,CENTER-offset,rail,tilt,_brass)
	var radius:=(Vector2.from_angle(_angle+.4)*span*Vector2(.46875,.4453125)).rotated(tilt)
	_bar(ROD,CENTER-radius,CENTER+radius,6.8,_brass)
	for i in 2:_planet(i,false,span,tilt)
	_decal(SOFT,CENTER+Vector2(1,4),Vector2(130,124),0.,Color("080b1fba"))
	_decal(DIAL,CENTER,Vector2(86,86),0.,_brass)
	_decal(GEAR,CENTER,Vector2(59,59),-_wheel,_brass)
	_decal(ROSE,CENTER,Vector2(52,52),_wheel*.61,_brass)
	_decal(RIM_FRONT,CENTER+offset,rail,tilt,_brass)
	for i in 2:_planet(i,true,span,tilt)
	_glow(CENTER,Vector2(46,46),_hit_color,.095+.37*_pulse)
	_decal(GLINT,CENTER,Vector2(16,24)*(1.+_pulse),.13,Color(CREAM,(.48+.5*_pulse)*(1.-_closed)))
	# The moving crescent hangs from the painted central flèche. The bevel
	# and its faint inverted image are lower than the entire actor subtree.
	var hinge:=Vector2(596,263)
	var angle:=(.26*sin(elapsed*1.53)+.095*_kick*sin(since_hit*9.))*(1.-_closed)
	var bob:=hinge+Vector2(sin(angle),cos(angle))*43.
	_bar(ROD,hinge,bob,6.5,_brass)
	_decal(PIVOT,hinge,Vector2(13,13),0.,_brass)
	_decal(FINIAL,bob,Vector2(41,43),-angle,_brass)
	_glow(bob,Vector2(33,46),GOLD,.12+.18*_spark+.31*_pulse)
	_glow(Vector2(bob.x,435.),Vector2(42,12),GOLD,.105+.074*_spark)

func _planet(j:int,near_side:bool,span:Vector2,tilt:float):
	var t:=_angle+.4+j*PI
	var d:=Vector2.from_angle(t)
	if (d.y>=0.)!=near_side:return
	var at:=CENTER+(d*span*Vector2(.46875,.4453125)).rotated(tilt)
	var gem_size:=Vector2.ONE*(23.+d.y*4.+after*3.)
	var tint:=CYAN if j else RED
	_glow(at,gem_size*2.84,tint,.18+.18*after+.16*_pulse)
	_decal(Rect2(64*j,128,64,64),at,gem_size,t+tilt,_brass)
	_decal(GLINT,at-Vector2.ONE*2.7,gem_size*.89,-.13,Color(CREAM,(.24+.4*_pulse)*(1.-_closed)))

func _dust():
	# Two depth bands, carried in the moving shafts, plus small pinpoints that
	# migrate across the blue dome. Wraps fade out; no world or game RNG.
	for i in 52:
		var n:=float(i)
		var shift:=fposmod(n*.618034+elapsed*(.023+.004*(i%6)),1.)
		var y:=75.+shift*292.
		var left:=i%2==0
		var x:=39.+y*(.82+.17*_ray.x) if left else 1091.-y*(.69+.15*_ray.y)
		x+=sin(n*12.267+elapsed*.44)*(39.+n*.45)
		var k:=sin(shift*PI)*(.65+.35*sin(n*2.618+elapsed*2.14))*(1.-_closed)
		var d:=2.25+float(i%4)*1.25
		_decal(SOFT,Vector2(x,y),Vector2(d,d*.93),.5,Color(CREAM if left else CYAN,k*.82))
	for i in 31:
		var t:=i*2.39996+elapsed*(.026+.012*(i%3))
		var dist:=.33+.54*fposmod(i*.7548777,1.)
		var pt:=Vector2(596,26)+Vector2.from_angle(t)*Vector2(232,191)*dist
		if pt.y<36.:continue
		var k:=.54+.42*sin(i*1.34+elapsed*1.61)
		_decal(GLINT,pt,Vector2(7.4,11.1)*(.63+k*.68),.2,Color(CREAM,k*.93*(1.-_closed)*smoothstep(36.,62.,pt.y)))