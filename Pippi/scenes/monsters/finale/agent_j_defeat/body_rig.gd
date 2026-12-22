extends Node2D
## Final performance drawing. Independent limbs and rigid shoes, all posed in the game's local coordinate plane.
## No cel interpolation, no optical flow, no dissolves. Far/near sleeves never occupy each other's skins.
const PART=preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/rig/parts.json")
const ATLAS=preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/rig/rig_atlas.webp")
const TT=[0.,.055,.15,.255,.405,.525,.605,.83,1.05]
const HIP=[Vector2(-6,-163),Vector2(-5,-164),Vector2(1,-158),Vector2(2,-137),Vector2(-3,-103),Vector2(-7,-76),Vector2(-7,-78),Vector2(-7,-76),Vector2(-7,-76)]
const COLLAR=[Vector2(-4,-268),Vector2(-2,-271),Vector2(0,-266),Vector2(-10,-246),Vector2(-20,-207),Vector2(-24,-166),Vector2(-24,-170),Vector2(-26,-167),Vector2(-26,-167)]
const EYE=[Vector2(-30,-299),Vector2(-29,-302),Vector2(-30,-297),Vector2(-39,-277),Vector2(-48,-236),Vector2(-48,-187),Vector2(-47,-190),Vector2(-52,-184),Vector2(-53,-183)]
const NWRIST=[Vector2(-112,-174),Vector2(-108,-175),Vector2(-89,-174),Vector2(-83,-152),Vector2(-80,-124),Vector2(-80,-105),Vector2(-79,-103),Vector2(-79,-105),Vector2(-79,-105)]
const FWRIST=[Vector2(86,-280),Vector2(86,-278),Vector2(70,-218),Vector2(85,-175),Vector2(75,-126),Vector2(48,-75),Vector2(43,-78),Vector2(40,-76),Vector2(40,-76)]
const NWANGLE=[138.,138.,135.,125.,111.,97.,95.,91.,91.]
const FWANGLE=[-102.,-102.,-143.,65.,84.,82.,77.,80.,80.]
const NELBOW=[Vector2(-81,-222),Vector2(-81,-224),Vector2(-75,-219),Vector2(-77,-195),Vector2(-85,-156),Vector2(-87,-133),Vector2(-88,-135),Vector2(-87,-133),Vector2(-87,-133)]
const UF=[35.,32.,42.,36.,48.,56.,61.,58.,58.]
const LF=[-74.,-77.,-86.,-20.,57.,94.,91.,92.,92.]
const NKNEE=[Vector2(-76,-122),Vector2(-77,-124),Vector2(-77,-122),Vector2(-80,-113),Vector2(-82,-103),Vector2(-83,-89),Vector2(-83,-88),Vector2(-83,-89),Vector2(-83,-89)]
const FKNEE=[Vector2(53,-108),Vector2(55,-109),Vector2(58,-103),Vector2(49,-91),Vector2(34,-57),Vector2(19,-14),Vector2(19,-14),Vector2(19,-14),Vector2(19,-14)]
const FTOE=[Vector2(150,-5),Vector2(150,-5),Vector2(149,-5),Vector2(147,-12),Vector2(136,-18),Vector2(127,-6),Vector2(126,-7),Vector2(126,-7),Vector2(126,-7)]
const SHOEANGLE=[0.,0.,4.,21.,25.,9.,6.,7.,7.]
const SKULLANGLE=[0.,0.,-4.,-9.,-16.,-3.,-1.,-4.,-5.]
const BONE_CHAINS={
	"jacket":"", "neck":"jacket","face":"neck", "near_upper":"jacket","near_fore":"near_upper","near_hand":"near_fore",
	"far_upper":"jacket","far_fore":"far_upper","far_hand":"far_fore",
	"front_thigh":"", "front_shin":"front_thigh","front_shoe":"front_shin",
	"rear_thigh":"","rear_shin":"rear_thigh","rear_shoe":"rear_shin"}
# In combat use sibling draw order at the monster's own Z. Negative Z puts
# limbs behind the arena, positive Z can put them above intents and cards.
const LIVE_ORDER = ["rear_thigh","rear_shoe","rear_shin","front_thigh","front_shoe","front_shin",
	"far_upper","jacket","near_upper","far_fore","near_fore","near_hand","neck","face","mic","far_hand"]
var live_mic: Sprite2D
var skeleton:=Skeleton2D.new()
var bones:Dictionary={}
var sprites:Dictionary={}
var cfg:Dictionary
var old_grip:=Vector2(85,-299)
var entry_pose := {}
var entry_blend := 1.0
var _faces := {}
var _expression := ""
var open_palm := Polygon2D.new()
var entry_open := false
func _ready():
	cfg=PART.data
	for id in ["face_live", "face_down"]:
		_faces[id] = _cutout(id)
	skeleton.name="Bones";add_child(skeleton)
	for key in (LIVE_ORDER if live_mic else BONE_CHAINS.keys()):
		if key == "mic":
			skeleton.add_child(live_mic)
			continue
		var joint:=Bone2D.new();joint.name=key;joint.rest=Transform2D.IDENTITY
		var parent_name:String="" if live_mic else BONE_CHAINS[key]
		joint.set_autocalculate_length_and_angle(false);joint.length=20.
		var owner:Node=skeleton if parent_name=="" else bones[parent_name]
		owner.add_child(joint);bones[key]=joint
		var ink := _make_piece(key)
		ink.name = "Ink"
		joint.add_child(ink)
		sprites[key] = ink
	_setup_palm()

# Use the original spread fingers for the flourish. The old rectangular
# sleeve crop also picked up a fingertip from the next row of the atlas.
func _setup_palm() -> void:
	var path := PackedVector2Array([Vector2(910,607),Vector2(1120,607),Vector2(1120,703),
			Vector2(1082,740),Vector2(1087,750),Vector2(1056,790),Vector2(1025,784),Vector2(910,784)])
	var pin := Vector2(1070,770)
	var hand: Dictionary = cfg.near_point
	var direction := (v(hand.tip)-v(hand.pin)).angle()
	open_palm.texture = preload("res://Pippi/images/monsters/finale/agent.png")
	open_palm.polygon = Transform2D(0.0,-pin) * path
	open_palm.uv = path
	open_palm.rotation = direction - (Vector2(952,658)-pin).angle()
	open_palm.scale = Vector2.ONE * (.314 / float(hand.width_scale))
	open_palm.z_index = 0 if live_mic else hand.z
	bones.near_hand.add_child(open_palm)
	open_palm.hide()

func spread_fingers(open: bool) -> void:
	open_palm.visible = open
	sprites.near_hand.visible = not open

# The silhouette of a straight sleeve or trouser leg sticks out at a bent
# joint. Round just the shared end of the two cutouts, once in atlas space.
const JOINT_ENDS = {
	"rear_thigh": 20.0, "rear_shin": -22.0,
	"front_thigh": 24.0, "front_shin": -25.0,
	"near_upper": 21.0, "near_fore": -20.0,
	"far_upper": 19.0, "far_fore": -18.0
}

# Jaw and collar were both present in the old neck patch, and the bowed
# head carried the jacket from its original pose on either side of the chin.
const MASKS := {
	"neck": [34,0, 100,0, 100,92, 18,92, 17,65, 28,54, 37,36],
	"face_live": [0,0, 265,0, 265,179, 229,172, 222,157, 195,147, 172,165,
		150,182, 124,194, 87,175, 0,158],
	"face_down": [0,0, 446,0, 446,126, 400,143, 373,167, 336,185, 315,216,
		305,243, 293,261, 270,263, 260,256, 246,250, 237,235,
		233,215, 212,199, 150,195, 0,185]
}

func _cutout(id: String) -> PackedVector2Array:
	var path := PackedVector2Array()
	var coords: Array = MASKS[id]
	for i in range(0, coords.size(), 2):
		path.append(Vector2(coords[i], coords[i+1]))
	return path

func _set_cutout(ink: Polygon2D, id: String, path: PackedVector2Array) -> void:
	var part: Dictionary = cfg[id]
	var r: Array = part.rect
	ink.texture = ATLAS
	ink.polygon = Transform2D(0.0, -v(part.pin)) * path
	ink.uv = Transform2D(0.0, Vector2(r[0], r[1])) * path

func _make_piece(key: String) -> Node2D:
	if key == "face":
		return Polygon2D.new()
	if key == "neck":
		var skin := Polygon2D.new()
		_set_cutout(skin, key, _cutout(key))
		return skin
	if not JOINT_ENDS.has(key):
		var sprite := Sprite2D.new()
		sprite.centered = false
		sprite.texture = ATLAS
		sprite.region_enabled = true
		sprite.region_filter_clip_enabled = true
		return sprite
	var piece := Polygon2D.new()
	var part: Dictionary = cfg[key]
	var r: Array = part.rect
	var size := Vector2(r[2], r[3])
	var radius: float = JOINT_ENDS[key]
	var center := v(part.tip) if radius > 0 else v(part.pin)
	var axis := (v(part.tip) - v(part.pin)).normalized() * signf(radius)
	var normal := Vector2(-axis.y, axis.x)
	var outline := PackedVector2Array()
	# Leave the original ink along the entire length of each limb.
	var extent := size.length()
	outline.append(center - axis * extent - normal * extent)
	outline.append(center - normal * extent)
	for j in 13:
		outline.append(center + axis.rotated((j / 12.0 - .5) * PI) * absf(radius))
	outline.append(center + normal * extent)
	outline.append(center - axis * extent + normal * extent)
	var bounds := PackedVector2Array([Vector2.ZERO,Vector2(size.x,0),size,Vector2(0,size.y)])
	var clipped: PackedVector2Array = Geometry2D.intersect_polygons(outline,bounds)[0]
	# The tops of the trousers used to include a second jacket hem.
	if key == "front_thigh":
		var waist := PackedVector2Array([Vector2(0,50), Vector2(56,31), Vector2(76,20),
				Vector2(112,14), Vector2(159,24), size, Vector2(0,size.y)])
		clipped = Geometry2D.intersect_polygons(clipped, waist)[0]
	elif key == "rear_thigh":
		var waist := PackedVector2Array([Vector2(0,21), Vector2(40,14), Vector2(91,30),
				Vector2(size.x,50), size, Vector2(0,size.y)])
		clipped = Geometry2D.intersect_polygons(clipped, waist)[0]
	_set_cutout(piece, key, clipped)
	return piece


func v(a:Array)->Vector2:return Vector2(a[0],a[1])
func weight(t:float)->Vector3:
	var j:=0
	while j<TT.size()-2 and t>TT[j+1]:j+=1
	var p:=clampf((t-TT[j])/(TT[j+1]-TT[j]),0.,1.)
	return Vector3(j,p,0.)
func at(track:Array,t:float):
	# Monotone smoothed linear segments. Important foot-contact and release keys are never overshot.
	var k=weight(t);var j:int=k.x;var u:float=k.y
	u=lerpf(u,smoothstep(0,1,u),.43)
	return lerp(track[j],track[j+1],u)
func paint(slot:String,which:String,a:Vector2,b:Vector2,width_scale:float=1.):
	var d:Dictionary=cfg[which];var ds:Vector2=v(d.tip)-v(d.pin);var dt:=b-a
	if dt.length_squared()<.01:return
	var u:=ds.normalized();var nu:=u.orthogonal();var w:=dt.normalized();var nw:=w.orthogonal()
	var l:=dt.length()/ds.length();var q:float=d.width_scale*width_scale
	var tx:=w*(u.x*l)+nw*(nu.x*q)
	var ty:=w*(u.y*l)+nw*(nu.y*q)
	var bone: Bone2D = bones[slot]
	var ink: Node2D = sprites[slot]
	if ink is Sprite2D:
		var r: Array = d.rect
		ink.region_rect = Rect2(r[0],r[1],r[2],r[3])
		ink.offset = -v(d.pin)
	elif slot == "face" and which != _expression:
		_expression = which
		_set_cutout(ink, which, _faces[which])
	ink.z_index = 0 if live_mic else d.z
	var local_pose := Transform2D(tx,ty,a)
	if entry_blend < 1.0 and entry_pose.has(slot):
		local_pose = entry_pose[slot].interpolate_with(local_pose,entry_blend)
	var want:=global_transform*local_pose
	bone.transform=bone.get_parent().global_transform.affine_inverse()*want
func rigid(slot:String,which:String,p:Vector2,heading:float,scale_:float=1.):
	var d:Dictionary=cfg[which];var rr:Vector2=v(d.tip)-v(d.pin)
	paint(slot,which,p,p+Vector2.RIGHT.rotated(heading)*rr.length()*float(d.width_scale)*scale_,scale_)
func elbow(p:Vector2,w:Vector2,a:float,b:float,side:float)->Vector2:
	var chord:=w-p;var gap:=maxf(chord.length(),.001);var u:=chord/gap
	var c:=clampf((a*a-b*b+gap*gap)/(2*gap),-a,a)
	return p+u*c+Vector2(-u.y,u.x)*side*sqrt(maxf(0.,a*a-c*c))
func far_chain(t:float)->Array:
	var k:=smoothstep(.23,.55,t)
	var c:Vector2=at(COLLAR,t);var shoulder=c+Vector2(32.,6.).rotated(lerpf(0.,-.12,k))
	var e:Vector2=shoulder+Vector2.RIGHT.rotated(deg_to_rad(at(UF,t)))*lerpf(56.5,52.,k)
	var w:Vector2=e+Vector2.RIGHT.rotated(deg_to_rad(at(LF,t)))*lerpf(45.8,43.,k)
	return [e,w]
func socket(t:float)->Vector2:
	var wr:Vector2=far_chain(t)[1]
	if entry_pose.has("far_hand"):
		var from: Vector2 = entry_pose.far_hand.origin
		var wrist := from.lerp(wr, smoothstep(0,.112,t))
		var grip := (old_grip-from).lerp(Vector2(-5,-12),smoothstep(.055,.15,t))
		return wrist + grip
	if t<=.055:return old_grip+(wr-far_chain(0.)[1])
	var u:=clampf((t-.055)/(.15-.055),0,1)
	var start=old_grip+(far_chain(.055)[1]-far_chain(0.)[1]);return start.lerp(wr+Vector2(-5,-12),u)
func sample(t:float):
	entry_blend = smoothstep(0.0, .112, t)
	var hip:Vector2=at(HIP,t);var c:Vector2=at(COLLAR,t);var eye:Vector2=at(EYE,t)
	var kneel:=smoothstep(.23,.55,t)
	var nsho=c+Vector2(-47.,1.).rotated(lerpf(0,-.14,kneel))
	var fsho=c+Vector2(32.,6.).rotated(lerpf(0,-.12,kneel))
	var nw:Vector2=at(NWRIST,t);var chain:=far_chain(t);var fw:Vector2=chain[1]
	var ne:Vector2=at(NELBOW,t)
	var fe:Vector2=chain[0]
	var nk:Vector2=at(NKNEE,t);var fk:Vector2=at(FKNEE,t)
	var toe:Vector2=at(FTOE,t);var footangle:float=deg_to_rad(at(SHOEANGLE,t))
	var fd:Dictionary=cfg.rear_shoe;var shoed=(v(fd.tip)-v(fd.pin))*float(fd.width_scale)
	var fa:Vector2=toe-shoed.rotated(footangle)
	var td:Dictionary=cfg.front_shoe;var fore_delta=(v(td.tip)-v(td.pin))*float(td.width_scale);var nt:=Vector2(-118.,-3.2)
	var na:Vector2=nt-fore_delta
	paint("rear_thigh","rear_thigh",hip+Vector2(15,0),fk)
	paint("rear_shin","rear_shin",fk,fa)
	paint("rear_shoe","rear_shoe",fa,toe)
	paint("front_thigh","front_thigh",hip+Vector2(-17.,-2.),nk)
	paint("front_shin","front_shin",nk,na)
	paint("front_shoe","front_shoe",na,nt)
	paint("jacket","jacket",hip+Vector2(3,-3),c,lerpf(1.,.96,kneel))
	paint("near_upper","near_upper",nsho,ne);paint("near_fore","near_fore",ne,nw)
	paint("far_upper","far_upper",fsho,fe);paint("far_fore","far_fore",fe,fw)
	var nh:String="near_point" if t<.114 else "near_loose" if t<.437 else "near_rest"
	rigid("near_hand",nh,nw,deg_to_rad(at(NWANGLE,t)),.97)
	spread_fingers(entry_open and t < .114)
	if t<.105:
		rigid("far_hand","far_fist",fw,deg_to_rad(lerpf(-102.,-113.,smoothstep(.055,.105,t))),.98)
	elif t<.181:
		rigid("far_hand","far_unfurl",fw,deg_to_rad(lerpf(-113.,-68.,smoothstep(.105,.181,t))),.98)
	else:
		rigid("far_hand","far_loose",fw,deg_to_rad(lerpf(53.,at(FWANGLE,t),smoothstep(.181,.32,t))),.97)
	# Use the eye as the shared position, so the authentic changed face does not jump when his expression goes slack.
	paint("neck","neck",c+Vector2(0,4),eye+Vector2(11,9+7*kneel),.94)
	var face:String="face_live" if t<.191 else "face_down"
	var d:Dictionary=cfg[face];var rr=(v(d.tip)-v(d.pin))*float(d.width_scale)
	var rot:float=deg_to_rad(at(SKULLANGLE,t) if face=="face_live" else lerpf(15.,-3.5,smoothstep(.19,.79,t)))
	var pin:Vector2=eye-rr.rotated(rot)
	rigid("face",face,pin,rr.angle()+rot)
