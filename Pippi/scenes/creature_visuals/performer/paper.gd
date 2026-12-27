extends Node2D
# Pippi, combat view. The silhouette is generated from the pose. The head,
# expressions, barrel and hands sample the mod's original character artwork.
const Bones=preload("res://Pippi/scenes/creature_visuals/performer/dance.gd")
const OPEN=preload("res://Pippi/images/creature_visuals/pippi/key_poses/ready.png")
const BLINK=preload("res://Pippi/images/creature_visuals/pippi/key_poses/ready_blink.png")
const PEN=preload("res://Pippi/images/creature_visuals/pippi/stylus/power_stylus.png")
const SHOE=preload("res://Pippi/images/creature_visuals/pippi/stylus/idle.png")
const INK=Color("291d2a")
const NAVY=Color("14172b")
const FLESH=Color("ffe5e1")
const SOFT=Color("f9b1b8")
const SHADE=Color("ec9cae")
const PAPER=Color("fff9fb")
const FOLD=Color("cbc7da")
const BLUE=Color("303654")
const TIE=Color("232a4a")
const PI2=PI*.5
# A limb bends, but the connectivity of each shaded strip never changes.
# Keep one immutable index buffer for each combination of rows and columns.
static var strips:Dictionary[Vector2i,PackedInt32Array]={}
static var knee_shading:=PackedColorArray()
static var sock_shading:=PackedColorArray()
static var pleats:Array[PackedColorArray]=[]
var moving_hair:=PackedInt32Array()

static func triangles(rows:int,cols:int=3)->PackedInt32Array:
	var layout:=Vector2i(rows,cols)
	if strips.has(layout):return strips[layout]
	var order:=PackedInt32Array()
	for i in rows-1:
		for j in cols-1:
			var v0:=i*cols+j
			order.append_array(PackedInt32Array([v0,v0+1,v0+cols,v0+1,v0+cols+1,v0+cols]))
	strips[layout]=order
	return order

static func prepare_cloth():
	if not pleats.is_empty():return
	for j in 13:
		var shade:=Color("f386a1")
		shade.a=.43*(1.0-smoothstep(4,8,j))
		knee_shading.append(shade)
		knee_shading.append(shade)
	for color:Color in [Color("222741"),Color("303552"),Color("2c314f"),Color("353a5b"),Color("2d3251"),Color("242944")]:
		pleats.append(PackedColorArray([color.darkened(.24),color.darkened(.16),color,color.darkened(.045),color,color,color.lightened(.024)]))

# Store the circular profile once. Fingers, sleeve joins and stitching
# can share one immutable disk in the renderer.
static var cap:ArrayMesh
static func circle_mesh()->ArrayMesh:
	var data:=[]
	data.resize(Mesh.ARRAY_MAX)
	var vertices:=PackedVector2Array()
	for i in 64:vertices.append(Vector2.from_angle(i*TAU/64.0))
	data[Mesh.ARRAY_VERTEX]=vertices
	data[Mesh.ARRAY_INDEX]=Geometry2D.triangulate_polygon(vertices)
	var mesh:=ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,data)
	return mesh

func disk(center:Vector2,radius:float,tint:Color):
	if cap==null:cap=circle_mesh()
	draw_mesh(cap,null,Transform2D(Vector2(radius,0),Vector2(0,radius),center),tint)

var rig:=Bones.new()
var d:Dictionary
var show_bones:=false
var face_indices:=PackedInt32Array()
var face_uvs:=PackedVector2Array()
var face_points:=PackedVector2Array()
var face_vertices:=PackedVector2Array()
var face_weights:=PackedVector3Array()
var face_tint:=PackedColorArray([Color.WHITE])

func _ready():
	texture_filter=CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	add_child(rig)
	rig.build()
	prepare_cloth()
	d=rig.data
	build_portrait()

# Button placket, collar, palm and finger highlights are drawn in local
# space. Keep their contours and fill meshes across poses, never a frame
# or a transformed world position. The tie and pleats remain independent.
class Detail:
	var fill:ArrayMesh
	var pigment:Color
	var line:=PackedVector2Array()
	var stroke:Color
	var width:=0.0

static var motifs:Dictionary={}
var collecting:=false
var parts:Array[Detail]=[]

func stamp(key:StringName,source:Callable):
	if not motifs.has(key):
		collecting=true
		source.call()
		motifs[key]=parts
		parts=[]
		collecting=false
	for item:Detail in motifs[key]:
		if item.fill!=null:draw_mesh(item.fill,null,Transform2D.IDENTITY,item.pigment)
		if item.width>0:draw_polyline(item.line,item.stroke,item.width,false)

func detail(points:PackedVector2Array,paint:Color,line:Color,width:float,solid:bool):
	var item:=Detail.new()
	if solid:
		var arrays:=[]
		arrays.resize(Mesh.ARRAY_MAX)
		arrays[Mesh.ARRAY_VERTEX]=points
		arrays[Mesh.ARRAY_INDEX]=Geometry2D.triangulate_polygon(points)
		item.fill=ArrayMesh.new()
		item.fill.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
		item.pigment=paint
	if width>0:
		if solid:points.append(points[0])
		item.line=points
		item.width=width
		item.stroke=line
	parts.append(item)

# A smooth boundary through a small set of hand-placed contour anchors.
func smooth_line(points:PackedVector2Array,loop:bool,sub:int=4)->PackedVector2Array:
	var out:=PackedVector2Array()
	var n:=points.size()
	for i in range(n if loop else n-1):
		var a:=points[i]
		var b:=points[(i+1)%n]
		var pre:=points[(i+n-1)%n] if loop or i>0 else a
		var post:=points[(i+2)%n] if loop or i<n-2 else b
		out.append(a)
		for j in range(1,sub):
			out.append(a.cubic_interpolate(b,pre,post,float(j)/sub))
	out.append(points[0] if loop else points[n-1])
	return out

func ink(points:PackedVector2Array,c:Color=INK,w:float=.85):
	if collecting:
		detail(smooth_line(points,false),Color.WHITE,c,w,false)
	else:draw_polyline(smooth_line(points,false),c,w,false)
func shape(pts:PackedVector2Array,fill:Color,line:Color=INK,width:float=.85,rounded:bool=true):
	var ps:=pts
	if rounded: ps=smooth_line(pts,true).slice(0,-1)
	if collecting:
		detail(ps,fill,line,width,true)
		return
	if ps.size()>2:
		var order:=Geometry2D.triangulate_polygon(ps)
		if order.size()>0:
			RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),order,ps,PackedColorArray([fill]))
	if width>0:
		ps.append(ps[0])
		draw_polyline(ps,line,width,false)
func flat(pts:PackedVector2Array,fill:Color):
	shape(pts,fill,INK,0,false)
func v(x:float,y:float)->Vector2:
	return Vector2(x,y)

# Each row is [longitudinal location, left edge, right edge]. Soft flesh
# and cloth are drawn as bent, tapered strips with a continuous outline.
func contour(a:Vector2,b:Vector2,rows:Array,color:Color,line:Color=INK,w:float=.86):
	var dir:=(b-a).normalized()
	var tangent:=Vector2(dir.y,-dir.x)
	var left:=PackedVector2Array()
	var right:=PackedVector2Array()
	for row in rows:
		var pt:=a.lerp(b,row[0])
		left.append(pt+tangent*row[1])
		right.append(pt+tangent*row[2])
	var l:=smooth_line(left,false,3)
	var r:=smooth_line(right,false,3)
	var ps:=PackedVector2Array()
	# Only the two matching socks use this profile and pigment.
	var count:=l.size()
	if sock_shading.size()!=count*3:
		sock_shading.clear()
		for j in count:
			sock_shading.append(color.darkened(.042))
			sock_shading.append(color.lightened(.04))
			sock_shading.append(color)
	for i in count:
		ps.append(l[i])
		ps.append(l[i].lerp(r[i],.43))
		ps.append(r[i])
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),triangles(count),ps,sock_shading)
	if w>0:
		draw_polyline(l,line,w,false)
		draw_polyline(r,line,w,false)

func build_portrait():
	# Uniform UVs are kept in model space. Only the fringe, outer bob, eye
	# line and tuft have nonzero secondary-motion weights. Never stretch the nose.
	var cols:=34
	var rows:=33
	for j in range(rows+1):
		for i in range(cols+1):
			var x:=282.0+float(i)*13.0
			var bottom:=393.0 if x<459 or x>551 else 379.0
			var y:=lerpf(6,bottom,float(j)/rows)
			var p:=v(x,y)
			face_points.append((p-v(513,384))*v(.218,.209))
			face_uvs.append(p/OPEN.get_size())
			var edge:=maxf(1.0-smoothstep(340,485,x),smoothstep(625,709,x))
			var tuft:=(1.0-smoothstep(14,76,y))*smoothstep(430,474,x)*(1.0-smoothstep(541,574,x))
			# Lift the inside ends of the painted brows, following the
			# wounded cels. Fade the shift out before the moving eyelids.
			var brow:=smoothstep(156,193,y)*(1.0-smoothstep(218,253,y))
			if x<559:
				brow*=smoothstep(442,472,x)*(1.-smoothstep(522,551,x))*(12.5-21.*smoothstep(475,534,x))
			else:
				brow*=smoothstep(579,599,x)*(1.-smoothstep(632,658,x))*(-9.+21.*smoothstep(594,634,x))
			face_weights.append(Vector3(edge*pow(y/391,2.2),tuft,brow*.209))
			if edge!=0 or tuft!=0 or brow!=0:moving_hair.append(j*(cols+1)+i)
	face_indices=triangles(rows+1,cols+1)
	face_vertices=face_points.duplicate()

func leg(side:String):
	var hip:Vector2=d["hip"+side]
	var knee:Vector2=d["knee"+side]
	var ankle:Vector2=d["ankle"+side]
	var toe:Vector2=d["toe"+side]
	var pitch:float=(toe-ankle).angle()-v(20,18).angle()
	var col:=FLESH if side=="N" else Color("fddeda")
	var dir:=(knee-hip).normalized()
	var shin:=(ankle-knee).normalized()
	var joint:=(dir+shin).normalized()
	var n:=Vector2(joint.y,-joint.x)
	var above:=Vector2(dir.y,-dir.x)
	var below:=Vector2(shin.y,-shin.x)
	var inside:=maxf(.13,absf(joint.dot(dir)))
	var left:=-n*minf(15.5,7.45/inside)
	var right:=n*7.55
	var top:=hip+dir*4.6
	# Share both edges at the knee, with the shin continuing the patella arc.
	var sock:=knee.lerp(ankle,.47)
	var a:=[top-above*10.8,hip.lerp(knee,.45)-above*11.4,knee-dir*minf(18,11/inside)-above*8.3,knee+left,knee+shin*minf(20,15/inside)-below*8.4,sock-below*7.45]
	var b:=[top+above*10.8,hip.lerp(knee,.48)+above*10.9,knee-dir*9+above*8.3,knee+right,knee+shin*13+below*7.95,sock+below*7.42]
	if dir.dot(shin)<-.21:
		a[2]=a[2].lerp(knee+left,.55)
		a[4]=a[4].lerp(knee+left,.55)
	var path:=smooth_line(a,false)
	var outside:=smooth_line(b,false)
	var rev:=outside.duplicate()
	rev.reverse()
	var patch:=path.duplicate()
	patch.append_array(rev)
	flat(patch,col)
	draw_polyline(path,INK,.9,false)
	draw_polyline(outside,INK,.9,false)
	var strip:=PackedVector2Array()
	for j in 13:
		strip.append(path[j].lerp(outside[j],.024))
		strip.append(path[j].lerp(outside[j],.96))
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),triangles(13,2),strip,knee_shading)
	for j in range(6):
		disk(knee+n*1.2+joint*.44,5.9-j*.73,Color("ff5d6506"))
	contour(sock,ankle,[[0,-7.3,7],[.39,-6.7,6.8],[.79,-5.65,5.72],[1.08,-5.85,5.8]],Color("fff7fc"))
	shape([sock-below*7.3,sock+below*7,sock+shin*1.8],Color("ffe7ed"),INK,0,false)
	ink([sock-below*7.05,sock+shin*1.75,sock+below*6.75],Color("f95383"),.95)
	draw_set_transform(ankle,pitch)
	# The two original shoes are asymmetrical. Bind at each shoe's own opening.
	if side=="N":
		draw_texture_rect_region(SHOE,Rect2(-12.7,-5.0,33.9,24.2),Rect2(18,445,58,50))
	else:
		draw_texture_rect_region(SHOE,Rect2(-12,-4.6,38.5,24.6),Rect2(99,445,67,48))
	draw_set_transform(Vector2.ZERO)

func belt_angle()->float:
	return rig.bend*.26

func skirt():
	var hip:Vector2=d.hips
	var left:Vector2=d.skirtL
	var right:Vector2=d.skirtR
	var waist:=Transform2D(belt_angle(),hip)
	var drift:=rig.wind*.045
	var seams:=[-1.0,-.72,-.31,.146,.56,.868,1.0]
	var top:=PackedVector2Array()
	var hem:=PackedVector2Array()
	for i in seams.size():
		var x:float=seams[i]
		var item:Vector2=left.lerp(right,(x+1)*.5)
		var arc:=(5.7+absf(rig.wind)*.147)*(1-x*x)
		top.append(waist*v(16.*x,.45+.55*x*x))
		hem.append(item+v(0,arc+sin(i*2.76+drift)*(.78+absf(rig.wind)*.024)))
	shape([hem[0]+v(1,-2),hem[1]+v(0,1.8),hem[2]+v(0,1.7),hem[3]+v(0,2),hem[4]+v(0,2),hem[5]+v(0,.4),hem[6]+v(-.2,-2),waist*v(14,1),waist*v(-14,1)],Color("1f233a"),NAVY,.86,false)
	for i in range(seams.size()-1):
		var p:Vector2=top[i]
		var q:Vector2=top[i+1]
		var a:Vector2=hem[i]
		var b:Vector2=hem[i+1]
		var l:=p.lerp(a,.52)+v(seams[i]*(1.9+absf(drift)*2.2)+drift,-.8)
		var r:=q.lerp(b,.52)+v(seams[i+1]*(1.9+absf(drift)*2.2)+drift,-.8)
		var e:=a.lerp(b,.5)+v(0,.69+sin(i+drift)*.32)
		var ps:=PackedVector2Array([p,q,r,b,e,a,l])
		draw_polygon(ps,pleats[i])
		flat([p.lerp(q,.13),p.lerp(q,.41),e,a.lerp(e,.6),l.lerp(r,.16)],Color("c5c6fc07"))
		ink([p,l,a],NAVY,.92 if i==0 else .72)
		ink([a,e,b],NAVY,.88)
		if i>0: flat([p+v(.18,0),l,a,a+v(1.9,-.5),l+v(.58,0)],Color("1316305f"))
		if i==5: ink([q,r,b],NAVY,.98)
	draw_set_transform(hip,belt_angle())
	stamp(&"belt",belt)
	draw_set_transform(Vector2.ZERO)

func shirt():
	var waist:Vector2=d.hips
	var neck:Vector2=d.neck
	var stretch:=neck.distance_to(waist)/48.0
	var chest:=Transform2D(rig.bend,v(1.08-rig.narrow*.45,stretch),0.,waist)
	draw_set_transform_matrix(chest)
	blouse(chest.affine_inverse()*Transform2D(belt_angle(),waist))
	stamp(&"neckline",neckline)
	var tie:Vector2=(d.tie-neck).rotated(-rig.bend)+v(0,-48)
	var pin:=v(4,-37)
	for side in [-1,1]:
		var to:=tie+v(4.7*side,0)
		var base:=pin+v(1.35*side,0)
		var skew:=(to-base).normalized().rotated(-PI2)
		var mid:=base.lerp(to,.52)
		var normal:=Vector2.DOWN.rotated((to-base).angle()-PI2)
		var end:=to+normal*.72
		shape([base-skew*1.15,mid-skew*2.7,to-skew*3.3-normal*3.4,end,to+skew*3.3-normal*3.4,mid+skew*2.75,base+skew*1.3],TIE if side==1 else BLUE,NAVY,.74,false)
	stamp(&"collar",collar)
	disk(pin,2.95,NAVY)
	disk(pin,2.18,Color("eae4f5"))
	disk(pin+v(-.4,-.5),1.29,Color.WHITE)
	draw_set_transform(Vector2.ZERO)

func belt():
	shape([v(-16.4,3),v(-16.3,-1.3),v(-14.9,-3.1),v(-1,-4.1),v(14.5,-3.3),v(16.4,-.8),v(16.4,3.5),v(2,2)],Color("242b49"),NAVY,.84)
	ink([v(-14.2,-1.4),v(-6.1,-2),v(10,-2)],Color("41486b"),.6)

# Vertices at the hem share the belt's transform. Fade the influence
# over the lower ribs so both the outline and the folds stretch together.
func tuck(panel:PackedVector2Array,seam:Transform2D)->PackedVector2Array:
	for i in panel.size():
		var pt:=panel[i]
		if pt.y> -32.:
			var weight:=clampf((pt.y+32.)/28.,0.,1.)
			panel[i]=pt.lerp(seam*pt,weight)
	return panel

func blouse(seam:Transform2D):
	shape(tuck([v(-15.7,.8),v(-18,-4),v(-16.8,-9),v(-20,-24),v(-20.4,-38),v(-17.1,-43),v(-7,-46.5),v(2,-47.5),v(15,-44),v(18,-40),v(20,-23),v(17.8,-8.2),v(18.5,-3.4),v(15.7,.8),v(1,.25)],seam),Color("fcf6fa"),INK,.96)
	flat(tuck([v(-19.2,-34),v(-14,-21),v(-12,-26),v(-14.2,-15),v(-10,-17),v(-14.8,-8),v(-17,-5),v(-16.2,-10)],seam),FOLD)
	flat(tuck([v(-17,-3),v(-9,-6),v(-1,-4),v(13,-3.5),v(17.5,-7),v(16,-2.3),v(-2,-2),v(-15,-1.5)],seam),FOLD)
	flat(tuck([v(19,-30),v(17,-8),v(15,-9),v(16,-27),v(14,-30)],seam),Color("e6dfeb"))
	ink(tuck([v(-15,-5.3),v(-10,-9.4),v(-7.8,-14.1)],seam),Color("d6cddf"),.64)
	ink(tuck([v(12,-5.4),v(15,-12),v(14.2,-18)],seam),Color("dfd7e6"),.54)

func neckline():
	# Neck and the shadow of the jaw.
	shape([v(-5.1,-62),v(5.6,-61),v(5.3,-51),v(7.9,-45),v(5.6,-38),v(-6,-45),v(-4.9,-50)],FLESH,INK,.9)
	flat([v(-4.7,-58),v(5.2,-57),v(5,-49),v(6.6,-46),v(1,-45),v(-5.1,-49)],SHADE)

func collar():
	shape([v(-7,-48),v(-12,-45),v(-7,-39),v(-2,-35.5),v(4,-39),v(-4,-45)],PAPER,INK,.77)
	shape([v(6,-48),v(10,-45),v(11.9,-39),v(10.2,-36.5),v(5,-39.2),v(7,-43)],PAPER,INK,.77)
