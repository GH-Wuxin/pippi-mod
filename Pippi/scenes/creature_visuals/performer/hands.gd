extends "res://Pippi/scenes/creature_visuals/performer/paper.gd"
const BLUSH=Color("ffa3aa")
const SKIN_LINE=Color("44313e")
const CREASE=Color("a55c66")
const SKIN_LIGHT=Color("fff1e8")
const HELD=Color("ffe5df")
const FAR=Color("ffdfdc")
const PROFILES={
	# Spread of the knuckles, arc of the fingers, visible return of the tips.
	"relaxed":[1.00,.80,.65], "front":[1.05,1.04,1.0],
	"side":[.94,.46,.42], "raised":[1.05,.88,.84],
	"swept":[.98,1.03,.90], "vertical":[1.04,.61,.32],
	"roll":[1.0,.56,.25], "brace":[1.02,.91,.7]
}
var show_trail:=false
var trail_color:=Color("ff72ab")
var tip_history:=PackedVector2Array()
# A shaded taper with caps. Per pass the limb, wrist and hand form a single
# silhouette. No ellipse or separator line is drawn on top of a joint.
# Only palette colours and the fixed arm/finger shade presets are used
# here. Their gradients, like the strip indices, are identical across poses.
static var gradients:Dictionary[Vector2i,PackedColorArray]={}

func tube(points:PackedVector2Array,radii:PackedFloat32Array,fill:Color,ex:float,shade:float=0):
	var verts:=PackedVector2Array()
	var count:=points.size()
	var key:=Vector2i(fill.to_rgba32(),count*1024+roundi(shade*1000))
	if not gradients.has(key):
		var stops:=PackedColorArray()
		var dark:=fill.lerp(Color("f2899e"),shade*.74)
		var warm:=fill.lerp(Color("ea99a7"),shade)
		for j in count:
			stops.append(dark)
			stops.append(fill)
			stops.append(warm)
		gradients[key]=stops
	for i in count:
		var u:=points[mini(points.size()-1,i+1)]-points[maxi(0,i-1)]
		var n:=u.normalized().rotated(PI2)
		var radius:=radii[i]+ex
		verts.append(points[i]-n*radius)
		verts.append(points[i]-n*radius*.06)
		verts.append(points[i]+n*radius)
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),triangles(count),verts,gradients[key])
	for i in [0,points.size()-1]:
		disk(points[i],radii[i]+ex,fill)

func upper(side:String,amount:float,paint:Color):
	var a:Vector2=d["shoulder"+side]
	var b:Vector2=d["elbow"+side]
	var n:=(b-a).normalized().rotated(PI2)
	tube([a.lerp(b,.18),a.lerp(b,.51)+n*.45,a.lerp(b,.79)+n*.18,b],
		[6.55,6.1,5.26,4.79],paint,amount,.0 if amount>0 else .12)

func fore(side:String,amount:float,paint:Color):
	var e:Vector2=d["elbow"+side]
	var w:Vector2=d["wrist"+side]
	var h:Vector2=d["hand"+side]
	var n:=(w-e).normalized().rotated(PI2)
	var wrist_pad:=3.72
	var belly:=.36 if side=="N" else -.34
	tube([e,e.lerp(w,.24)+n*belly,e.lerp(w,.52)+n*(belly*.72),e.lerp(w,.83),w,w.lerp(h,.46),h],
		[4.78,5.25,4.76,3.82,wrist_pad,4.15,4.82 if side=="N" or not rig.is_open else 4.35],
		paint,amount,.0 if amount>0 else .116)
	if side!="N" or not rig.afloat or rig.palms>.05:return
	# The palm is a continuation of the forearm, drawn entirely behind
	# the pen. Only the fingers uncurl. No angle here depends on the pen.
	var wrist_axis:=Vector2(d.handN-d.wristN).angle()
	draw_set_transform(d.handN,wrist_axis+.06)
	var k:=rig.opened
	var thumb:=v(2.3+2.4*k,-3.5-5.8*k)
	tube([v(-2.3,-1.0),v(.4,-2.2-2.5*k),thumb],[3.65,2.82,1.8],paint,amount)
	var lengths:=[10.2,12.0,10.4,8.2]
	for i in 4:
		var base:=v(2.5,-3.1+i*2.22)
		var tip:=base+v(1.0+lengths[i]*k,(-2.8-i*.22)*k)
		var mid:=base.lerp(tip,.56)+v(0,1.6*k)
		tube([base,mid,tip],[2.55,2.05,1.53],paint,amount)
	draw_set_transform(Vector2.ZERO)

func sleeve(side:String):
	var sh:Vector2=d["shoulder"+side]
	var el:Vector2=d["elbow"+side]
	var near:=side=="N"
	var arm:=el-sh
	var a:=arm.angle()
	var foreshorten:=1.0-smoothstep(14,28,arm.length())
	var h:=clampf(arm.length()*.65,8.2,20.75)
	var width:=1.0+.06*foreshorten
	var left:=-8.95*width
	var right:=9.0*width
	var fabric:=Color("fbf5f8") if near else Color("eae3ee")
	draw_set_transform(sh,a-PI2)
	# Different cuff ellipses in the lateral and strongly foreshortened views.
	var open:=2.1+foreshorten*1.85
	shape([v(left,h-1.0),v(-8,h*.35),v(-6,-2.5),v(-2,-5.4),v(3.5,-5.6),v(7.4,-2.7),v(8.9,h*.4),v(right,h+.4),v(.4,h-1)],fabric,INK,.8)
	shape([v(left+.3,h-.8),v(-5,h-open*.5),v(2,h-.3),v(right-.4,h+.25),v(5,h+open),v(-3,h+open*.54)],Color("b1aabe"),INK,.56)
	# Only the visible strip of upper arm emerges through the cuff.
	var distance:=minf(3.51,maxf(1.0,arm.length()-h-1.36))
	shape([v(-5.6,h-.2),v(5.6,h+.28),v(5.1,h+distance*.56),v(.1,h+distance*.76),v(-5.25,h+distance)],Color("f9adb9"),INK,0,false)
	ink([v(left+.1,h-.91),v(-4,h-1.34),v(2,h-.95),v(right-.1,h+.16)],INK,.79)
	ink([v(left+1,h-2.17),v(-2,h-2.84),v(7,h-1.39)],Color("e5dce9"),.56)
	shape([v(6,-1),v(8,h*.43),v(8,h-1),v(4,h-2),v(5,h*.56),v(3,h*.35)],Color("d6cfe1"),INK,0,false)
	ink([v(-6,h*.49),v(-4.8,-.48),v(-1.5,-2.8)],Color("fffdfd"),.81)
	if foreshorten>.05:
		ink([v(-5.7,h-.5),v(-4.2,h-2.9),v(-2,h-3.8)],Color(.53,.48,.61,.58*foreshorten),.66)
	draw_set_transform(Vector2.ZERO)

func grip_style(side:String)->String:
	if rig.roll>.54:return "roll"
	if rig.drum>.66:return "vertical"
	if rig.far_front:return "swept" if side=="F" else "side"
	if rig.clip==4 and rig.strength>.1:return "brace"
	if rig.pen_angle<-0.75:return "raised"
	if absf(rig.pen_angle)<.30:return "side"
	return "relaxed" if side=="N" else "front"

# All local points here are in the plane of the *hand*. The barrel is rigid.
# Knuckle pads and finger creases are full shapes with a camera-facing profile.
func grip_frame(side:String)->Transform2D:
	if side=="F":
		var x:=rig.pen_axis.rotated(rig.rim_turn*PI)
		var foreshorten:=1.0-smoothstep(7.0,14.0,d.handF.distance_to(d.elbowF))
		var collar:Vector2=d.handF+(d.shoulderF-d.handF).normalized()*foreshorten*3.1
		return Transform2D(x,x.rotated(-PI2),collar)
	var center:Vector2=d["hand"+side]
	var wr:Vector2=d["wrist"+side]
	var front:=side=="F"
	var x:=rig.pen_axis
	var y:=-rig.pen_up
	if front:
		x=x.rotated(PI*rig.far_turn)
		y=rig.pen_up.rotated(PI*rig.far_turn)
	if side=="N" and rig.roll>.0:
		var f:=smoothstep(.08,.96,rig.roll)
		x=Vector2.from_angle(lerp_angle(x.angle(),(center-wr).angle()-.60,f))
		y=x.rotated(PI2)
	return Transform2D(x,y,center)

func grip_outline(side:String,base:Transform2D,root:Vector2,inside:Vector2):
	var key:=grip_style(side)
	var weights:Array=PROFILES[key]
	var ratio:float=weights[0]
	var dip:float=weights[1] if side=="N" else 1.0-.31*sin(PI*rig.far_turn)
	var tuck:float=weights[2]
	var under:=side=="F"
	var c:=FAR if under else HELD
	var w:Vector2=base.affine_inverse()*d["wrist"+side]
	var skew:=clampf(-w.x/9,0,1)
	var palm_shift:=2.45*skew
	draw_set_transform_matrix(base.scaled_local(v(ratio,1)))
	# The thumb base, metacarpals and four curled digits are one silhouette.
	var shift:=palm_shift
	var qs:=PackedVector2Array([
		v(-7.6,-1.1),v(-6.75-shift*.22,-4.5),v(-4.3-shift*.42,-6.89),v(-.4,-7.44),
		v(3.7,-7.52+shift*.38),v(6.2,-6.31+shift*.35),v(7.3,-4.15),v(8.07,-1.2),v(8.09,1.2*dip),
		v(7.14,3.35*dip),v(5.97,3.44*dip),v(5.22,2.8*dip),
		v(4.92,4.7*dip),v(3.86,5.73*dip),v(2.43,5.69*dip),v(1.65,4.86*dip),
		v(1.0,5.87*dip),v(-.25,6.0*dip),v(-1.58,5.42*dip),v(-2.0,4.61*dip),
		v(-3.17,4.97*dip),v(-4.5,4.58*dip),v(-5.7,3.0*dip),v(-6.94,1.8*dip)])
	var smooth:=smooth_line(qs,true,3)
	# The two passes share the same silhouette. Only the pigment differs.
	var solid:=smooth.slice(0,-1)
	var winding:=Geometry2D.triangulate_polygon(solid)
	draw_polyline(smooth,SKIN_LINE,1.42,false)
	if not winding.is_empty():
		RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),winding,solid,PackedColorArray([SKIN_LINE]))
	draw_set_transform(Vector2.ZERO)
	tube([root,inside],[3.65,4.8],c,.0)
	draw_set_transform_matrix(base.scaled_local(v(ratio,1)))
	if not winding.is_empty():
		RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),winding,solid,PackedColorArray([c]))
	stamp(&"knuckle",knuckle)
	for i in 3:
		var x:float=[-2,1.65,5.22][i]
		var y:float=[4.61,4.86,2.8][i]*dip
		var pad:=v(x,y)
		var k:float=[1.24,1.64,1.5][i]
		var mid:=v(x-.2,y-2.12)
		var base_p:=v(x-k,y-3.87-.95*tuck)
		ink([base_p,mid,pad],Color("864353"),.58)
		ink([pad+v(.5,-.35),mid+v(.5,.39),base_p+v(1,.4)],Color("efa6a6"),.51)
		ink([pad+v(-1.88,-.4),pad+v(-1.02,.02)],Color("ffc2c4"),.46)
	if under and rig.far_turn<.3:
		stamp(&"short_thumb",short_thumb)
	ink([v(5.2,-5.1),v(6.28,-4.17),v(6.69,-3.1)],Color("ffb5b5"),.54)
	draw_set_transform(Vector2.ZERO)

func palm(stroke:bool):
	draw_set_transform(d.handF,rig.palm_angle)
	stamp(&"palm_outer" if stroke else &"palm_skin",palm_fill.bind(stroke))
	draw_set_transform(Vector2.ZERO)

# Each curved finger has a shaded underside and its own softly rounded pad.
func digit(keys:Array,radii:PackedFloat32Array,c:Color):
	var points:=PackedVector2Array()
	for k in keys:points.append(d[k])
	for passno in 2:
		var face:=c if passno else SKIN_LINE
		var extra:=0.0 if passno else .58
		tube(points,radii,face,extra,.11 if passno else .0)
		for stop in range(1,keys.size()-1):
			disk(points[stop],radii[stop]+extra,face)
	disk(points[0],radii[0]+.25,FAR)
	var last:=points[-1]
	var n:=(last-points[-2]).normalized().rotated(PI2)
	ink([points[-2].lerp(last,.37)+n*.83,last+n*.88,last+(last-points[-2]).normalized()*.74],Color("f7aaaa"),.42)
	if keys.size()==4:
		var dir:=(points[1]-points[0]).normalized()
		ink([points[1]-dir*.36,points[1]+dir.rotated(-PI2)*.76],Color("f494a7"),.46)

func key_digits():
	digit(["little","little2","littleTip"],[1.7,1.51,1.22],Color("ffc8c9"))
	digit(["ring","ring2","ringTip"],[1.77,1.64,1.3],Color("ffd3d4"))
	digit(["thumb","thumbTip"],[2.22,1.57],FAR)
	digit(["middle","middle2","middle3","middleTip"],[2.03,1.87,1.68,1.39],Color("ffdad8"))
	digit(["index","index2","index3","indexTip"],[2.13,1.98,1.68,1.4],HELD)
	draw_set_transform(d.handF,rig.palm_angle)
	stamp(&"palm_inside",palm_inside)
	draw_set_transform(Vector2.ZERO)

func paint_arm(side:String):
	var paint:=HELD if side=="N" else FAR
	upper(side,.81,SKIN_LINE)
	upper(side,0.0,paint)
	sleeve(side)
# A continuous stroke from the sleeve to the palm is drawn on the back side
# of the stylus. The contact edge is the only part allowed to wrap in front.
func open_palm(side:String,skin:Color,pad:float):
	var near:=side=="N"
	var hand:Vector2=d["hand"+side]
	var wrist:Vector2=d["wrist"+side]
	var amount:=maxf(rig.palms,rig.open_near if near else 0.0)
	var width:=(1.0 if near else -.96)*(.76+.24*amount)
	# Mirror across the wrist axis so both thumbs face inward.
	var axis:=(hand-wrist).normalized()
	draw_set_transform_matrix(Transform2D(axis.rotated(PI2)*width,-axis,hand))
	var u:=maxf(rig.opened,amount)
	var s:=smoothstep(.0,.86,amount)
	# The curling fingers still cover the palm as the fist opens.
	var unfurling:=rig.stowed>.998 and rig.palms>.05
	if unfurling:u=.48+.52*u
	tube([v(0,3.4),v(-.4,-.2),v(-.5,-3.1)],[4.2,6.4,6.3],skin,pad,.06)
	for i in 4:
		var start:=v(-5.1+3.19*i,-2.8)
		var tip:=start+v((-1.86+1.16*i)*s,-[6.4,9.7,11.2,9.7][i]*u)
		tube([start,start.lerp(tip,.49)+v(-.35*s,-.18),tip],[1.96,1.69,1.57],skin,pad*.9,.04)
	tube([v(2.9,1.7),v(6.1,-.4),v(6.3+4.9*u,-.2-4.8*u)],[2.94,2.38,1.91],skin,pad,.04)
	if pad==0:
		shape([v(-4.2,1.2),v(-2.1,-1.2),v(.8,-1.65),v(3.8,-1.2),v(2.8,2.1),v(.8,2.8)],Color("ffb0b6",.62*s),Color.TRANSPARENT,0)
		var curl:=1.0-s if unfurling else 0.0
		for i in 3:
			var base:=v(-3.5+3.19*i,-5.4)
			var end:=base+v((-1.25+1.10*i)*s,-[3.7,6.8,6.8][i]*s-2.8*curl)
			ink([base+v(.18,-.3+2*curl),base+v(.23,-1.1),end],Color(CREASE,.68*s+.72*curl),.59)
		if unfurling and s<1.0:
			ink([v(-4.7,-4.6),v(-2.8,-3.6),v(.8,-3.1),v(4.7,-3.8)],Color(CREASE,.7*(1.0-s)),.68)
	draw_set_transform(Vector2.ZERO)

func base_of_hand(side:String):
	var near:=side=="N"
	var free:=not near and rig.is_open
	var raised:=(rig.palms>.05 and (rig.afloat or rig.stowed>.998)) or (near and rig.open_near>.07)
	var color:=HELD if near else FAR
	var e:Vector2=d["elbow"+side]
	var s:Vector2=d["shoulder"+side]
	for pass_index in 2:
		var stroke:=pass_index==0
		var col:=SKIN_LINE if stroke else color
		var pad:=.81 if stroke else .0
		fore(side,pad,col)
		if raised:open_palm(side,col,pad)
		elif free:palm(stroke)
		else:
			var h:Vector2=d["hand"+side]
			disk(h,6.14+pad,col)
	if free and not raised:key_digits()
	var f:=(s-e).normalized()
	var n:=f.rotated(PI2)
	var end:=e+f*minf(6.05,e.distance_to(s)*.27)
	flat([end+n*4.74,end-n*4.74,e-n*4.67,e+n*4.67],color)
	disk(e+v(-.44,.66),1.42,Color("ffafac42"))

func pen():
	if rig.stowed>.998:return
	draw_set_transform(d.tail,rig.pen_angle)
	var extent:=Bones.LENGTH*rig.projection
	var grip:=rig.pivot*rig.projection
	var padding:=smoothstep(0,1,rig.stowed)
	var width:=1.0-.67*padding
	draw_texture_rect(PEN,Rect2(grip*padding,-6.75*width,extent*(1-padding),13.5*width),false,Color(1,1,1,1-padding))
	draw_set_transform(Vector2.ZERO)

func closed_hand(side:String):
	var base:=grip_frame(side)
	var h:=base.origin
	var w:Vector2=d["wrist"+side]
	var near:=side=="N"
	var skin:=HELD if near else FAR
	var root:=h.lerp(w,.81)
	var inside:=h.lerp(w,.38)
	# Only the returning finger pads and palm heel cross the silhouette of
	# the pen. Round the saddle tangent to the wrist on both sides.
	tube([root,inside],[3.65,4.8],SKIN_LINE,.68)
	grip_outline(side,base,root,inside)
	if h.distance_to(w)>6.2:
		tube([w,h.lerp(w,.63),inside],[3.27,3.66,3.25],skin,0.)
func hand_base(side:String):
	# While the stylus leaves and returns, the near palm stays in front.
	# Draw it in the same pass as the previous and next closed fingers.
	if side=="N" and rig.afloat:return
	base_of_hand(side)

func draw_open_hand():
	base_of_hand("N")
	if rig.opened<.02 or rig.palms>.05:return
	var k:=rig.opened
	draw_set_transform(d.handN,Vector2(d.handN-d.wristN).angle()+.06)
	for i in 3:
		var end:=v(2.5+[10.0,10.8,8.6][i]*k,-2.1+i*2.22-(2.5+i*.25)*k)
		var unfold:=smoothstep(.22,.72,k)
		var start:=v(1.1,-1.6+2.1*i).lerp(v(5.5,-2.0+i*2.16),unfold)
		var middle:=v(3.6,-1.5+2.1*i).lerp(end+v(-2.3,1.44*k),unfold)
		var tip:=v(5.4,-2.1+2.1*i).lerp(end,unfold)
		ink([start,middle,tip],Color(CREASE,lerpf(.83,.65*k,unfold)),.55)
	ink([v(-1.3,-3.6),v(.6,-2.3),v(1.32,-1.2)],Color("ec9d9a"),.55)
	draw_set_transform(Vector2.ZERO)

func fold_grip(side:String):
	if side=="N" and rig.open_near>.07 and not rig.afloat:return
	if side=="N" and rig.afloat:
		draw_open_hand()
	else:
		closed_hand(side)

func streak(points:PackedVector2Array,width:float,c:Color):
	var mesh:=PackedVector2Array()
	var colors:=PackedColorArray()
	for j in points.size():
		var ratio:=float(j)/(points.size()-1)
		var side:=(points[mini(points.size()-1,j+1)]-points[maxi(0,j-1)]).normalized().rotated(PI2)
		var tint:=Color(c,c.a*ratio*ratio)
		mesh.append(points[j]+side*width*ratio)
		mesh.append(points[j]-side*width*ratio)
		colors.append(tint)
		colors.append(tint)
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),triangles(points.size(),2),mesh,colors)

func tip_streak():
	if tip_history.size()<2:return
	var line:=smooth_line(tip_history,false,5)
	streak(line,3.55,Color(trail_color,.31))
	streak(line,1.24,Color(trail_color.lightened(.49),.69))
	streak(line,.46,Color("fff3f4e6"))
	disk(tip_history[-1],1.56,Color("fff8f5"))
func trace_tip():
	tip_streak()
	if not rig.afloat:return
	var intensity:=rig.rise
	for i in 3:
		var u:=fposmod((rig.t-220.0)/21.0+i*.333,1.0)
		var p:Vector2=d.handN+v(10.0+u*21+sin(u*5+i*3)*4.0,-12.0-33.0*u)
		var size:=sin(u*PI)*intensity*(2.8 if i==0 else 1.85)
		if size<.05:continue
		var color:=Color("ffa8ce") if i!=1 else Color("8ffbf8")
		disk(p,size*1.55,Color(color,.14))
		flat([p+v(0,-size*1.7),p+v(.29,-.29)*size,p+v(size,0),p+v(.29,.29)*size,
			p+v(0,size*1.7),p+v(-.29,.29)*size,p+v(-size,0),p+v(-.29,-.29)*size],color.lightened(.37))
func portrait():
	pass
func _draw():
	if d.is_empty():return
	leg("F")
	leg("N")
	paint_arm("F")
	if not rig.front_hand:hand_base("F")
	shirt()
	skirt()
	portrait()
	if rig.front_hand:hand_base("F")
	var arm_in_front:=rig.clip==Bones.CUSTOM and not rig.afloat
	if not arm_in_front:
		paint_arm("N")
		hand_base("N")
	if show_trail:trace_tip()
	if not rig.air_prop:pen()
	if not rig.is_open:fold_grip("F")
	if arm_in_front:
		paint_arm("N")
		hand_base("N")
	fold_grip("N")
	if show_bones:
		for edge in Bones.SEGMENTS+Bones.EXTRA:
			if edge[0]=="root":continue
			if not rig.is_open and (edge[0]=="handF" or edge in Bones.EXTRA):continue
			var a:Vector2=d[edge[0]]
			var b:Vector2=d[edge[1]]
			var color:=Color("ffcc65") if edge[0]=="tail" else Color("5affe7")
			draw_line(a,b,Color("082638c0"),1.75,false)
			draw_line(a,b,color,.8,false)
			disk(b,1.45,Color("1e2537"))
			disk(b,.92,color)

func short_thumb():
	shape([v(-6.13,-3.57),v(-4.42,-5.1),v(-1.8,-5.48),v(.52,-4.7),v(2.8,-3.12),v(2.69,-1.8),v(1.36,-1.19),v(-1.22,-2.16),v(-3.65,-2.26)],Color("ffe3dd"),INK,0)
	ink([v(-4.2,-3.3),v(-2.05,-2.9),v(.62,-1.47),v(2.58,-1.58),v(2.86,-2.67),v(1.96,-3.78)],Color("b56671"),.55)
	ink([v(1.17,-2.68),v(1.62,-2.99),v(2.16,-3.29)],Color("fff7ef"),.48)

func palm_inside():
	shape([v(-5,-2.7),v(1,-4.03),v(5.5,-4.16),v(6.5,-2.3),v(4.6,.72),v(.68,1.7),v(-2.65,2.7),v(-5.3,1.64)],FAR,INK,0)
	ink([v(.18,1.93),v(-.5,2.08),v(-1.5,2.81)],Color("e8979f"),.56)

func knuckle():
	shape([v(-6.2,-2.3),v(-3,-5.6),v(-.6,-5.9),v(3,-5.1),v(2,-4.1),v(-1.4,-3.7)],Color("fff5e95d"),INK,0)

func palm_fill(stroke:bool):
	var pts:=PackedVector2Array([v(-7,-2.87),v(-4.9,-3.68),v(-1.3,-4.69),v(2.7,-4.74),v(5.9,-3.76),v(6.58,-2.53),v(5.91,-.15),v(3.67,1.9),v(.29,3.35),v(-3.7,3.79),v(-6.83,3.16)])
	if stroke:
		shape(pts,SKIN_LINE,SKIN_LINE,1.33)
	else:
		shape(pts,FAR,INK,0)
		ink([v(-3.37,-3.4),v(.17,-4.02),v(3.28,-3.87)],SKIN_LIGHT,.67)
