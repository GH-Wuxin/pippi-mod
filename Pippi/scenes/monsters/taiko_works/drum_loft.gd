extends Control
## The stage follows presentation events. It never advances the combat clock.
const ART := Vector2(1672, 941)
const OVERSCAN := Vector2(150, 96)
@onready var gallery: Node2D = $Gallery
@onready var painting: Sprite2D = $Gallery/BellChamber
@onready var light: ShaderMaterial = painting.material
@onready var chimes = $Gallery/Chimes

var listener: Node2D
var elapsed := 0.0
var heat := 0.0
var charge := 0.0
var shutdown := 0.0
var strikes := 0
var _stopped := false
var _search := 0.0
var _flash := Vector2.ZERO
var _wave := 5.0
var _strength := 0.0
var _exhaust := 0.0

func _ready() -> void:
	add_to_group("taikonator_drumworks")
	get_viewport().size_changed.connect(_frame)
	_frame()
	_frame.call_deferred()
	_bind_actor.call_deferred()

func _frame() -> void:
	if not is_inside_tree(): return
	# Center the art in BaseLib's overscan canvas once, leaving camera shake
	# free to move the room. The middle arch keeps its aspect at all widths.
	var viewport := get_viewport_rect()
	var inv := get_global_transform_with_canvas().affine_inverse()
	var rect := Rect2(inv*viewport.position, inv*viewport.end - inv*viewport.position).abs()
	var unit := minf(rect.size.x/ART.x,rect.size.y/ART.y)
	if unit <= .001: return
	var field := rect.size / unit
	gallery.position = rect.get_center() - ART*.5*unit
	gallery.scale = Vector2.ONE * unit
	painting.position = ART*.5
	painting.scale = (field+OVERSCAN*2.0) / ART
	light.set_shader_parameter("field",field)
	light.set_shader_parameter("margin",OVERSCAN)

func _bind_actor() -> void:
	if not is_inside_tree() or _stopped or is_instance_valid(listener): return
	var room := find_parent("CombatSceneContainer")
	for actor in get_tree().get_nodes_in_group("pippi_taikonator"):
		if actor.get_viewport() != get_viewport(): continue
		if room != null and not room.is_ancestor_of(actor): continue
		if actor.get("dead") or not actor.is_visible_in_tree(): continue
		listener = actor
		listener.connect(&"stage_event", _react)
		break

func _react(key: String, beat: int) -> void:
	if _stopped: return
	if key == "fall":
		_stopped = true
		_exhaust = .8
		_flash = Vector2(.28,.23)
		chimes.stop()
		return
	if beat == 0:
		if key == "pop" and not listener.get("masked"):
			_exhaust = 1.0
			_flash = Vector2(.55,.72)
			charge = 0.0
		return
	strikes += 1
	if key == "balloon":
		if not listener.get("masked"): _flash = Vector2(.38,.38)
		return
	var blue := key == "jab" or beat%2 == 0
	var side := 0 if blue else 1
	var both := key == "bass"
	var weight := 1.0 if both or key == "crush" else .43 if key == "roll" else .71
	if both:
		_flash = Vector2.ONE
	else:
		_flash[side] = weight
	_wave = 0.0
	_strength = weight
	if weight > .9: _exhaust = .67
	chimes.strike(side,both,key == "roll")

func _process(dt: float) -> void:
	if not is_visible_in_tree(): return
	if not _stopped and not is_instance_valid(listener):
		_search -= dt
		if _search <= 0:
			_search = .25
			_bind_actor()
	var wind := Vector2.ZERO
	var pressure := 0.0
	if _stopped:
		shutdown = minf(5.36,shutdown + dt)
		heat = move_toward(heat,0,dt*1.4)
	elif is_instance_valid(listener):
		var hidden := bool(listener.get("masked"))
		heat = 0.0 if hidden else float(listener.get("gear"))
		if hidden:
			charge = 0.0
		elif int(listener.call("val",0)) > int(listener.call("val",1)):
			pressure = 1.0
		var action := str(listener.get("motion"))
		if action != "idle" and not listener.get("landed"):
			var u := float(listener.call("phase"))
			if action == "balloon":
				if not hidden: pressure = smoothstep(.0,.93,u)
			else:
				var arm := 0 if action=="jab" else int(listener.get("beat_no")) % 2
				var from := .1 if int(listener.get("beat_no")) > 1 else .7
				wind[arm] = smoothstep(from,1.0,u) - .33*sin(PI*u)
				if action == "bass": wind = Vector2.ONE * wind[arm]
	charge = move_toward(charge,pressure,dt*4.5)
	elapsed += dt
	var off := smoothstep(.2,3.45,shutdown)
	chimes.advance(dt,wind,heat,charge,_exhaust,shutdown)
	light.set_shader_parameter("clock_s",elapsed)
	light.set_shader_parameter("lamps",Vector4(_flash.x,_flash.y,charge,off))
	light.set_shader_parameter("wave",Vector2(_wave,_strength))
	_wave += dt
	_flash *= exp(-dt*6.3)
	_exhaust = move_toward(_exhaust,0.0,dt*1.6)
