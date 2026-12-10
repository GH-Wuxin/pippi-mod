extends Node2D
## Native 2-D skin driver. Coordinates use the original atlas, not a flattened animation.
const ACTIONS=preload("res://Pippi/scenes/monsters/chirou_lab/motions.gd")
const PHRASES=preload("res://Pippi/scenes/monsters/chirou_lab/phrases.gd")
const STROKE=preload("res://Pippi/scenes/monsters/chirou_lab/stroke.gd")
const PATH="res://Pippi/images/monsters/finale/chirou.png"
const ARM=preload("res://Pippi/scenes/monsters/chirou_lab/arm_data.gd")
const REAR_LOFT=preload("res://Pippi/scenes/monsters/chirou_lab/rear_loft.gd")
const SCALE=.426
var sheet:Texture2D
var packed_limbs:Texture2D
var upper:Texture2D
var legs:Texture2D
var faces:Texture2D
var grip_tex:Texture2D
var shaft_tex:Texture2D
const HOLD := 16.7
const NEAR_REACH := 55.747
const FAR_REACH := 53.43
const FAR_LIGHT := Color(.937,.946,.987,1)
const GRIP_TILE := Vector2(120,94)
const GRIP_ORIGIN := Vector2(39,49)
# Uniform 3 px per world unit. The cut wrist/crease landmarks differ by
# camera projection; these are not dynamically squashed to fit the old hand.
const GRIP_SOCKET := [Vector2(14.34,-6.5),Vector2(12.01,-7.33),Vector2(13.42,-4.84),Vector2(13.21,-7.0)]
const BACK_OF_BACHI := -11.85
var expr:=0
var bones:={}
var artdir:="res://Pippi/scenes/monsters/chirou_lab/"
var surfaces:={}
var p:={}
var signal_motion:="idle"
var repeated:=false
var phase:=0.0
var seconds:=0.0
var beat:=1
var disabled_fx:=false
var target:=Vector2(-133,-148)
var near_tip:=Vector2.ZERO
var far_tip:=Vector2.ZERO

func tex(path:String)->Texture2D:
	if ResourceLoader.exists(path):return load(path)
	var img:=Image.load_from_file(path)
	return ImageTexture.create_from_image(img) if img and not img.is_empty() else null

func tex_for(id:int)->Texture2D:
	if id==6:return shaft_tex
	if id==5:return grip_tex
	if id==3:return upper
	if id==4:return legs
	if id==2:return faces
	if id==1:return packed_limbs
	return sheet
func plane(name:String, box:Rect2i, step:int,z:int,texid:=0,atlas:=Vector2.ZERO):
	var pts:=PackedVector2Array(); var ids:=PackedInt32Array(); var uv:=PackedVector2Array()
	var nx:=ceili(float(box.size.x)/step);var ny:=ceili(float(box.size.y)/step)
	for y in range(ny+1):
		for x in range(nx+1):
			var v:=Vector2(box.position)+Vector2(float(x)/nx*box.size.x,float(y)/ny*box.size.y)
			pts.append(v)
			var tx:Texture2D=tex_for(texid)
			uv.append((v if texid in [0,3,4] else v-Vector2(box.position)+atlas)/Vector2(tx.get_size()))
	for y in ny:
		for x in nx:
			var i:=y*(nx+1)+x
			ids.append_array(PackedInt32Array([i,i+1,i+nx+2,i,i+nx+2,i+nx+1]))
	var node:=MeshInstance2D.new();node.name=name;node.z_index=z;node.texture=tex_for(texid);add_child(node)
	surfaces[name]=[pts,ids,uv,node,texid]

func patch(name:String,outline:PackedVector2Array,z:int):
	var pts:=outline;var uv:=PackedVector2Array();for v in pts:uv.append(v/Vector2(sheet.get_size()))
	var idx:=Geometry2D.triangulate_polygon(pts);var node:=MeshInstance2D.new();node.name=name;node.z_index=z;node.texture=sheet;add_child(node);surfaces[name]=[pts,idx,uv,node,0]
func _ready():
	sheet=tex(PATH);packed_limbs=tex(artdir+"limbs.png");faces=tex(artdir+"faces.png")
	texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR
	upper=tex(artdir+"performer-upper.png");legs=tex(artdir+"performer-legs.png")
	grip_tex=tex(artdir+"bachi-grips.png");shaft_tex=tex(artdir+"bachi-shaft.svg")
	plane("RearLeg",Rect2i(363,608,118,204),6,-3,4)
	plane("LeadLeg",Rect2i(235,608,101,204),6,-2,4)
	plane("RearBoot",Rect2i(412,795,72,98),7,-1,4)
	plane("LeadBoot",Rect2i(237,795,87,98),7,0,4)
	plane("Body",Rect2i(108,0,687,724),12,1,3)
	plane("Face",Rect2i(244,174,225,180),12,2,2)
	skin_setup()
	rear_skin_layer("RearFore",true,4)
	# Stable stage-depth ordering. Even at crossed wrists, near objects break
	# the contours of far objects, never vice versa. Keep the old parent-relative
	# 3–6 z interval so the instrument, props and game overlays do not move depth.
	plane("RearShaft",Rect2i(0,0,192,16),192,4,6)
	plane("RearGrip",Rect2i(0,0,120,94),120,4,5)
	plane("LeadShaft",Rect2i(0,0,192,16),192,6,6)
	plane("LeadGrip",Rect2i(0,0,120,94),120,6,5)
	for name in ["RearSkin","RearFore","RearShaft","RearGrip"]:surfaces[name][3].modulate=FAR_LIGHT
	patch("YokeL",PackedVector2Array([Vector2(289,344),Vector2(307,337),Vector2(339,340),Vector2(352,354),Vector2(350,370),Vector2(343,380),Vector2(337,386),Vector2(330,391),Vector2(322,394),Vector2(314,397),Vector2(306,401),Vector2(299,406),Vector2(291,410),Vector2(283,412),Vector2(276,409),Vector2(276,397),Vector2(282,383)]),5)
	patch("YokeR",PackedVector2Array([Vector2(349,344),Vector2(398,334),Vector2(430,334),Vector2(453,349),Vector2(466,373),Vector2(473,396),Vector2(466,415),Vector2(446,427),Vector2(429,425),Vector2(413,413),Vector2(397,400),Vector2(382,387),Vector2(366,376),Vector2(354,370)]),3)
	make_skeleton()

func authored_source(vs:Array,origin:Vector2,axis:Vector2)->Array:
	# Retain the original artist's shoulder / elbow / forearm, but clip out
	# every original fist and shaft triangle before building the wrist socket.
	var out:Array=[]
	var prev:Vector3=vs.back()
	var prev_d:float=(Vector2(prev.x,prev.y)-origin).dot(axis)
	for entry in vs:
		var v:Vector3=entry
		var d:float=(Vector2(v.x,v.y)-origin).dot(axis)
		if (d<=0.)!=(prev_d<=0.):out.append(prev.lerp(v,prev_d/(prev_d-d)))
		if d<=0.:out.append(v)
		prev=v;prev_d=d
	return out

func rear_skin_layer(name:String,above_cape:bool,z:int):
	var strips:Array=REAR_LOFT.mesh_data(Vector2(sheet.get_size()),above_cape)
	var layer:=MeshInstance2D.new()
	layer.name=name;layer.z_index=z;layer.texture=sheet;add_child(layer)
	surfaces[name]=[strips[0],strips[1],strips[2],layer,0,strips[3]]

func skin_setup():
	var db=ARM.DATA
	for name in ["LeadSkin","RearSkin"]:
		if name=="RearSkin":
			rear_skin_layer(name,false,3)
			continue
		var leading:bool=true
		var def:Dictionary=db[name]
		var a:=Vector2(def.a[0],def.a[1]);var e:=Vector2(def.e[0],def.e[1]);var w:=Vector2(def.w[0],def.w[1])
		var axis:Vector2=(w-e).normalized()
		var cut:Vector2=w-axis*(12. if leading else 17.)
		var vs:=PackedVector2Array();var uv:=PackedVector2Array();var wt:=PackedFloat32Array();var ids:=PackedInt32Array()
		var atlas:Vector2=Vector2(sheet.get_size());var lookup:Dictionary={}
		for i in range(0,def.indices.size(),3):
			var verts:Array=[]
			for j in 3:
				var row:Array=def.nodes[def.indices[i+j]]
				verts.append(Vector3(row[0],row[1],row[2]))
			var clipped:Array=authored_source(verts,cut,axis)
			if clipped.size()<3:continue
			var references:PackedInt32Array=[]
			for raw in clipped:
				var v:Vector2=Vector2(raw.x,raw.y)
				var key:=Vector2i(roundi(v.x*4096.),roundi(v.y*4096.))
				if not lookup.has(key):
					lookup[key]=vs.size()
					vs.push_back(v);uv.push_back(v/atlas);wt.push_back(raw.z)
				references.push_back(int(lookup[key]))
			for tri in range(1,references.size()-1):
				ids.append_array(PackedInt32Array([references[0],references[tri],references[tri+1]]))
		var node:=MeshInstance2D.new();node.name=name;node.z_index=5 if leading else 3;node.texture=sheet;add_child(node)
		surfaces[name]=[vs,ids,uv,node,0,wt,[a,e,cut]]

func skin(v:Vector2,weight:float,bind:Array,joints:Array,lead:bool)->Vector2:
	var a:Vector2=bind[0];var e:Vector2=bind[1];var cut:Vector2=bind[2]
	var u:Vector2=joints[1]-joints[0];var f:Vector2=joints[2]-joints[1]
	var fore:Vector2=cut-e
	var local:Vector2=v-e
	var t:float=local.dot(fore.normalized())
	# Keep material length and natural wrist taper; do not pull the hand in
	# two directions at once. Slight overlap is inside the generated heel.
	var fore_t:float=t/fore.length()
	var blend:float=smoothstep(.72,1.,fore_t)*weight
	local=fore.normalized()*t+(local-fore.normalized()*t)*(1.-.32*blend)
	var ar:float=lerp_angle(u.angle()-(e-a).angle(),f.angle()-fore.angle(),weight)
	var sc:float=lerpf(u.length()/a.distance_to(e),(f.length()+.7)/fore.length(),weight)
	var q:Vector2=joints[1]+local.rotated(ar)*sc
	# Ease the last part of the skin into the anatomical wrist seam, keeping
	# the upstream elbow path, plotted wrist bone, palm pivot and stick fixed.
	var grip:Dictionary=p.ng if lead else p.fg
	var seat:Vector2=(grip.socket-joints[2])*smoothstep(.52,1.,fore_t)*smoothstep(.58,.99,weight)
	if lead:return q+seat
	# Reproject only pronounced excess around the rear elbow when the original
	# deeply bent art is used relatively straight. Never scale the width of
	# the arm based on sprite rotation or squeeze out its original midtone.
	var a0:Vector2=joints[0];var a1:Vector2=joints[1];var a2:Vector2=joints[2]
	var tu:float=clampf((q-a0).dot(u)/u.length_squared(),0.,1.)
	var tf:float=clampf((q-a1).dot(f)/f.length_squared(),0.,1.)
	var cu:Vector2=a0+tu*u;var cf:Vector2=a1+tf*f
	var use_fore:bool=q.distance_squared_to(cf)<q.distance_squared_to(cu)
	var c:Vector2=cf if use_fore else cu
	var rad:float=lerpf(8.7,4.7,smoothstep(.14,1.,tf)) if use_fore else lerpf(9.1,7.0,smoothstep(.25,1.,tu))
	var d:Vector2=q-c
	var length:float=d.length();var soft:float=rad*.61
	if length>soft:q=c+d/length*(soft+(rad-soft)*(1.-exp(-(length-soft)/(rad-soft))))
	return q+seat

func close_grip(lead:bool):
	var a:Array=p.na if lead else p.fa
	var desired:float=p.nang if lead else p.fang
	var wrist:Vector2=a[2]
	var spin:float=(wrist-a[1]).angle()
	# Do not turn the wrist into a hinge with an impossible >90° kink.
	# Actual contacts for DON/RIM/FACET fall wholly within this range.
	var angle:float=spin+clampf(angle_difference(spin,desired),deg_to_rad(-61.),deg_to_rad(61.))
	var engaged:bool=signal_motion in ["don","rim","cut","gem","facet"] and (signal_motion not in ["rim","gem"] or beat%2==int(lead)) and (signal_motion!="don" or lead) and (signal_motion!="cut" or lead)
	var view:int=1 if engaged and phase>=.86 and phase<1.20 else 0
	var vertical:float=([-.714,.376] if lead else [.201,1.034])[view]*1.53
	var canonical:float=angle+PI
	var d:Vector2=Vector2.from_angle(angle)
	var reach:float=NEAR_REACH if lead else FAR_REACH
	# Same grip dot in both textures. A single rigid shaft goes through the
	# index/thumb plane; a second wood piece can never appear behind the wrist.
	var pivot:Vector2=wrist+d*HOLD
	a[2]=pivot+Vector2(17.3,vertical).rotated(canonical)
	var socket:Vector2=pivot+GRIP_SOCKET[view+(0 if lead else 2)].rotated(canonical)
	var info:Dictionary={"pivot":pivot,"angle":angle,"roll":view,"tip":wrist+d*reach,"socket":socket}
	if lead:
		p.nang=angle;p.ng=info;near_tip=info.tip
	else:
		p.fang=angle;p.fg=info;far_tip=info.tip

func grip_vertex(v:Vector2,name:String)->Vector2:
	var lead:bool=name.begins_with("Lead")
	var g:Dictionary=p.ng if lead else p.fg
	var pivot:Vector2=g.pivot
	var angle:float=g.angle
	if name.ends_with("Grip"):
		return pivot+((v-GRIP_ORIGIN)/3.).rotated(angle+PI)
	var reach:float=(NEAR_REACH if lead else FAR_REACH)-HOLD
	return pivot+Vector2(lerpf(reach+.15,BACK_OF_BACHI,v.x/192.),(v.y-8.)*.318).rotated(angle)

func make_skeleton():
	var sk:=Skeleton2D.new();sk.name="ChirouSkeleton";add_child(sk)
	var spec:=[["Pelvis",""],["Spine","Pelvis"],["Neck","Spine"],["Hood","Neck"],["Clasp","Spine"],["CapeNear","Clasp"],["CapeFar","Clasp"],["Skirt","Pelvis"],["HemLeft","Skirt"],["HemRight","Skirt"]]
	for n in ["Lead","Rear"]:
		spec.append_array([[n+"Upper","Spine"],[n+"Fore",n+"Upper"],[n+"Hand",n+"Fore"],[n+"Stick",n+"Hand"],[n+"Thigh","Pelvis"],[n+"Shin",n+"Thigh"],[n+"Foot",n+"Shin"]])
	for pair in spec:
		var b:=Bone2D.new();b.name=pair[0];b.set_autocalculate_length_and_angle(false);b.length=13;b.rest=Transform2D.IDENTITY
		var parent_node:Node=sk if pair[1]=="" else bones[pair[1]]
		parent_node.add_child(b);bones[pair[0]]=b
func place_bone(n:String,v:Vector2,a:float):
	bones[n].global_transform=global_transform*Transform2D(a,v)
func local_bone(n:String)->Vector2:return to_local(bones[n].global_position)
func bind_joints():
	place_bone("Pelvis",p.hip,0);place_bone("Spine",p.hip,p.sp);place_bone("Neck",p.neck,p.hd);place_bone("Hood",p.neck,p.hd)
	place_bone("Clasp",body(dst_to_source(p.neck)+Vector2(0,16)),p.sp)
	place_bone("CapeNear",body(Vector2(764,567)),float(p.tail)*.018);place_bone("CapeFar",body(Vector2(198,698)),float(p.tail)*-.015)
	place_bone("Skirt",p.hip,p.sp*.4);place_bone("HemLeft",body(Vector2(198,621)),p.sp*.31);place_bone("HemRight",body(Vector2(555,595)),p.sp*.35)
	for side in ["Lead","Rear"]:
		var a:Array=p.na if side=="Lead" else p.fa;var l:Array=p.L if side=="Lead" else p.R
		var ang:float=p.nang if side=="Lead" else p.fang
		place_bone(side+"Upper",a[0],(a[1]-a[0]).angle());place_bone(side+"Fore",a[1],(a[2]-a[1]).angle());place_bone(side+"Hand",a[2],ang+PI);place_bone(side+"Stick",p.ng.pivot if side=="Lead" else p.fg.pivot,ang)
		place_bone(side+"Thigh",l[0],(l[1]-l[0]).angle());place_bone(side+"Shin",l[1],(l[2]-l[1]).angle());place_bone(side+"Foot",l[2],p.footL if side=="Lead" else p.footR)
		for j in 3:a[j]=local_bone(side+["Upper","Fore","Hand"][j]);l[j]=local_bone(side+["Thigh","Shin","Foot"][j])
func dst_to_source(v:Vector2)->Vector2:return v/SCALE+Vector2(363,884)
func smooth(a:float,b:float,x:float)->float:return smoothstep(a,b,x)
func kin(o:Vector2,t:Vector2,l1:float,l2:float,elbow_sign:float)->Array:
	var vec:=t-o;var d:=clampf(vec.length(),absf(l1-l2)+.1,l1+l2-.1);var along:=vec.normalized();var dx:float=(l1*l1-l2*l2+d*d)/(2*d)
	return [o,o+along*dx+Vector2(-along.y,along.x)*elbow_sign*sqrt(maxf(0,l1*l1-dx*dx)),o+along*d]
func segment(v:Vector2,a:Vector2,b:Vector2,o:Vector2,t:Vector2)->Vector2:
	return o+(v-a).rotated((t-o).angle()-(b-a).angle())*((t-o).length()/(b-a).length())
func dst(v:Vector2)->Vector2:return (v-Vector2(363,884))*SCALE
func sm(v:Vector2,deg:float)->Vector2:return v.rotated(deg_to_rad(deg))
func keys(t:float,ks:Array)->Array:
	if t<=ks[0][0]:return ks[0]
	for i in range(1,ks.size()):
		if t<=ks[i][0]:
			var a:Array=ks[i-1];var b:Array=ks[i];var q:=smoothstep(float(a[0]),float(b[0]),t);var out:=[t]
			for j in range(1,a.size()):out.append(lerpf(float(a[j]),float(b[j]),q))
			return out
	return ks.back()

# hips x/y, spine/head rotation, lead step, rear lift, wrist XY, tip angle,
# counter-hand XY/tip, cape drag. Technique: planted back heel in load, lead heel
# visibly receives mass before the wrist turns over, back hand counters the beat.
const DON=[
[0,0,0,-3,0,0,0,-57,-222,-120,43,-216,-69,0],
[.20,6,1,3,2,0,0,-54,-227,-111,46,-209,-77,-1],
[.51,14,-1,7,-1,-3,0,-57,-251,-119,45,-196,-61,-5],
[.73,1,1,-5,-8,-11,2,-62,-253,-139,43,-192,-36,-9],
[.91,-16,5,-12,-9,-18,3,-80,-213,-194,41,-205,-52,2],
[1,-25,8,-16,-11,-18,5,-98,-185,-227,38,-218,-76,12],
[1.20,-22,10,-13,-8,-18,4,-90,-202,-199,39,-221,-92,16],
[1.52,-8,4,-7,1,-12,1,-67,-217,-147,41,-217,-81,8],
[2,0,0,-3,0,0,0,-57,-222,-120,43,-216,-69,0]]
func rim_angle(wrist:Vector2,reach:float,front:bool)->float:
	var angle:=0.;var best:=1e12
	for j in 49:
		var u:=j/48.;var a:=lerpf(-2.42,-1.77,u) if front else lerpf(.16,.84,u)
		var spot:=Vector2(-133+42*cos(a),-148+13.5*sin(a))
		var err:=absf(wrist.distance_to(spot)-reach)
		if err<best:best=err;angle=(spot-wrist).angle()
	return angle

func phrase_keys(t:float)->Array:
	var k:Array=PHRASES.at(signal_motion,beat,t)
	if not repeated or beat<=1 or t>=1.0 or signal_motion not in ["rim","gem","facet"]:return k
	# The native contact callbacks are separated by 4/5 frames (FACET 0.22s).
	# Begin from the previous contact, exchange hands once, never reset the chest/feet.
	var previous:Array=PHRASES.at(signal_motion,beat-1,1.0)
	var next:Array=PHRASES.at(signal_motion,beat,1.0)
	var away:Array=PHRASES.at(signal_motion,beat-1,1.21)
	var ready:Array=PHRASES.at(signal_motion,beat,.72)
	var mix:Array=previous.duplicate()
	for i in range(1,16):mix[i]=lerpf(float(previous[i]),float(next[i]),.50)
	for i in range(9,15):
		if signal_motion=="facet":mix[i]=lerpf(float(away[i]),float(ready[i]),.35)
		elif (i<=11)==bool(beat%2):mix[i]=ready[i]
		else:mix[i]=away[i]
	var left:Array=previous if t<=.48 else mix
	var right:Array=mix if t<=.48 else next
	var a:float=smoothstep(0,.48,t) if t<=.48 else smoothstep(.48,1,t)
	for i in range(1,16):k[i]=lerpf(float(left[i]),float(right[i]),a)
	return k
func phrase(t:float,clock:float):
	var k:Array=phrase_keys(t)
	var base:=dst(Vector2(361,591));var pelvis:=base+Vector2(k[1],k[2])
	var spine:=deg_to_rad(float(k[3]));var gaze:=deg_to_rad(float(k[4]))
	var nl:=pelvis+(dst(Vector2(322,394))-base).rotated(spine);var fl:=pelvis+(dst(Vector2(400,402))-base).rotated(spine)+Vector2(3,3)
	var legL:=kin(pelvis+Vector2(-24,7),Vector2(-39+k[5],-17-k[7]),47,57,1)
	var legR:=kin(pelvis+Vector2(18,8),Vector2(40+k[6],-17-k[8]),44,61,1)
	var na:=STROKE.chain(nl,k[9],k[10],45,40);var fa:=STROKE.chain(fl,k[12],k[13],44,40)
	var drag1:Array=phrase_keys(maxf(0,t-.08));var drag2:Array=phrase_keys(maxf(0,t-.20))
	p={"hip":pelvis,"rest":base,"sp":spine,"hd":gaze,"neck":pelvis+(dst(Vector2(350,349))-base).rotated(spine),"L":legL,"R":legR,"footL":deg_to_rad(-k[7]*.76),"footR":deg_to_rad(k[8]*.8),"na":na,"fa":fa,"nang":deg_to_rad(k[11]),"fang":deg_to_rad(k[14]),"tail":k[15],"drag1":drag1[15],"drag2":drag2[15]}
	if signal_motion=="rim" or signal_motion=="facet":
		var w:=pow(maxf(0,1-absf(1.-t)/.22),2.)
		var center:=signal_motion=="facet"
		if center or beat%2:
			var wrist:Vector2=na[2];var y:float=-150 if center else -134.8
			p.nang=lerp_angle(p.nang,(-PI-asin(clampf((y-wrist.y)/55.747,-.95,.95))) if center else rim_angle(wrist,55.747,true),w)
		if center or not (beat%2):
			var wrist:Vector2=fa[2];var y:float=-150 if center else -140.6
			p.fang=lerp_angle(p.fang,(-PI-asin(clampf((y-wrist.y)/53.43,-.95,.95))) if center else rim_angle(wrist,53.43,false),w)
	if signal_motion=="defeat":
		var settle:=smoothstep(.73,1.30,t)
		p.R[1]=p.R[1].lerp(Vector2(31,-13),settle)
		p.R[2]=p.R[2].lerp(Vector2(64,-5),settle)
		p.footR=deg_to_rad(29.*settle);p.footL=deg_to_rad(-2.*settle)

func make(t:float,clock:float):
	if signal_motion not in ["don","idle"]:
		phrase(t,clock)
		return
	var track:=ACTIONS.get_keys(signal_motion,beat,DON)
	var k:=keys(t,track)
	var drag1:=float(keys(maxf(0,t-.075),track)[13])
	var drag2:=float(keys(maxf(0,t-.17),track)[13])
	var dim:=1.0 if t==0 else 0.0
	var breath:=sin(clock*3.18)*dim
	var ordinary:=signal_motion in ["don","idle"]
	var fpose:=STROKE.at(t if signal_motion=="don" else 0.)
	if ordinary:
		k=k.duplicate();k[1]=fpose[1];k[2]=fpose[2];k[3]=fpose[3];k[4]=fpose[4];k[5]=0.;k[6]=0.;k[13]=fpose[11]
		drag1=STROKE.at(maxf(0.,t-.075))[11];drag2=STROKE.at(maxf(0.,t-.19))[11]
	var hx:=float(k[1]);var hy:=float(k[2])+2.0*breath
	var pelvis:=dst(Vector2(361,591))+Vector2(hx,hy)
	var centre:=dst(Vector2(361,591))
	var spine:=deg_to_rad(float(k[3])+.85*breath)
	var neck:=pelvis+(dst(Vector2(350,349))-centre).rotated(spine)
	var headangle:=deg_to_rad(float(k[4])+.55*breath)
	var nl:=pelvis+(dst(Vector2(322,394))-centre).rotated(spine);var fl:=pelvis+(dst(Vector2(400,402))-centre).rotated(spine)
	var plant:=0.0
	if t>.2 and t<.91:plant=8*sin(PI*(t-.2)/.71)
	if t>1.22 and t<1.99:plant=10*sin(PI*(t-1.22)/.77)
	if signal_motion=="defeat":plant=2*maxf(0,sin(PI*minf(t,1)))
	elif signal_motion not in ["don","rim","enter","facet"]:plant*=.24
	if ordinary:plant=0.
	var lead:=Vector2(-39+float(k[5]),-1-plant);var rear:=Vector2(40,-1-float(k[6]))
	p={"drag1":drag1+breath,"drag2":drag2+1.5*breath,"hip":pelvis,"rest":centre,"neck":neck,"sp":spine,"hd":headangle,"L":kin(pelvis+Vector2(-24,7),lead+Vector2(0,-16),47,57,1),"R":kin(pelvis+Vector2(18,8),rear+Vector2(0,-16),44,61,1),"na":kin(nl,Vector2(k[7],k[8])+Vector2(0,breath),42,42,-1),"fa":kin(fl,Vector2(k[10],k[11])+Vector2(0,-breath),38,37,1),"fang":deg_to_rad(float(k[12])),"nang":deg_to_rad(float(k[9])),"tail":float(k[13])+2*breath,"footL":deg_to_rad(2.5*smooth(0,14,-float(k[5]))),"footR":deg_to_rad(float(k[6])*1.15)}
	if ordinary:
		p.na=STROKE.chain(nl,float(fpose[5]),float(fpose[6]),45.,40.)
		var rear_load:float=smoothstep(.14,.82,t)*(1.-smoothstep(1.14,1.86,t)) if signal_motion=="don" else 0.
		p.fa=STROKE.chain(fl+Vector2(3.,3.),92.+1.8*rear_load,150.-4.*rear_load,44.,40.)
		p.nang=deg_to_rad(float(fpose[7]));p.fang=deg_to_rad(173.-2.*rear_load)
		var contact_w:=pow(maxf(0.,1.-absf(1.-t)/.16),3.) if signal_motion=="don" else 0.
		var w:Vector2=p.na[2];var aim:float=-PI-asin(clampf((target.y-w.y)/55.747,-.88,.88))
		p.nang=lerp_angle(p.nang,aim,contact_w)
	if signal_motion=="defeat":
		var n:=smooth(.74,1.62,t)
		var back:Array=p.R
		back[1]=back[1].lerp(Vector2(34,-10),n)
		back[2]=back[2].lerp(Vector2(66,-3),n)
		p.footR=lerpf(p.footR,deg_to_rad(25),n)
		p.footL=lerpf(p.footL,deg_to_rad(-3),n)
func body(v:Vector2)->Vector2:
	var raw:=dst(v);var hip:Vector2=p.hip;var base:Vector2=p.rest
	var torso:Vector2=hip+(raw-base).rotated(p.sp)
	var head:Vector2=p.neck+(raw-dst(Vector2(350,349))).rotated(p.hd)
	var headw:=1-smooth(314,373,v.y)
	var q:=torso.lerp(head,headw)
	var framing:float=smooth(218,327,v.y)*(1-smooth(327,363,v.y))*maxf(smooth(448,504,v.x),1-smooth(239,282,v.x))
	q+=Vector2(.20*float(p.tail),-.065*float(p.tail))*framing
	if v.y>426:
		var tail:=smooth(438,725,v.x)*(1-smooth(548,616,v.y))+smooth(279,147,v.x)*smooth(442,625,v.y)
		var skew:=smooth(439,666,v.y)
		var fold:=sin(v.x*.018+seconds*3.6+float(p.tail)*.035)
		var coat:=smooth(438,719,v.x)*(1.0-smooth(554,620,v.y))+(1.-smooth(185,279,v.x))*smooth(450,640,v.y)
		var fabric:=lerpf(float(p.drag1),float(p.drag2),clampf(coat,0,1))
		var hem:=smooth(525,661,v.y)*(1.0-clampf(coat,0,1))
		q+=Vector2(1.8*fold*skew,1.7*fold*skew)+Vector2(fabric*(.58*skew+tail),-fabric*tail*.4)+Vector2(-.30*float(p.drag2),.16*float(p.drag1))*hem+Vector2(-.12*(hip.x-base.x)*skew,0)
	return q
func leg_skin(v:Vector2,lead:bool,shoe:bool)->Vector2:
	# Separate strips cannot occlude one another with folding transparent triangles.
	# Structural cuff anchor is the first row of the rigid shoe: both pieces use
	# the exact same world centre & cross section there, even during deep kneeling.
	var chain:Array=p.L if lead else p.R
	var a:=Vector2(301,646) if lead else Vector2(400,645)
	var k:=Vector2(282,735) if lead else Vector2(436,735)
	var h:=Vector2(272,841) if lead else Vector2(450,841)
	var ankle:Vector2=chain[2]
	var foot:float=p.footL if lead else p.footR
	var fixed:Vector2=ankle+((v-h)*SCALE).rotated(foot)
	if shoe or v.y>=795.:return fixed
	var cuffsrc:=Vector2(h.x,795.);var cuff:Vector2=ankle+((cuffsrc-h)*SCALE).rotated(foot)
	var ut:float=(chain[1]-chain[0]).angle()-(k-a).angle()
	var lt:float=(cuff-chain[1]).angle()-(cuffsrc-k).angle()
	var m:float=(v.y-a.y)/(k.y-a.y) if v.y<=k.y else (v.y-k.y)/(795.-k.y)
	var centre:Vector2=chain[0].lerp(chain[1],m) if v.y<=k.y else chain[1].lerp(cuff,m)
	var ref:Vector2=a.lerp(k,m) if v.y<=k.y else k.lerp(cuffsrc,m)
	var ang:=lerp_angle(ut,lt,smoothstep(k.y-13.,k.y+13.,v.y))
	ang=lerp_angle(ang,foot,smoothstep(775.,795.,v.y))
	return centre+Vector2((v.x-ref.x)*SCALE,0).rotated(ang)
func pose(kind:String,t:float,clock:float,num:=1,series:=false):
	if surfaces.is_empty():return
	signal_motion=kind;phase=t;seconds=clock;beat=num;repeated=series
	make(0 if kind=="idle" else t,clock)
	close_grip(true);close_grip(false)
	bind_joints()
	expr=0 if t<=.14 or t>=1.77 else 1 if t<.95 or t>1.30 else 2
	if kind=="idle" and fmod(clock,3.8)>3.64:expr=6
	if kind=="perfect" and t>.46 and t<1.72:expr=4
	if kind=="hurt" and t>.2 and t<1.64:expr=3
	if kind=="defeat":expr=3 if t>.18 and t<.95 else 5 if t>=.95 else 0
	if kind=="cut" or kind=="gem":expr=1 if t>.2 and t<1.72 else 0
	if kind=="enter":expr=1 if t>.40 and t<1.5 else 0
	for name in surfaces:
		var z:Array=surfaces[name];var vs:PackedVector2Array=z[0].duplicate()
		if name in ["RearLeg","LeadLeg","RearBoot","LeadBoot"]:
			var lead:bool=name.begins_with("Lead");var shoe:bool=name.ends_with("Boot")
			for i in vs.size():vs[i]=leg_skin(vs[i],lead,shoe)
		elif name=="LeadSkin":
			for i in vs.size():vs[i]=skin(vs[i],z[5][i],z[6],p.na,true)
		elif name in ["RearSkin","RearFore"]:
			var rows:Array=REAR_LOFT.path(p.fa[0],p.fa[1],p.fg.socket)
			for i in vs.size():
				var v:=vs[i]
				var e:Array=rows[int(v.y)]
				vs[i]=e[0]+e[1]*float(e[2])*float(REAR_LOFT.WIDTHS[int(v.x)])
		elif name.ends_with("Grip") or name.ends_with("Shaft"):
			for i in vs.size():vs[i]=grip_vertex(vs[i],name)
		else:
			for i in vs.size():vs[i]=body(vs[i])
		var a:=[];a.resize(Mesh.ARRAY_MAX);a[Mesh.ARRAY_VERTEX]=vs;var uv:PackedVector2Array=z[2]
		if name=="Face":
			uv=uv.duplicate()
			for j in uv.size():uv[j]+=Vector2(.25*(expr%4),.5*floori(expr/4.0))
		if name.ends_with("Grip"):
			var lead:bool=name.begins_with("Lead")
			var view:int=p.ng.roll if lead else p.fg.roll
			uv=uv.duplicate()
			for j in uv.size():uv[j]+=Vector2(.5*view,0. if lead else .5)
		a[Mesh.ARRAY_TEX_UV]=uv;a[Mesh.ARRAY_INDEX]=z[1]
		if name in ["RearSkin","RearFore"]:a[Mesh.ARRAY_COLOR]=z[5]
		var mesh:=ArrayMesh.new();mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,a);z[3].mesh=mesh
	queue_redraw()
