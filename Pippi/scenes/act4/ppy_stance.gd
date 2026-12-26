extends Skeleton2D
## Shared articulated rig. All coordinates are in unscaled shoe space.
## Each bind pose supplies its own silhouette and arm proportions. Ankle
## constraints and stroke timing are shared, including the foreground fingers.
const Cels = preload("res://Pippi/scenes/act4/ppy_cels.gd")
const NAMES := ["Pelvis","Spine","Head","LeadShoulder","LeadElbow","LeadWrist","LeadDigits",
	"GuardShoulder","GuardElbow","GuardWrist","GuardDigits","FrontHip","FrontKnee",
	"FrontAnkle","BackHip","BackKnee","BackAnkle"]
const PARENT := [-1,0,1,1,3,4,5,1,7,8,9,0,11,12,0,14,15]
# Pelvis, neck, lead and guard arm chains (shoulder to knuckle),
# front knee and ankle, back knee and ankle.
const BIND := {
	"shift1":[4,-240, 5,-391, 33,-359, 46,-294, 79,-316, 103,-318, -42,-360,-62,-293,-56,-231,-49,-206, -42,-144,-68,-44, 30,-142,35,-48],
	"shift2":[4,-240, 5,-391, 33,-359, 46,-294, 79,-316, 103,-318, -42,-360,-62,-293,-56,-231,-49,-206, -42,-144,-68,-44, 30,-142,35,-48],
	"throw1":[11,-236,15,-375, -43,-346,-57,-292,-10,-296,19,-301, 46,-349,65,-295,77,-267,57,-264, -29,-147,-74,-48,41,-151,50,-45],
	"throw5":[12,-237, 8,-381, -55,-348,-119,-359,-165,-378,-187,-381, 44,-348,61,-290,74,-268,53,-264, -38,-147,-80,-45,39,-150,49,-47],
	"conduct1":[8,-237, 4,-376, -40,-336,-67,-279,-99,-226,-120,-214, 41,-346,63,-276,67,-290,66,-305, -36,-148,-78,-47,47,-151,62,-46],
	"conduct2":[5,-237,-6,-377, -59,-340,-115,-344,-164,-347,-188,-351, 37,-342,59,-276,57,-291,56,-310, -41,-148,-78,-45,46,-151,61,-44],
	"ward3":[-1,-228,-7,-369, -49,-338,-75,-285,-41,-296,-19,-303, 45,-338,72,-285,61,-296,44,-306, -53,-150,-94,-44,64,-154,66,-44],
	"shift5":[-1,-233,-24,-379, -55,-352,-57,-299,-20,-293,5,-290, 42,-350,57,-289,45,-236,42,-208, -57,-144,-61,-47,39,-141,40,-44],
	"aim5":[4,-234,-18,-382, -62,-347,-108,-322,-145,-331,-171,-338, 41,-350,66,-299,65,-284,55,-282, -57,-140,-96,-41,73,-146,63,-49],
	"cross5":[13,-238, 6,-381, -45,-357,-108,-379,-164,-385,-192,-386, 82,-353,122,-321,114,-311,90,-317, -60,-158,-122,-47,111,-160,69,-48],
	"keys1":[10,-244, 0,-381, -32,-341,-51,-293,-77,-271,-110,-263, 55,-342,72,-291,31,-265,-8,-256, -39,-147,-64,-45,51,-141,69,-45],
	"jab4":[5,-228,-6,-375, -52,-351,-101,-354,-150,-347,-171,-346, 53,-348,88,-302,102,-290,96,-280, -52,-149,-103,-51,96,-154,69,-54],
	"jab5":[11,-226,-14,-371, -53,-337,-109,-333,-163,-306,-187,-302, 45,-347,91,-302,100,-285,88,-278, -46,-150,-103,-51,98,-156,68,-52]
}
const COLS := 31
const ROWS := 47
var _body: Sprite2D
var _tint := Color.WHITE
var _drawing := ""
var _resting := true
var _bones: Array[Bone2D] = []
var _bind := PackedVector2Array()
var _world: Array[Transform2D] = []
var _skin: Array[Transform2D] = []
var _rest := PackedVector2Array()
var _uv := PackedVector2Array()
var _index := PackedInt32Array()
var _base := PackedVector3Array()
var _arms := PackedVector4Array()
var _verts := PackedVector2Array()
var _textures: Dictionary = {}
var _age := 0.0
var _time := 0.0
var _tap_time := -10.0
var _tap_side := 0
var _flick := -10.0
var _pull := -10.0
var _step := -10.0
var _hurt := -10.0
var _impact := 0.0
var _turn := 0.0
var _goal := 0.0
var _tracking := false
var _contact := 0.0

func setup(actor: Sprite2D) -> void:
	_body = actor
	name = "PpyRig"
	_body.add_child(self)
	_tint = actor.self_modulate
	hide()
	for i in NAMES.size():
		var joint := Bone2D.new()
		joint.name = NAMES[i]
		joint.set_autocalculate_length_and_angle(false)
		joint.length = 32
		joint.rest = Transform2D.IDENTITY
		if PARENT[i]<0: add_child(joint)
		else: _bones[PARENT[i]].add_child(joint)
		_bones.append(joint)
		_world.append(Transform2D.IDENTITY)
		_skin.append(Transform2D.IDENTITY)
	for y in ROWS:
		for x in COLS:
			var p := y * (COLS + 1) + x
			_index.append_array(PackedInt32Array([p,p+1,p+COLS+1,p+1,p+COLS+2,p+COLS+1]))
	_verts.resize((ROWS+1)*(COLS+1))

func select_pose(cel: String, resting: bool) -> void:
	_resting = resting
	if not BIND.has(cel):
		if visible:
			_body.self_modulate = _tint
			hide()
		_drawing = ""
		return
	if visible and _drawing == cel: return
	if not visible:
		_tint = _body.self_modulate
		_body.self_modulate = Color(_tint,0)
		self_modulate = _tint
		show()
	if not (_drawing.begins_with("shift") and cel in ["shift1","shift2"]): _age = 0.0
	_drawing = cel
	if not _textures.has(cel): _prepare(cel)
	var data: Array = _textures[cel]
	_bind = data[0]
	_rest = data[1]
	_uv = data[2]
	_base = data[3]
	_arms = data[4]
	for i in _bones.size():
		var offset := _bind[i] if i==0 else _bind[i]-_bind[PARENT[i]]
		_bones[i].rest = Transform2D(0,offset)
		if i+1<_bones.size() and PARENT[i+1]==i:
			var link := _bind[i+1]-_bind[i]
			_bones[i].length = link.length()
			_bones[i].bone_angle = link.angle()
	advance(0.0,_time)

func _prepare(cel: String) -> void:
	var data: Array = BIND[cel]
	_bind = PackedVector2Array()
	var hip := Vector2(data[0],data[1])
	_bind.append(hip)
	_bind.append(hip+Vector2(0,-31))
	for i in range(2,20,2): _bind.append(Vector2(data[i],data[i+1]))
	for i in [20,24]:
		_bind.append(hip+Vector2(-23 if i==20 else 23,0))
		_bind.append(Vector2(data[i],data[i+1]))
		_bind.append(Vector2(data[i+2],data[i+3]))
	var frame := _body.texture as AtlasTexture
	_rest = PackedVector2Array()
	_uv = PackedVector2Array()
	_base = PackedVector3Array()
	_arms = PackedVector4Array()
	for y in ROWS+1:
		for x in COLS+1:
			var px := Vector2(x/float(COLS),y/float(ROWS))*frame.region.size
			var p := px + _body.offset
			_rest.append(p)
			_uv.append((frame.region.position+px)/frame.atlas.get_size())
			_base.append(_body_weights(p))
			_arms.append(_sleeve(p))
	_textures[cel] = [_bind,_rest,_uv,_base,_arms]

func _body_weights(p: Vector2) -> Vector3:
	if p.y<_bind[2].y+32:
		return Vector3(1,2,1.0-smoothstep(-11,32,p.y-_bind[2].y))
	if p.y<_bind[0].y:
		return Vector3(0,1,smoothstep(0,60,_bind[0].y-p.y))
	var i := 11 if p.x<_bind[0].x else 14
	if p.y<_bind[0].y+46: return Vector3(0,i,smoothstep(0,46,p.y-_bind[0].y))
	if p.y<_bind[i+1].y+45: return Vector3(i,i+1,smoothstep(-30,40,p.y-_bind[i+1].y))
	return Vector3(i+1,i+2,smoothstep(-35,0,p.y-_bind[i+2].y))

# Bind a vertex to the nearest segment and blend at its two ends. The
# separated sleeves can swing freely. A cuff over the jacket has a narrow mask.
func _sleeve(p: Vector2) -> Vector4:
	var best := Vector4.ZERO
	var distance := 10000.0
	for side in [3,7]:
		for i in range(side,side+3):
			var v := _bind[i+1]-_bind[i]
			var u := (p-_bind[i]).dot(v)/v.length_squared()
			var d := p.distance_to(_bind[i]+v*clampf(u,0,1))
			if d >= distance: continue
			distance = d
			var mask := 1.0-smoothstep(17,44,d)
			if i==side: mask *= smoothstep(-.26,.26,u)
			if i==side+2 and u>0: mask = 1.0-smoothstep(19,41,d)
			var bone := i if u>=.5 or i==side else i-1
			var slope := u if bone==i else 1.0+u
			best = Vector4(bone,bone+1,smoothstep(.64,1.36,slope),mask)
	# Empty space between an outstretched sleeve and jacket allows a rigid
	# fingertip silhouette without moving the face or the back of the jacket.
	if _bind[5].x < -130 and p.x< -74 and p.y< -246:
		best.w = maxf(best.w,smoothstep(74,100,-p.x))
	return best

func cue(which: String,count: int) -> void:
	match which:
		"read","deck_read": _flick = _time
		"rewind": _pull = _time
		"rewind_step": _step = _time
		"spin_resume","spin_light":
			_tracking = true
			_goal = deg_to_rad(float(count))
			_turn = _goal
		"spin_step": _goal = deg_to_rad(float(count))
		"spin_end":
			_tracking = false
			_goal = 0
			_turn = 0

func beat(index: int, last: bool) -> void:
	_tap_time = _time
	_tap_side = index%2
	_contact = 1.0 if last else .75

func recoil(blocked: bool) -> void:
	_impact = minf(1.3, (.41 if blocked else 1.0)+_impact*.32)
	_hurt = _time

func _joint(i: int, angle: float, offset := Vector2.ZERO) -> void:
	var parent_id: int = PARENT[i]
	var delta := _bind[i] if i==0 else _bind[i]-_bind[parent_id]
	var local := Transform2D(angle,delta+offset)
	_bones[i].transform = local
	_world[i] = local if i==0 else _world[parent_id]*local
	_skin[i] = _world[i]*Transform2D(0,-_bind[i])

func _leg(i: int) -> void:
	# Find the knee on the original bend side with the ankle pinned. Straight
	# poses can extend fractionally at the hip, never sliding the shoe.
	var root := _skin[0]*_bind[i]
	var old_thigh := _bind[i+1]-_bind[i]
	var old_calf := _bind[i+2]-_bind[i+1]
	var reach := _bind[i+2]-root
	var d := maxf(1.0,reach.length())
	var along := (old_thigh.length_squared()-old_calf.length_squared()+d*d)/(2.0*d)
	var bend := signf(old_thigh.dot((old_thigh+old_calf).orthogonal()))
	var h := sqrt(maxf(0.0,old_thigh.length_squared()-along*along))
	var knee := root+reach.normalized()*along+reach.normalized().orthogonal()*h*bend
	var upper := old_thigh.angle_to(knee-root)
	var lower := old_calf.angle_to(_bind[i+2]-knee)
	_joint(i,upper)
	_joint(i+1,lower-upper,(knee-root).rotated(-upper)-old_thigh)
	_joint(i+2,-lower,(_bind[i+2]-knee).rotated(-lower)-old_calf)

func _bell(elapsed: float, center: float, width: float) -> float:
	return exp(-pow((elapsed-center)/width,2))

func advance(dt: float,time: float) -> void:
	_time = time
	if not visible: return
	_age += dt
	_turn = lerpf(_turn,_goal,1.0-exp(-dt*19.0))
	var gain := smoothstep(0,.19,_age) if _resting else .22
	var breath := gain*sin(time*2.63)
	var sway := gain*sin(time*1.85)
	var tilt := gain*sin(time*2.63-.85)
	var hit := time-_hurt
	var shock := _impact*(_bell(hit,.066,.063)-.31*_bell(hit,.208,.09))
	if hit>.42: _impact = 0.0
	var pulse := _contact*_bell(time-_tap_time,.015,.057)
	var down := time-_flick
	var tap := _bell(down,.148,.076)-.55*_bell(down,.044,.039)
	var pull := _bell(time-_pull,.525,.144)
	var bend := _bell(time-_step,.072,.064)
	var hip := Vector2(3.0*sway+3.8*shock,2.3*breath+2.8*shock)
	var spine := .017*sway+.044*shock
	var head := .032*tilt+.071*shock-.058*tap
	var upper := .026*tilt
	var elbow := -.052*breath
	var wrist := -.045*tilt
	var digits := .024*breath
	var guard := .016*tilt
	var back := .039*breath
	var other := .021*sway
	match _drawing:
		"shift1","shift2":
			var shrug := gain*pow(maxf(0.0,sin(time*1.28-.78)),6)
			upper += .059*tap-.043*shrug
			elbow += -.15*shrug+.24*tap+.12*shock
			wrist += -.16*shrug+.23*tap
			digits -= .17*tap
			head -= .06*shrug
		"throw1":
			var tick := fposmod(time,2.43)
			var touch := .54*gain*(_bell(tick,.82,.11)+_bell(tick,1.16,.092))+bend
			elbow += .092*touch
			wrist += .17*touch
			digits += .18*touch
			head -= .067*touch
			back -= .047*touch
		"throw5":
			var cast := _bell(_age,.072,.065)
			spine -= .046*cast
			upper += -.072*cast-.318*pull
			elbow -= .20*pull
			wrist += -.15*pull-.18*cast
			digits += .16*pull
		"conduct1","conduct2":
			var sweep := _turn if _tracking else time*2.58
			var track := sin(sweep-.48)
			var stretch := cos(sweep)
			var range_weight := gain if _resting else .14
			upper += (.17*track-.11)*range_weight+.065*shock
			elbow += (.14*track-.11*stretch)*range_weight
			wrist += (.17*stretch+.055*track)*range_weight
			digits += -.115*track*range_weight
			spine += .033*stretch*range_weight
			head += .052*track*range_weight
			back -= .07*track*range_weight
		"aim5","cross5":
			var side := 1.0 if _tap_side==0 else -1.0
			var stroke := pulse*side
			if _drawing=="aim5":
				upper += -.14*tap+.11*stroke
				elbow += -.06*tap+.135*stroke
				wrist -= .21*stroke
			else:
				upper += -.13+.18*stroke
				elbow += -.064+.173*stroke
				wrist += .17*stroke
				back -= .12*stroke
			spine += -.036*pulse
			head -= .038*pulse
		"keys1":
			var a := pulse if _tap_side==0 else 0.0
			var b := pulse if _tap_side==1 else 0.0
			upper += .044-.064*a
			elbow += .125-.18*a
			wrist += .23-.335*a
			digits += .12-.21*a
			back += .102-.122*b
			other += .15-.23*b
			head -= .05*pulse
		"ward3":
			var brace := gain*sin(time*3.8)
			spine += .026*brace
			elbow += .083*brace-.14*shock
			back -= .092*brace-.11*shock
			wrist -= .055*brace
		"shift5":
			var exhale := gain*sin(time*3.47-.5)
			hip.y += 4.1*exhale
			spine -= .048*exhale
			head -= .07*gain*sin(time*3.47-1.07)
			back += .061*tilt
		"jab4","jab5":
			spine -= .046*pulse
			upper += .083*pulse
			elbow -= .058*pulse
			guard += .06*pulse
	_joint(0,0.0,hip)
	_joint(1,spine)
	_joint(2,head)
	_joint(3,upper)
	_joint(4,elbow)
	_joint(5,wrist)
	_joint(6,digits)
	_joint(7,guard)
	_joint(8,back)
	_joint(9,other)
	_joint(10,-other*.43)
	_leg(11)
	_leg(14)
	queue_redraw()

func _deform(p: Vector2,base: Vector3,arm: Vector4) -> Vector2:
	var pos := (_skin[int(base.x)]*p).lerp(_skin[int(base.y)]*p,base.z)
	if arm.w<.0001: return pos
	var end := (_skin[int(arm.x)]*p).lerp(_skin[int(arm.y)]*p,arm.z)
	return pos.lerp(end,arm.w)

func joint_point(p: Vector2) -> Vector2:
	return _deform(p,_body_weights(p),_sleeve(p)) if visible else p

func hand() -> Vector2:
	return joint_point(Cels.hand(_drawing))

func _draw() -> void:
	if not visible or _rest.is_empty() or not _body.texture is AtlasTexture: return
	var frame := _body.texture as AtlasTexture
	for i in _rest.size():
		_verts[i] = _deform(_rest[i],_base[i],_arms[i])
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),_index,_verts,
		PackedColorArray([Color.WHITE]),_uv,PackedInt32Array(),PackedFloat32Array(),frame.atlas.get_rid())
