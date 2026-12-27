extends "res://Pippi/scenes/creature_visuals/performer/hands.gd"
const Features=preload("res://Pippi/scenes/creature_visuals/performer/portrait_parts.gd")
const FaceScore=preload("res://Pippi/scenes/creature_visuals/performer/expression_score.gd")
const SCALE:=Vector2(.218,.209)
const ORIGIN:=Vector2(513,384)
const LASH:=Color("100d15")
const LIP:=Color("bb4166")
const COLUMNS:=40
var mood:=FaceScore.new()
var hair_mesh:ArrayMesh
var face_frame:=0.0
var laughing:=0.0
var focus:=0.0
var grit:=0.0
var flush:=0.0
var bandage:=0.0
var strain:=0.0
var squint:=0.0
static var iris_small:ImageTexture
var iris_indices:=PackedInt32Array()
var eye_uv:=PackedVector2Array()
var eye_vertices:=PackedVector2Array()
var eye_colors:=PackedColorArray()
var lashes:=PackedVector2Array()
var strand_uv:=PackedVector2Array()
var strand_points:=PackedVector2Array()
var lifted_strands:=PackedVector2Array()
var strand_indices:=PackedInt32Array()

const Attention=preload("res://Pippi/scenes/creature_visuals/performer/attention.gd")
var look:=Attention.new()
static var pigment:ImageTexture
static var light_map:ImageTexture
var light_uv:=PackedVector2Array()
var light_color:=PackedColorArray([Color.WHITE])
# Normalized samples of the two eyelid outlines. Keep double precision
# just as in the analytic curve; the iris still tracks the gaze every frame.
class Lid:
	var shut:=PackedFloat64Array()
	var base:=PackedFloat64Array()
	var bottom:=PackedFloat64Array()
	func _init(near:bool):
		var outer_y:=279.4 if near else 264.2
		var inner_y:=262.0 if near else 264.0
		var neutral_slope:=2.7 if near else 1.3
		var closed_y:=290.7 if near else 287.8
		var base_low:=280.0 if near else 268.0
		var low:=26.5 if near else 30.0
		for i in range(COLUMNS+1):
			var u:=float(i)/COLUMNS
			var arc:=maxf(0,4.0*u*(1.0-u))
			shut.append(closed_y-neutral_slope*u+arc*4.35)
			base.append(lerpf(outer_y,inner_y,u))
			bottom.append(base_low+low*pow(arc,.44)+(inner_y-base_low)*pow(u,20.0)+(outer_y-base_low)*pow(1-u,15.0))

static var near_lid:=Lid.new(true)
static var far_lid:=Lid.new(false)
static var raise:=PackedFloat64Array()
static var margin:=PackedFloat64Array()
static var thickness:=PackedFloat64Array()
func iris_center(near:bool)->Vector2:
	var pivot:=v(518.4,276.2) if near else v(618.1,270.7)
	return pivot+look.offset*v(1.0 if near else .575,.96 if near else .9)

func iris_radii(near:bool)->Vector2:
	var side:=smoothstep(-7.0,6.4,look.offset.x)
	var size:=1.0+.028*look.near_focus
	return v(21.45 if near else 12.95,28.6 if near else 27.1)*v(1.0-.071*side,1.0)*size
func build_portrait():
	super.build_portrait()
	Features.prepare(BLINK,OPEN)
	for i in face_uvs.size():
		var p:=face_uvs[i]*OPEN.get_size()
		face_uvs[i]=(p-Vector2(Features.WINDOW.position))/Vector2(Features.WINDOW.size)
	iris_indices=triangles(COLUMNS+1)
	eye_vertices.resize((COLUMNS+1)*3)
	eye_uv.resize(eye_vertices.size())
	if raise.is_empty():
		for i in range(COLUMNS+1):
			var u:=float(i)/COLUMNS
			var arc:=maxf(0,4.0*u*(1.0-u))
			raise.append(pow(arc,.69))
			margin.append(pow(arc,.55)*8.5)
			thickness.append((2.6+9.3*pow(1.0-u,.42))*(1.0-.88*smoothstep(.80,1.0,u)))
	for i in range(COLUMNS+1):
		eye_colors.append(Color("d2ccdc"))
		eye_colors.append(Color("f5f2fa"))
		eye_colors.append(Color("ffefee"))
	lashes.resize(COLUMNS+1)
	# Restore the two locks drawn in front of the eye line after the lids.
	for points in [[v(478,229),v(487.2,229),v(489.6,241),v(495.6,257.2),v(484.2,245.6)],
			[v(617,232.7),v(623.3,232.7),v(623.8,235.1),v(618.7,250.1),v(618.4,239.8)]]:
		var poly:=PackedVector2Array(points)
		var first:=strand_points.size()
		for j in Geometry2D.triangulate_polygon(poly):strand_indices.append(first+j)
		for pt in poly:
			strand_points.append(pt)
			lifted_strands.append(pt)
			strand_uv.append(pt/BLINK.get_size())

	light_uv.resize(eye_vertices.size())
	if pigment!=null:return
	# Keep the source iris and its large white oval. Give the upper half a
	# little depth and place secondary reflections on a separate UV layer.
	var source:=Features.iris.get_image()
	var size:=source.get_width()
	var spec:=Image.create(size,size,false,Image.FORMAT_RGBA8)
	spec.fill(Color.TRANSPARENT)
	for y in size:
		for x in size:
			var p:=(Vector2(x+.5,y+.5)/size*2.0-Vector2.ONE)*1.12
			if p.length()>=.99:continue
			var col:=source.get_pixel(x,y)
			var paint:=1.0-smoothstep(.65,.94,col.r)
			var contrast:=smoothstep(.0,.65,p.y)
			var pupil:=1.0-smoothstep(.38,.51,((p-v(.0,-.19))*v(1.13,.86)).length())
			col=col.lerp(Color("152136"),paint*(.2+.57*pupil)*(1.0-contrast))
			col=col.lerp(Color("acf15d"),.22*paint*contrast)
			source.set_pixel(x,y,col)
			# Small cool catchlight and the reflected warm rim stay inside
			# the iris even at the extremes of gaze and head rotation.
			var dist:=((p-v(-.44,-.39))*v(1.0,1.19)).length()
			var white:=1.0-smoothstep(.125,.21,dist)
			var halo:=.27*(1.0-smoothstep(.13,.30,dist))
			var crescent:=absf(p.y-.687+.34*p.x*p.x-.08*p.x)
			var rim:=(1.0-smoothstep(.025,.10,crescent))*(1.0-smoothstep(.14,.43,absf(p.x+.16)))
			var point:=1.0-smoothstep(.043,.11,(p-v(.41,.40)).length())
			var shine:=Color("e0ffff") if p.y<.0 else Color("fffda7")
			shine.a=clampf(white+halo+.64*rim+point,0,1)
			spec.set_pixel(x,y,shine)
	# Keep a prefiltered small eye. Full mip chains mix white sclera into
	# the iris on the narrow eye at the normal battle scale.
	var tiny:=source.duplicate() as Image
	tiny.clear_mipmaps()
	tiny.resize(16,16,Image.INTERPOLATE_LANCZOS)
	iris_small=ImageTexture.create_from_image(tiny)
	source.generate_mipmaps()
	spec.generate_mipmaps()
	pigment=ImageTexture.create_from_image(source)
	light_map=ImageTexture.create_from_image(spec)

func portrait():
	var neck:Vector2=d.neck
	draw_set_transform(neck,rig.face_angle)
	var sway:=rig.wind*.68+rig.breath*.34
	var tuft:=rig.wind*.22+rig.breath*.64
	for i in moving_hair:
		var w:=face_weights[i]
		face_vertices[i]=face_points[i]+v(sway*w.x+tuft*w.y,-absf(sway)*.42*w.x+tuft*.16*w.y+strain*w.z)
	if hair_mesh==null:
		var data:=[]
		data.resize(Mesh.ARRAY_MAX)
		data[Mesh.ARRAY_VERTEX]=face_vertices
		data[Mesh.ARRAY_TEX_UV]=face_uvs
		data[Mesh.ARRAY_INDEX]=face_indices
		hair_mesh=ArrayMesh.new()
		hair_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,data,[],{},Mesh.ARRAY_FLAG_USE_DYNAMIC_UPDATE)
		hair_mesh.custom_aabb=AABB(Vector3(-128,-128,-1),Vector3(256,256,2))
	else:
		hair_mesh.surface_update_vertex_region(0,0,face_vertices.to_byte_array())
	draw_mesh(hair_mesh,Features.skin)
	draw_set_transform(neck-(ORIGIN*SCALE).rotated(rig.face_angle),rig.face_angle,SCALE)
	eye(true)
	eye(false)
	# Keep the short foreground locks joined to the rising eyebrows.
	for i in strand_points.size():
		var pt:=strand_points[i]
		lifted_strands[i]=pt+v(0.,strain*(1.-smoothstep(218,253,pt.y))*(12. if pt.x<550 else 5.))
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),strand_indices,lifted_strands,face_tint,strand_uv,PackedInt32Array(),PackedFloat32Array(),BLINK.get_rid())
	mouth()
	if bandage>.001:cheek_patch()
	draw_set_transform(Vector2.ZERO)

# The old six-frame wounded idle had a small plaster below the near
# cheekbone. Anchor it to the face, including through card poses.
func cheek_patch():
	var at:=v(526,333)
	var axis:=v(.89,-.456)
	var a:=at-axis*10.
	var b:=at+axis*10.
	for layer in [[8.6,Color("ad6f52")],[7.,Color("e6ae83")]]:
		var r:float=layer[0]
		var tint:=Color(layer[1],bandage)
		draw_line(a,b,tint,r*2.,true)
		disk(a,r,tint)
		disk(b,r,tint)
	draw_line(at-axis*5.4,at+axis*5.4,Color("ffe0bd",bandage),10.,true)
	disk(a-axis*2.4,1.3,Color("c18360",bandage))
	disk(b+axis*2.4,1.3,Color("c18360",bandage))

func eye(near:bool):
	var openness:=look.lids*(1.0-squint if not near else 1.0-.23*squint)
	if strain>0.:openness*=lerpf(1.,smoothstep(.18,.48,openness),smoothstep(.0,.75,strain))
	var aperture:=minf(openness,1.0)
	var down:=1.0-aperture
	var sign_x:=1.0 if near else -1.0
	var outer:=lerpf(469.5,473.4,aperture) if near else lerpf(633,634,aperture)
	var span:=lerpf(71.8,68.5,aperture) if near else 39.4
	var center:=iris_center(near)
	var radii:=iris_radii(near)
	var shade_shift:=look.offset.y*.24
	var lid:=near_lid if near else far_lid
	var high:=(22.4 if near else 22.5)+look.attention*1.32+(openness-1.0)*12.0
	var lower_shift:=1.0-pow(down,2.4)
	var span_uv:=radii*2.24
	var light_shift:=Vector2(-look.offset.x*.011,-look.offset.y*.009)
	var light_pos:=light_shift*.44643
	var light_axes:=Transform2D(rig.face_angle*.78,Vector2.ZERO)
	var lip:=PackedVector2Array()
	var eyelid:=PackedVector2Array()
	var fold:=PackedVector2Array()
	for i in range(COLUMNS+1):
		var u:=float(i)/COLUMNS
		var arc:=maxf(0,4.0*u*(1.0-u))
		var x:=outer+sign_x*u*span
		var shut:=lid.shut[i]-laughing*(11.4+16.4*arc)
		if not near:shut-=squint*(7.3+10.4*arc)
		var upper:=lerpf(shut,lid.base[i]+shade_shift*arc-high*raise[i],aperture)
		upper+=focus*aperture*((u-.38)*22.0+3.1*arc)
		var lower:=maxf(upper,lerpf(shut,lid.bottom[i]+shade_shift*arc*.35,lower_shift))
		lower=maxf(upper,lower-strain*aperture*arc*(8.2 if near else 5.7))
		var middle:=minf(lower,upper+margin[i])
		var point:=v(x,upper)
		lashes[i]=point
		var thick:=thickness[i]*(1.0+down*.08)+laughing*4.2*arc
		var lash_base:=point+v(0,thick*down*.52)
		var lash_top:=lash_base+v(-sign_x*thick*.39*(1.0-u),-thick)
		lip.append(lash_base)
		eyelid.append(lash_top)
		if i>4 and i<37:fold.append(lash_top-v(0,4.4+arc*1.4))
		var off:=3*i
		eye_vertices[off]=point
		eye_vertices[off+1]=v(x,middle)
		eye_vertices[off+2]=v(x,lower)
		for j in 3:
			var uv:=(eye_vertices[off+j]-center)/span_uv
			eye_uv[off+j]=uv+Vector2(.5,.5)
			light_uv[off+j]=light_axes*(uv-light_pos)+Vector2(.5,.5)
	if aperture>.015:
		var size_on_screen:=get_global_transform_with_canvas().x.length()
		var iris:=iris_small if size_on_screen<1.64 else pigment
		RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),iris_indices,eye_vertices,eye_colors,eye_uv,PackedInt32Array(),PackedFloat32Array(),iris.get_rid())
		light_color[0]=Color(1,1,1,(.53+.47*look.highlight)*smoothstep(.1,.75,aperture))
		RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),iris_indices,eye_vertices,light_color,light_uv,PackedInt32Array(),PackedFloat32Array(),light_map.get_rid())
	var corner:=lashes[0]
	var start:=eyelid[0]
	eyelid.reverse()
	lip.append_array(eyelid)
	flat(lip,LASH)
	# Taper the two little points at the outer corner.
	var sx:=sign_x
	var wing:=15.4 if near else 10.2
	var wing_y:=lerpf(-9.0,-4.8 if near else -10.2,aperture)
	var side:=corner+v(-sx*wing,wing_y)
	if near:
		shape([start,side,corner+v(1.8,2.3),corner+v(8.4,lerpf(4.6,13.4,aperture)),corner+v(3.7,-1.4),lashes[5]-v(0,6.5)],LASH,INK,0)
	else:
		# On the narrow eye the corner is nearly vertical. Two triangles
		# keep the taper attached even halfway through a blink.
		flat([start+v(-2,2),side,corner-v(1,0)],LASH)
		flat([start+v(-2,1),corner+v(-1.1,5.8*aperture+1),lashes[4]-v(0,3)],LASH)
	var barb:=lashes[8]
	flat([barb-v(1.9*sx,4.8),barb-v(7.6*sx,14.4),barb+v(sx*5.7,-6.1)],LASH)
	draw_polyline(fold,Color("c4667d",.61),1.26,false)
	if near and strain>.001:
		# A small pool at the lower lid. Never scroll a tear down the face.
		var q:=eye_vertices[3*13+2]+v(0,8.*(1.-smoothstep(0.,.50,aperture))-.3)
		var light:=strain*(.78+.22*aperture)
		shape([q+v(-12,-1),q+v(-7,-6),q+v(4,-5),q+v(17,0),q+v(8,4),q+v(-5,6)],Color("daf6ff",.82*light),Color("79a2ba",.84*light),1.35)
		draw_line(q-v(4,2),q+v(2,-2.6),Color(1,1,1,light),3.,true)
		disk(q+v(10,1),1.9,Color(1,1,1,.93*light))

func lip_contours(top:PackedVector2Array,lower:PackedVector2Array)->float:
	var half_width:=16.0*mood.width
	# Hold the upper lip below the nose. The old mouth opened equally
	# upward and downward, then tilted farther upward for a frown.
	var depth:=minf(28.0*mood.jaw,21.5)
	var curve:=5.15*mood.smile-minf(depth*.20,3.0)
	var baseline:=329.8-mood.breath*1.1+maxf(0,-2.0-curve)
	for i in 25:
		var s:=(i-12.0)/12.0
		var arc:=maxf(0,1.0-s*s)
		var x:=574+s*half_width
		var y:=baseline-.58*s+arc*curve+strain*1.72*sin(PI*s)
		top.append(v(x,y))
		lower.append(v(x,y+depth*pow(arc,.73)))
	return depth

func mouth():
	if flush>.01:
		for cheek in [v(487,309),v(620,303)]:
			for i in 3:
				var q:Vector2=cheek+v(i*6.2,-i*.7)
				draw_line(q,q+v(-3,7.5),Color("e64d73",.66*flush),2.7,true)
	var top:=PackedVector2Array()
	var lower:=PackedVector2Array()
	var depth:=lip_contours(top,lower)
	if depth>.12:
		lower.reverse()
		var ribbon:=top.duplicate()
		ribbon.append_array(lower)
		flat(ribbon,Color("ae435f").lerp(Color("f58398"),laughing).lerp(Color("fff8f5"),strain))
		if grit>.05 and depth>3:
			for i in range(2,22):
				var lip0:Vector2=top[i]
				var lip1:Vector2=top[i+1]
				var bite:=minf(depth*.54,6.8)*grit
				flat([lip0,lip1,lip1+v(0,bite),lip0+v(0,bite)],Color("fff8f2"))
		if laughing>.1:
			for cheek in [v(495,308),v(619,302)]:
				for i in 3:
					var p:Vector2=cheek+v(i*5.4,-i*1.3)
					draw_line(p,p+v(-3,7),Color("ea8b9c",.8*laughing),1.6,true)
		draw_polyline(lower,Color(LIP,smoothstep(.12,1.5,depth)),1.5)
	# Keep the small break in the centre of the painted smile.
	var thickness_bias:=1.81*absf(focus)*(1.-strain)
	draw_polyline(top.slice(0,14),LIP,1.92+thickness_bias)
	draw_polyline(top.slice(17),LIP,1.82+thickness_bias)
	draw_polyline(top.slice(13,18),Color(LIP,.18+.82*smoothstep(0.0,2.0,depth)),1.73)
	disk(top[0],1.05,LIP)
	disk(top[-1],1.02,LIP)
