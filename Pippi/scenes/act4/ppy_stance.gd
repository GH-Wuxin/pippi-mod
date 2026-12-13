extends Node2D
## Joint anchors in the individual drawing's shoe coordinates. The keyed
## attack, keyboard, fall and escape drawings keep their own silhouettes.
const Cels = preload("res://Pippi/scenes/act4/ppy_cels.gd")
# Hip, collar, active elbow and palm, opposite elbow and palm.
const STANCES = {
	"shift1": [Vector2(6,-236),Vector2(-1,-389),Vector2(44,-279),Vector2(97,-323),Vector2(-63,-280),Vector2(-51,-208)],
	"throw1": [Vector2(13,-235),Vector2(13,-374),Vector2(-57,-285),Vector2(20,-298),Vector2(56,-294),Vector2(68,-267)],
	"conduct1": [Vector2(4,-236),Vector2(-1,-376),Vector2(-53,-277),Vector2(-119,-215),Vector2(66,-264),Vector2(67,-304)],
	"ward3": [Vector2(0,-223),Vector2(-10,-364),Vector2(-74,-286),Vector2(-21,-306),Vector2(72,-281),Vector2(46,-302)],
	"shift5": [Vector2(-4,-226),Vector2(-31,-365),Vector2(-49,-292),Vector2(6,-290),Vector2(59,-288),Vector2(40,-213)]
}
const COLS := 21
const ROWS := 36
var _body: Sprite2D
var _drawing := ""
var _bind: Array
var _rest := PackedVector2Array()
var _uv := PackedVector2Array()
var _index := PackedInt32Array()
var _tint := Color.WHITE
var _hip := Vector2.ZERO
var _spine := 0.0
var _neck := 0.0
var _fore := Vector2.ZERO
var _stance_time := 0.0

func setup(actor: Sprite2D) -> void:
	_body = actor
	_body.add_child(self)
	_tint = actor.self_modulate
	hide()
	for y in ROWS:
		for x in COLS:
			var p := y * (COLS + 1) + x
			_index.append_array(PackedInt32Array([p,p+1,p+COLS+1,p+1,p+COLS+2,p+COLS+1]))

func select_pose(cel: String, resting: bool) -> void:
	var pose := "shift1" if cel == "shift2" else cel
	var on := resting and STANCES.has(pose)
	if visible and not on:
		_body.self_modulate = _tint
		hide()
	if not on: return
	if not visible:
		_stance_time = 0.0
		_tint = _body.self_modulate
		_body.self_modulate = Color(_tint,0)
		self_modulate = _tint
		show()
	if cel == _drawing: return
	_drawing = cel
	_bind = STANCES[pose]
	var frame := _body.texture as AtlasTexture
	_rest.clear()
	_uv.clear()
	for y in ROWS+1:
		for x in COLS+1:
			var pixel := Vector2(x / float(COLS),y / float(ROWS)) * frame.region.size
			_rest.append(pixel + _body.offset)
			_uv.append((frame.region.position + pixel) / frame.atlas.get_size())

func advance(dt: float, time: float) -> void:
	if not visible: return
	_stance_time += dt
	var gain := smoothstep(0,.22,_stance_time)
	var sway := sin(time*1.85)
	var breath := sin(time*2.64)
	var nod := sin(time*2.64 - .87)
	_hip = Vector2(5.2*sway,2.9*breath)
	_spine = .024*sin(time*1.85-.42)
	_neck = .037*nod
	match _drawing:
		"shift1","shift2":
			# Loose, open palm. An occasional questioning flick of the wrist.
			var shrug := pow(maxf(0.0,sin(time*1.28-.78)),6)
			_fore = Vector2(-.12*nod-.20*shrug,.065*breath)
			_neck -= .06*shrug
		"throw1":
			# Count a quiet pair of taps into the opposite palm.
			var tick := fposmod(time,2.43)
			var tap := exp(-pow((tick-.82)/.11,2)) + exp(-pow((tick-1.16)/.092,2))
			_fore = Vector2(.19*tap-.06*breath,-.038*tap)
			_neck -= .075*tap
			_hip.x *= .68
		"conduct1":
			var wave := sin(time*3.64)
			_fore = Vector2(.24*wave,-.084*nod)
			_spine += .045*wave
			_hip.y += 3.1*sin(time*3.64+.8)
		"ward3":
			var bounce := sin(time*5.8)
			_hip = Vector2(9.0*sin(time*2.9),5.2*bounce)
			_spine += .032*sin(time*2.9-.82)
			_fore = Vector2(.12*bounce,.12*sin(time*5.8-.96))
		"shift5":
			var exhale := sin(time*3.47-.5)
			_hip = Vector2(2.3*sway,5.1*exhale)
			_spine = -.044*exhale
			_neck = -.063*sin(time*3.47-1.07)
			_fore = Vector2(.024*exhale,.097*sin(time*3.47-1.33))
	_hip *= gain
	_spine *= gain
	_neck *= gain
	_fore *= gain
	queue_redraw()

func _forearm(point: Vector2, elbow: Vector2, hand: Vector2, angle: float) -> Vector2:
	var weight := 1.0 - smoothstep(26.0,69.0,point.distance_to(hand))
	return point.lerp(elbow + (point-elbow).rotated(angle),weight)

func _skin(point: Vector2) -> Vector2:
	if point.y >= -53.0: return point
	var hip: Vector2 = _bind[0]
	var neck: Vector2 = _bind[1]
	var upper := smoothstep(0.0,65.0, hip.y + 30.0 - point.y)
	var knee := smoothstep(-184.0,-134.0,point.y) * (1.0-smoothstep(-134.0,-54.0,point.y))
	var p := _forearm(point,_bind[2],_bind[3],_fore.x)
	p = _forearm(p,_bind[4],_bind[5],_fore.y)
	p = neck + (p-neck).rotated(_neck * smoothstep(-21,19,neck.y-p.y))
	p = hip + (p-hip).rotated(_spine * upper)
	p += _hip * smoothstep(53.0,-hip.y,-point.y)
	p.x += signf(point.x-hip.x) * knee * _hip.y * .64
	return p

func hand() -> Vector2:
	return _skin(Cels.hand(_drawing))

func _draw():
	if _rest.is_empty(): return
	var frame := _body.texture as AtlasTexture
	var vertices := PackedVector2Array()
	vertices.resize(_rest.size())
	for i in _rest.size(): vertices[i] = _skin(_rest[i])
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),_index,vertices,
			PackedColorArray([Color.WHITE]),_uv,PackedInt32Array(),PackedFloat32Array(),frame.atlas.get_rid())
