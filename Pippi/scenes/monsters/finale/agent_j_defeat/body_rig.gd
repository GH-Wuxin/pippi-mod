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
var skeleton:=Skeleton2D.new()
var bones:Dictionary={}
var sprites:Dictionary={}
var cfg:Dictionary
var old_grip:=Vector2(85,-299)
func _ready():
	cfg=PART.data
	skeleton.name="Bones";add_child(skeleton)
	for key in BONE_CHAINS:
		var joint:=Bone2D.new();joint.name=key;joint.rest=Transform2D.IDENTITY
		var parent_name:String=BONE_CHAINS[key]
		joint.set_autocalculate_length_and_angle(false);joint.length=20.
		var owner:Node=skeleton if parent_name=="" else bones[parent_name]
		owner.add_child(joint);bones[key]=joint
		var sprite:=Sprite2D.new();sprite.centered=false;sprite.texture=ATLAS;sprite.region_enabled=true
		sprite.name="Ink";joint.add_child(sprite);sprites[key]=sprite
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
	var bone:Bone2D=bones[slot];var s:Sprite2D=sprites[slot]
	var r:Array=d.rect
	s.region_rect=Rect2(r[0],r[1],r[2],r[3]);s.offset=-v(d.pin);s.z_as_relative=true;s.z_index=d.z
	var want:=global_transform*Transform2D(tx,ty,a)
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
	if t<=.055:return old_grip+(wr-far_chain(0.)[1])
	var u:=clampf((t-.055)/(.15-.055),0,1)
	var start=old_grip+(far_chain(.055)[1]-far_chain(0.)[1]);return start.lerp(wr+Vector2(-5,-12),u)
func sample(t:float):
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
	if t<.105:
		rigid("far_hand","far_fist",fw,deg_to_rad(lerpf(-102.,-113.,smoothstep(.055,.105,t))),.98)
	elif t<.181:
		rigid("far_hand","far_unfurl",fw,deg_to_rad(lerpf(-113.,-68.,smoothstep(.105,.181,t))),.98)
	else:
		rigid("far_hand","far_loose",fw,deg_to_rad(lerpf(53.,at(FWANGLE,t),smoothstep(.181,.32,t))),.97)
	# Use the eye as the shared position, so the authentic changed face does not jump when his expression goes slack.
	paint("neck","neck",c+Vector2(0,4),eye+Vector2(11,9),.94)
	var face:String="face_live" if t<.191 else "face_down"
	var d:Dictionary=cfg[face];var rr=(v(d.tip)-v(d.pin))*float(d.width_scale)
	var rot:float=deg_to_rad(at(SKULLANGLE,t) if face=="face_live" else lerpf(15.,-3.5,smoothstep(.19,.79,t)))
	var pin:Vector2=eye-rr.rotated(rot)
	rigid("face",face,pin,rr.angle()+rot)
