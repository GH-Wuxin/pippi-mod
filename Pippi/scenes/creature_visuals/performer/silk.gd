extends RefCounted
# Soft radial profiles for projected hit objects and specular highlights.
# Build the five small meshes once. Per frame, only move the contact and tint.
static var shapes:Array[ArrayMesh]=[]
const SOFT=0
const SURFACE=1
const GLASS=2
const RIM=3
const DISC=4
const SKIN=[Color("ff81b8"),Color("ace7ff")]

static func radial(profile:Array)->ArrayMesh:
	var p:=PackedVector2Array()
	var paint:=PackedColorArray()
	var idx:=PackedInt32Array()
	const SIDES=72
	for v in profile.size():
		var stop:Vector2=profile[v]
		for i in SIDES:
			p.append(Vector2.from_angle(i*TAU/SIDES)*stop.x)
			paint.append(Color(1,1,1,stop.y))
			if v==0:continue
			var a:=(v-1)*SIDES+i
			var b:=(v-1)*SIDES+(i+1)%SIDES
			idx.append_array([a,b,a+SIDES,b,a+SIDES,b+SIDES])
	var data:=[]
	data.resize(Mesh.ARRAY_MAX)
	data[Mesh.ARRAY_VERTEX]=p
	data[Mesh.ARRAY_COLOR]=paint
	data[Mesh.ARRAY_INDEX]=idx
	var m:=ArrayMesh.new()
	m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,data)
	return m

static func prepare():
	if not shapes.is_empty():return
	shapes.append(radial([Vector2(0,1),Vector2(.13,.94),Vector2(.32,.63),Vector2(.53,.26),Vector2(.78,.05),Vector2(1,0)]))
	shapes.append(radial([Vector2(0,.08),Vector2(.63,.13),Vector2(.83,.27),Vector2(.963,.59),Vector2(1,.95),Vector2(1.07,.19),Vector2(1.25,0)]))
	shapes.append(radial([Vector2(0,.96),Vector2(.65,.84),Vector2(.87,.78),Vector2(.955,.98),Vector2(1.03,0)]))
	shapes.append(radial([Vector2(.928,0),Vector2(.97,1),Vector2(1,.97),Vector2(1.036,0)]))
	shapes.append(radial([Vector2(0,1),Vector2(.96,1),Vector2(1.032,0)]))

static func wash(a,kind:int,at:Vector2,w:float,h:float,rot:float,tint:Color,opacity:float):
	if opacity<=.002 or w<.08 or h<.08:return
	if shapes.is_empty():prepare()
	var x:=Vector2.from_angle(rot)
	a.draw_mesh(shapes[kind],null,Transform2D(x*w,x.orthogonal()*-h,at),Color(tint,clampf(opacity,0,1)))

# Anisotropic soft strokes taper at both ends, including their highlights.
static func streak(a,from:Vector2,to:Vector2,width:float,tint:Color,alpha:float):
	var span:=to-from
	var at:=(from+to)*.5
	var radius:=span.length()*.64
	wash(a,SOFT,at,radius,width*2.65,span.angle(),tint,.42*alpha)
	wash(a,SOFT,at,radius,width,span.angle(),tint.lightened(.68),alpha)

static func glimmer(a,at:Vector2,hue:Color,scale0:float,amount:float,rot:=.0):
	wash(a,SOFT,at,25*scale0,23*scale0,rot,hue,amount*.73)
	wash(a,SOFT,at,30*scale0,3.8*scale0,rot,Color.WHITE,amount)
	wash(a,SOFT,at,3.9*scale0,19*scale0,rot,Color.WHITE,amount)
	wash(a,SOFT,at,6*scale0,6*scale0,rot,Color.WHITE,amount)

# Luminous broad edge, with a much narrower, broken white reflection.
static func sheen(a,p:Vector2,sz:Vector2,tilt:float,from:float,to:float,hue:Color,weight:float,w:float):
	if weight<.008:return
	var points:=PackedVector2Array()
	var tint:=PackedColorArray()
	var idx:=PackedInt32Array()
	for i in 29:
		var q:=float(i)/28
		var dir:=Vector2.from_angle(lerpf(from,to,q))
		var axis:=(dir/sz).normalized().rotated(tilt)
		var pos:=p+(sz*dir).rotated(tilt)
		var y:=sin(PI*q)
		var size:=w*(.14+.86*y)
		for k in 5:
			var x:=k-2
			points.append(pos+axis*size*(x*.42 if absi(x)<2 else x*1.54))
			var level:=1.0 if x==0 else (.47 if absi(x)==1 else .0)
			tint.append(Color(hue.lightened(.86 if x==0 else .0),level*y*weight))
			if i>0 and k>0:
				var j:=i*5+k
				idx.append_array([j-6,j-5,j-1,j-5,j-1,j])
	RenderingServer.canvas_item_add_triangle_array(a.get_canvas_item(),idx,points,tint)

# A circular hit object with a soft inner tint, white rim and moving approach ring.
static func note(a,p:Vector2,r:float,hue:Color,index:int,alpha:float,approach:=0.0):
	if r<1.1 or alpha<.008:return
	wash(a,SOFT,p,1.56*r,1.56*r,0,hue,.54*alpha)
	wash(a,DISC,p,r*1.05,r*1.05,0,Color("231a38"),.42*alpha)
	wash(a,GLASS,p,r,r,0,hue,.91*alpha)
	wash(a,SOFT,p+Vector2(-.22,-.38)*r,r*.81,r*.52,-.3,Color.WHITE,.33*alpha)
	wash(a,RIM,p,r,r,0,Color.WHITE,alpha)
	wash(a,RIM,p,r*.924,r*.924,0,Color.WHITE,alpha*.76)
	if approach>.015:
		var s:=(1+approach*1.24)*r
		wash(a,RIM,p,s,s,0,hue.lightened(.25),alpha*.87)
	if index<1 or r<6:return
	var font:=ThemeDB.fallback_font
	var txt:=str(index)
	var size:=font.get_string_size(txt,HORIZONTAL_ALIGNMENT_LEFT,-1,46)
	var zoom:=Vector2.ONE*.028*r
	if a.get_global_transform_with_canvas().determinant()<0:zoom.x*=-1
	a.draw_set_transform(p,0,zoom)
	var orig:=Vector2(-size.x*.5,(font.get_ascent(46)-font.get_descent(46))*.5)
	a.draw_string(font,orig+Vector2(.3,1.7),txt,HORIZONTAL_ALIGNMENT_LEFT,-1,46,Color("221837",alpha*.64))
	a.draw_string(font,orig,txt,HORIZONTAL_ALIGNMENT_LEFT,-1,46,Color(Color.WHITE,alpha))
	a.draw_set_transform(Vector2.ZERO)
