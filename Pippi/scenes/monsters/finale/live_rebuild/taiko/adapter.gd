extends Node2D

# Runtime adaptation of the approved Taikonator-3000 review. Atlas geometry,
# height-dependent hull deformation, two independent ram pivots and 16 biased
# bellows spans follow render_taikonator.py. The review timeline is *not* played
# as a movie: the native encounter owns all notes, contacts, timing and effects.
const SHEET: Texture2D = preload("res://Pippi/images/monsters/finale/taiko.png")
const STAGE_SCALE := 0.82 # review 0.424 source scale -> 0.348 in native combat
const ART_SCALE := 0.424
const FOOT_Y := 826.0
const SPRING_TILES := 16
const TUBE := Rect2(1176,688,437,138)
const GLOVES := [Rect2(1180,27,424,305),Rect2(1173,336,422,321)]
const PIVOTS := [Vector2(191,152),Vector2(199,150)]
# anticipation / extension travel / held contact / return (approved review seconds)
const STROKES := {
	"pair":Vector4(0.23,0.11,0.035,0.23),
	"roll":Vector4(0.102,0.078,0.032,0.15),
	"crush":Vector4(0.47,0.13,0.05,0.34),
	"bass":Vector4(0.91,0.15,0.068,0.48),
	"jab":Vector4(0.16,0.09,0.032,0.18)
}
const GAPS := {"pair":0.39,"roll":0.20,"crush":0.70,"bass":1.50,"jab":0.32}
const LOAD_WEIGHT := {"pair":0.48,"roll":0.25,"crush":0.76,"bass":1.0,"jab":0.32}
const BLOCK_COL := Color(0.071,0.098,0.137,1.0)

var _clock := 0.0
var _motion := "idle"
var _u := 0.0
var _hurt := 0.0
var _hard := false
var _beat := 1
var _total := 1
var _values := PackedInt32Array()
var _masked := false
var _lean := 0.0
var _compress := 0.0
var _hop := 0.0
var _tint := Color.WHITE
# x: seconds relative to this sub-hit. y: fist side, 2 for both.
var _events := PackedVector2Array()
var _arm: Array[Dictionary] = [{},{}]
var _col := PackedColorArray([Color.WHITE])
var _sizes: PackedFloat32Array
var _probe_ready := false

func setup(_species: String) -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_sizes = PackedFloat32Array([101.0])
	# Keep the seam on the atlas cutout exact: to the right of x=1002 below
	# y=652 the source belongs to another component, not to the machine.
	for stop_y: float in [652.0,FOOT_Y]:
		while _sizes[-1] < stop_y:
			_sizes.append(minf(stop_y,_sizes[-1]+28.0))
	sample(0.0,"idle",0.0,9.0,false)

func set_battle_context(beat_no: int,beat_count: int,_intent: String,values: PackedInt32Array,masked: bool) -> void:
	_total = maxi(1,beat_count)
	_beat = clampi(beat_no,1,_total)
	_values = values
	_masked = masked

func _val(index: int) -> int:
	return _values[index] if index<_values.size() else 0

func _curve(x: float,a: float,b: float,v: float,w: float) -> float:
	return lerpf(v,w,smoothstep(a,b,x))

func _stroke(dt: float,k: Vector4) -> Vector4:
	var hold := k.z
	var ret := k.w
	var ext := 0.0
	if dt < 0.0: ext = _curve(dt,-k.y,0.0,0.0,1.0)
	elif dt <= hold: ext = 1.0
	elif dt < hold+ret*0.57: ext = _curve(dt,hold,hold+ret*0.57,1.0,0.56)
	else: ext = _curve(dt,hold+ret*0.57,hold+ret,0.56,0.0)
	var compress := 0.0
	if dt < -k.y-0.018: compress = _curve(dt,-k.x,-k.y-0.018,0.0,1.0)
	elif dt <= 0.0: compress = _curve(dt,-k.y-0.018,-0.015,1.0,0.0)
	var j := dt-hold
	var recoil := sin(j*20.0)*exp(-7.0*j) if j>0.0 and j<0.88 else 0.0
	var contact := (1.0-dt/0.085)*maxf(0.5,ext) if dt>0.0 and dt<0.085 else 0.0
	return Vector4(ext,compress,recoil,contact)

func sample(clock: float,motion: String,progress: float,hurt_age: float,hard: bool) -> void:
	_clock = clock
	_motion = motion
	_u = clampf(progress,0.0,2.0)
	_hard = hard
	_hurt = smoothstep(0.0,0.024,hurt_age)*(1.0-smoothstep(0.054,0.217,hurt_age))
	_events.clear()
	_lean = 1.5*sin(clock*3.4)
	_compress = 2.8*sin(clock*3.4)
	_hop = 0.0
	# Current, preceding and upcoming alternating fists share a bounded local
	# beat clock. At the transition from beat N contact to beat N+1 windup,
	# phase=0 samples the previous contact instead of popping back to idle.
	if STROKES.has(motion):
		var k: Vector4 = STROKES[motion]
		var gap: float = GAPS[motion]
		var elapsed := 0.0
		if _u < 1.0: elapsed = (_u-1.0)*(k.x if _beat==1 else gap)
		elif _beat==_total: elapsed = (_u-1.0)*(k.z+k.w+0.38)
		var weight: float = LOAD_WEIGHT[motion]
		for i in range(maxi(1,_beat-5),mini(_total,_beat+2)+1):
			var dt := elapsed+(_beat-i)*gap
			if dt < -k.x or dt > k.z+0.88: continue
			_events.append(Vector2(dt,2 if motion=="bass" else (i-1)%2))
			var cs := _stroke(dt,k)
			_lean += weight*(46.0*cs.y-51.0*cs.x+21.0*cs.z)
			_compress += weight*(25.0*cs.y-10.0*cs.x+12.0*cs.z)
			_hop += weight*clampf(cs.z,0.0,1.0)*1.8
	elif motion=="vent":
		var exhale := sin(PI*0.5*_u)
		_lean += 14.0*exhale
		_compress += 19.0*exhale
	elif motion=="balloon":
		var pressure := sin(PI*0.5*_u)
		_lean += 6.5*pressure
		_compress += 7.0*pressure
	_lean += 32.0*_hurt
	_compress += 9.0*_hurt
	_tint = Color(1.0+0.20*_hurt,1.0-0.16*_hurt,1.0-0.23*_hurt,1.0)
	_col[0] = _tint
	for i in 2: _arm[i] = _pose_arm(i)
	_probe_ready = true
	queue_redraw()

# Height-dependent weld flex: the upper hull shifts on its mounts while
# tread contact points remain fixed at y=0 even under the heavy BASS stroke.
func _map(x: float,y: float) -> Vector2:
	var h := maxf(0.0,(FOOT_Y-y)*ART_SCALE)
	var wt := smoothstep(0.0,131.0,h)
	return Vector2((x-582.0)*ART_SCALE+_lean*wt,
		-h+_compress*(0.52*wt+0.48*h/310.0)-_hop*clampf(h/134.0,0.0,1.0))

func _pose_arm(side: int) -> Dictionary:
	var far := side==1
	var sock := _map(810.0,416.0) if far else _map(472.0,418.0)
	var idle := _map(394.0,635.0) if far else _map(145.0,575.0)
	idle += Vector2(2.5*sin(_clock*3.15+2.0*side),5.0*sin(_clock*3.35+2.0*side))
	var reach := 0.0
	var pulled := 0.0
	var whip := 0.0
	var pressure := 0.0
	for event in _events:
		if int(event.y)!=2 and int(event.y)!=side: continue
		var c := _stroke(event.x,STROKES[_motion])
		reach = maxf(reach,c.x)
		pulled = maxf(pulled,c.y)
		whip += c.z
		pressure = maxf(pressure,c.w)
	var s := 0.365 if far else 0.355
	var sc := Vector2(s*(1.0+0.055*reach-0.11*pressure),s*(1.0-0.035*reach+0.115*pressure))
	var target_y := -130.0 if far else -169.0
	match _motion:
		"roll": target_y -= 6.0
		"crush": target_y += 3.0
		"bass": target_y += 20.0 if far else -7.0
		"jab": target_y += 15.0
	var impact := Vector2(-482.0+172.0*sc.x-2.0,target_y)
	if _motion=="jab": impact.x+=72.0
	# Give the player a visible mechanical payout when the balloon pops.
	# Don't signal private count/gear/FL information through the pose.
	if not _masked and _val(0)>0 and _val(1)>=_val(0):
		idle += (Vector2(46.0,20.0) if far else Vector2(10.0,-8.0))*(1.0-reach)
	idle += (Vector2(52.0,-21.0) if far else Vector2(36.0,-29.0))*pulled
	var fist := idle.lerp(impact,reach)+Vector2(9.0,11.0)*whip*(1.0-reach)
	if far: fist.y += 4.0*sin(_clock*1.8)
	var angle := deg_to_rad(((5.0 if far else -9.0)+3.0*sin(_clock*3.35+side))*(1.0-reach)
		+(-14.0 if far else -20.0)*pulled-3.0*reach+8.0*whip)
	var cuff := fist+Vector2(147.0*sc.x,-3.0*sc.y).rotated(angle)
	var sep := sock.x-cuff.x
	var bend := (-106.0 if far else 64.0)*(1.0-0.82*reach)+26.0*pulled+18.0*whip
	var b := cuff+Vector2(maxf(44.0,sep*0.37),bend*0.38+(-4.0 if far else 6.0))
	var c2 := sock+Vector2((-14.0 if far else -37.0)*(1.0-reach)-sep*0.21*reach,bend*1.25)
	var spline := PackedVector2Array()
	spline.resize(SPRING_TILES+1)
	for i in SPRING_TILES+1:
		spline[i] = cuff.bezier_interpolate(b,c2,sock,i/float(SPRING_TILES))
	return {"fist":fist,"angle":angle,"scale":sc,"reach":reach,"cuff":cuff,"sock":sock,"path":spline}

func _reset_transform() -> void:
	draw_set_transform(Vector2.ZERO,0.0,Vector2.ONE*STAGE_SCALE)

func _oval(center: Vector2,rad: Vector2,color: Color) -> void:
	var polygon := PackedVector2Array()
	for j in 44: polygon.append(center+Vector2.from_angle(j*TAU/44.0)*rad)
	draw_colored_polygon(polygon,color)

func _draw_hull() -> void:
	var uv_scale := Vector2.ONE/SHEET.get_size()
	for i in range(_sizes.size()-1):
		var y: float = _sizes[i]
		var ny: float = _sizes[i+1]
		var right := 1113.0 if y<652.0 else 1002.0
		var points := PackedVector2Array([_map(61.0,y),_map(right,y),_map(right,ny),_map(61.0,ny)])
		var uv := PackedVector2Array([Vector2(61,y)*uv_scale,Vector2(right,y)*uv_scale,Vector2(right,ny)*uv_scale,Vector2(61,ny)*uv_scale])
		draw_polygon(points,_col,uv,SHEET)

func _draw_arm(side: int) -> void:
	var arm := _arm[side]
	var path: PackedVector2Array = arm.path
	_reset_transform()
	draw_polyline(path,BLOCK_COL,25.0 if side==0 else 27.0,true)
	# Overlap neighboring ribs very slightly, like the overlapping-cuff stock
	# in the preview. They're real moving components, not a scaled arm sprite.
	for i in SPRING_TILES:
		var v := path[i+1]-path[i]
		var length := v.length()
		if length<0.5: continue
		var x0 := maxf(0.0,roundf(TUBE.size.x*i/float(SPRING_TILES))-2.0)
		var x1 := minf(TUBE.size.x,roundf(TUBE.size.x*(i+1)/float(SPRING_TILES))+2.0)
		var src := Rect2(TUBE.position+Vector2(x0,0.0),Vector2(x1-x0,TUBE.size.y))
		var sz := Vector2(length+2.6,28.5+side-2.0*float(arm.reach))
		draw_set_transform((path[i]+path[i+1])*0.5*STAGE_SCALE,v.angle(),Vector2.ONE*STAGE_SCALE)
		draw_texture_rect_region(SHEET,Rect2(-sz*0.5,sz),src,_tint)
	draw_set_transform(Vector2(arm.fist)*STAGE_SCALE,float(arm.angle),Vector2(arm.scale)*STAGE_SCALE)
	draw_texture_rect_region(SHEET,Rect2(-Vector2(PIVOTS[side]),GLOVES[side].size),GLOVES[side],_tint)
	_reset_transform()

func _draw() -> void:
	if not _probe_ready: return
	_reset_transform()
	# Combat stage, target markers and floating intent belong to the game.
	_oval(Vector2(0.0,1.0),Vector2(192.0,10.0),Color(0,0,0,0.12))
	_oval(Vector2(0.0,1.0),Vector2(153.0,7.0),Color(0,0,0,0.19))
	if not _masked and _motion=="balloon" and _u<1.0 and _val(0)==0:
		var size := smoothstep(0.12,0.98,_u)
		if size>0.018:
			var base := _map(825.0,342.0)
			var top := base+Vector2(37.0+3.0*sin(_clock*7.0)*size,-37.0-90.0*size)
			draw_polyline(PackedVector2Array([base,base+Vector2(13,-21),top+Vector2(0,34*size)]),Color("c2af83"),2.0,true)
			_oval(top,Vector2(28.0*size+1.0,34.0*size+1.0),Color("462b28"))
			_oval(top,Vector2(28,34)*size,Color("f99340"))
			_oval(top+Vector2(-8,-12)*size,Vector2(6,3)*size,Color("ffe29f"))
	_draw_hull()
	_draw_arm(1)
	_draw_arm(0)
	# Keep three gear lamps visible on the casing and retain the vent action.
	var gear := 0 if _masked else clampi(_val(2),0,2)
	if not _masked:
		for j in 3:
			var center := _map(514.0+42.0*j,508.0)
			draw_circle(center,7.0,Color("35333a"))
			draw_circle(center,4.3,[Color("8ebf78"),Color("eab563"),Color("ec795f")][j] if j<=gear else Color("554e52"))
	if gear>0 or _motion=="vent" or (_motion=="bass" and _u>1.0):
		var opacity := 0.105*gear
		if _motion=="vent": opacity+=0.34*sin(PI*0.5*_u)
		elif _motion=="bass" and _u>1.0: opacity+=0.30*sin(PI*(_u-1.0))
		for j in 5:
			var t := fposmod(_clock*1.6+0.2*j,1.0)
			var q := _map(1061,261)+Vector2(4+33*t+5*sin(t*4+j),-7-40*t-j*0.8)
			_oval(q,Vector2(3+7*t,2+5*t),Color(0.75,0.84,0.86,opacity*(1.0-t)))
	draw_set_transform_matrix(Transform2D.IDENTITY)
