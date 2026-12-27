extends "res://Pippi/scenes/monsters/finale/live_rebuild/taiko/rig.gd"
## Retarget the original 60 Hz breakdown in motion.json to the combat rig.
## Only the exposed machinery and loose fragments use the old prop art.
const PATH := "res://Pippi/scenes/monsters/finale/defeats/taiko/"
const CAMERA := Transform2D(Vector2(.52,0), Vector2(0,.52), Vector2(-357.24,-325))
const MOTION = preload(PATH+"motion.json")
const PROPS := {
	"service_bay": preload(PATH+"textures/service_bay.png"),
	"flywheel": preload(PATH+"textures/flywheel.png"),
	"hatch_torn_lining": preload(PATH+"textures/hatch_torn_lining.png"),
	"hinge_lug": preload(PATH+"textures/hinge_lug.png"),
	"sheared_union": preload(PATH+"textures/sheared_union.png"),
	"frayed_leads": preload(PATH+"textures/frayed_leads.png"),
	"failed_ram": preload(PATH+"textures/failed_ram.png"),
}
const FISTS := ["base_fist_0","base_fist_1"]
const PIVOTS := [Vector2(191,152),Vector2(199,150)]
const FACES := ["base_face","face_01_warning","face_02_brownout","face_03_powerless"]

var _frames: Array
var _names: Array
var _pose := {}
var _rest := {}
var _fps: float
var _frame := -1
var _start_shell := Transform2D.IDENTITY
var _start_arms: Array[Dictionary]
var _start_face := HEAD_REST
var _start_angle := 0.0
var _start_gear := 0
var _elapsed := 0.0

func _ready() -> void:
	var track: Dictionary = MOTION.data
	_frames = track.frames
	_fps = track.fps
	_names = track.textures
	_rest = _read_keys(0)

func take_pose(source: Node2D) -> void:
	if source == null: return
	_start_shell = source._shell
	_start_arms = source._arm.duplicate(true)
	_start_face = source.head_center
	_start_angle = source._face_angle
	_start_gear = source._gear

func _read_keys(index: int) -> Dictionary:
	var keys := {}
	for item in _frames[index]:
		var key: String = _names[int(item[0])]
		if key in FISTS or key in FACES or key == "base_hull" or key in PROPS or key == "hatch_front":
			keys[key] = CAMERA * Transform2D(Vector2(item[1],item[2]),Vector2(item[3],item[4]),Vector2(item[5],item[6]))
	return keys

func sample(age: float) -> void:
	var next := mini(int(age * _fps),_frames.size()-1)
	if next == _frame: return
	_frame = next
	_elapsed = age
	_pose = _read_keys(next)
	# Ease out of the exact interrupted pose. The fall, bounce, hatch
	# separation and spin of the wheel still follow the original keys.
	var join := smoothstep(.0,.23,age)
	var body: Transform2D = _pose.base_hull * _rest.base_hull.affine_inverse()
	_shell = _start_shell.interpolate_with(body,join)
	_collapse = smoothstep(1.85,2.57,age)
	_gear = -1 if _start_gear < 0 else maxi(-1,_start_gear-int(age*1.89))
	var power := smoothstep(1.52,2.91,age)
	_tint = Color.WHITE.lerp(Color("9094b6"),power)
	_face_tint = Color.WHITE.lerp(Color("7096b0"),power)
	for j in FACES.size():
		if not _pose.has(FACES[j]): continue
		var head: Transform2D = _pose[FACES[j]] * _rest.base_face.affine_inverse()
		head_center = _start_face.lerp(head*HEAD_REST,join)
		_face_angle = lerp_angle(_start_angle,head.get_rotation(),join)
		_eyes = [Eyes.OPEN, Eyes.SQUEEZE, Eyes.DAZED, Eyes.OUT][j]
		break
	_split = 0.0
	for j in 2:
		var current: Transform2D = _pose[FISTS[j]]
		var rest: Transform2D = _rest[FISTS[j]]
		var offset: Vector2 = current * PIVOTS[j] - rest * PIVOTS[j]
		var fall := smoothstep(1.14,1.52,age) if j==0 else smoothstep(1.82,2.43,age)
		var point: Vector2 = GUARD[j] + offset
		point.y = lerpf(point.y,(-48.0 if j == 0 else -49.0) + .35*(offset.y-54),fall)
		var angle := current.get_rotation() + (1.0-fall)*(.42 if j==0 else .03)
		var size: Vector2 = Vector2.ONE*SCALE[j]
		var reach := 0.0
		if not _start_arms.is_empty():
			point = Vector2(_start_arms[j].fist).lerp(point,join)
			angle = lerp_angle(_start_arms[j].angle,angle,join)
			size = Vector2(_start_arms[j].scale).lerp(size,join)
			reach = _start_arms[j].reach * (1.0-join)
		_pose_glove(j,point,angle,size,reach)
	if _pose.has("sheared_union"):
		_split = smoothstep(1.24,1.49,age)
		var tip: Vector2 = _pose.sheared_union * Vector2(22,34)
		_arm[0].cuff = _arm[0].cuff.lerp(tip,_split)
	queue_redraw()

func _prop(key: String, frame: Transform2D, alpha := 1.0) -> void:
	draw_set_transform_matrix(frame)
	draw_texture(PROPS[key],Vector2.ZERO,Color(_tint,alpha))

func _draw_plate() -> void:
	var closed: Transform2D = _shell * _rest.service_bay
	var mount := Transform2D(_shell.get_rotation(),_on_hull(PLATE)).scaled_local(Vector2(.425,.39))
	mount = mount.translated_local(-Vector2(94,68))
	var align: Transform2D = mount * closed.affine_inverse()
	if _elapsed < 1.08:
		super()
		return
	_prop("service_bay",align*_pose.service_bay)
	_prop("flywheel",align*_pose.flywheel)
	if _pose.has("hatch_front"):
		var plate: Transform2D = align * _pose.hatch_front
		var face := plate.scaled_local(Vector2(.85,.9)).translated_local(-Vector2(427,389))
		_sprite(face,Rect2(427,389,218,147),Vector2.ZERO,_tint)
		_draw_serial()

func _draw() -> void:
	if _frame < 0:return
	super()
	for key in ["sheared_union","frayed_leads","failed_ram","hatch_torn_lining","hinge_lug"]:
		if _pose.has(key):
			_prop(key,_pose[key],smoothstep(1.24,1.45,_elapsed))
	draw_set_transform_matrix(Transform2D.IDENTITY)
