extends Node2D
## One set of painted parts and pivots for both the fighter and its exit.
## Coordinates are in combat pixels, with the floor at y = 0.
const INK := Color("191932")
const HULL_SCALE := 0.36
const HULL_ORIGIN := Vector2(-145, -296)
const HEAD_SCALE := 0.403
const FACE := Rect2(1015, 54, 451, 354)
const HEAD_PIVOT := Vector2(1235, 230)
const HEAD_REST := Vector2(-119, -207)
const CENTER := Vector2(0, -164)
const PLATE := Vector2(535, 462)
const GLOVES := [Rect2(557,650,439,345), Rect2(56,650,460,345)]
const CUFF := [Vector2(181,0), Vector2(192,0)]
const SCALE := [0.291, 0.326]
const GUARD := [Vector2(-199,-122), Vector2(-55,-80)]
const FEET := [Vector2(-91,-11), Vector2(53,-13), Vector2(-33,0), Vector2(112,-4)]
const FADE := [Color("99a5cb"), Color("858cb0"), Color.WHITE, Color("dee3fa")]
const STEEL := Color("b5bfda")
const HOSE_WIDTH := 36.0
# The bottom-right corner of the hull rectangle contains a little hose.
var _hull := PackedVector2Array([Vector2(63,6), Vector2(982,6), Vector2(982,408),
	Vector2(885,408), Vector2(885,637), Vector2(63,637)])
enum Eyes { OPEN, BLINK, SQUEEZE, DAZED, OUT }

# The defeat controller is shared by all finale monsters. Resolve the art
# only for Taikonator, sharing the imported resources between both poses.
var _sheet: Texture2D = load("res://Pippi/images/monsters/finale/taiko.png")
var _shadow_texture: Texture2D = load("res://Pippi/scenes/monsters/finale/defeats/taiko/textures/contact_shadow.png")
var _shell := Transform2D.IDENTITY
var _hull_uv := PackedVector2Array()
var _texel := Vector2.ONE
var _face_angle := 0.0
var _eyes := Eyes.OPEN
var _tint := Color.WHITE
var _gear := 0
var _face_tint := Color.WHITE
var _arm: Array[Dictionary] = [{}, {}]
var _collapse := 0.0
var _split := 0.0
var head_center := HEAD_REST
var strike_origin := Vector2.ZERO
var valve := Vector2.ZERO

func _init() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
	_texel = Vector2.ONE / _sheet.get_size()
	for point in _hull:
		_hull_uv.append(point * _texel)

func _move_shell(offset: Vector2, tilt: float) -> void:
	_shell = Transform2D(tilt, CENTER + offset - CENTER.rotated(tilt))
	valve = _on_hull(Vector2(941,163))

func _on_hull(point: Vector2) -> Vector2:
	return _shell * (HULL_ORIGIN + point * HULL_SCALE)

func _socket(side: int) -> Vector2:
	# The high jab must emerge below the jaw, including on full extension.
	return _on_hull(Vector2(174,508) if side == 0 else Vector2(718,321))

func _pose_glove(side: int, fist: Vector2, angle: float, size: Vector2, reach: float) -> void:
	var cuff: Vector2 = fist + (CUFF[side] * size).rotated(angle)
	_arm[side] = {"fist":fist, "angle":angle, "scale":size, "reach":reach,
			"cuff":cuff, "sock":_socket(side)}

func _sprite(frame: Transform2D, region: Rect2, pivot: Vector2, color: Color) -> void:
	draw_set_transform_matrix(frame)
	draw_texture_rect_region(_sheet,Rect2(region.position-pivot,region.size),region,color)

func _shadow(at: Vector2, width: float, height: float, opacity: float) -> void:
	draw_texture_rect(_shadow_texture,Rect2(at-Vector2(width,height),Vector2(width,height)*2),
			false,Color(1,1,1,opacity))

func _foot(index: int) -> void:
	# The claws stay planted. Bend the thigh at the painted knee seam.
	var base: Vector2 = FEET[index]
	var far := index < 2
	var rear := index % 2 == 1
	var size := Vector2(-0.286 if rear else 0.306, 0.357)
	if far: size *= Vector2(.91,.94)
	base.x += (19.0 if rear else -16.0) * _collapse
	var hip := base + Vector2(0,-94)
	var delta := _shell * hip - hip
	delta.y = minf(delta.y, 36.0)
	var row := [652.0,764.0,843.0,980.0]
	var knee := delta * 0.52 + Vector2(0.52 if rear else -0.52,0) * delta.y
	var bends := [delta, knee, Vector2.ZERO, Vector2.ZERO]
	var color: Color = FADE[index] * _tint
	var coords := PackedVector2Array()
	var vertices := PackedVector2Array()
	for j in row.size():
		for x in [1060,1377]:
			var p := Vector2(x,row[j])
			coords.append(p * _texel)
			vertices.append(base + (p - Vector2(1220,966)) * size + Vector2(bends[j]))
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),
			PackedInt32Array([0,1,2,2,1,3, 2,3,4,4,3,5, 4,5,6,6,5,7]),
			vertices,PackedColorArray([color]),coords,PackedInt32Array(),PackedFloat32Array(),_sheet.get_rid())

func _draw_plate() -> void:
	# The engraved serial sits between the four corner rivets.
	_draw_serial()

func _draw_serial() -> void:
	var font := ThemeDB.fallback_font
	var width := font.get_string_size("3000", HORIZONTAL_ALIGNMENT_LEFT, -1, 54).x
	var origin := PLATE + Vector2(-width * 0.5,19)
	draw_string(font, origin + Vector2(1,4), "3000", HORIZONTAL_ALIGNMENT_LEFT, -1, 54, Color("ffdc80"))
	draw_string(font, origin, "3000", HORIZONTAL_ALIGNMENT_LEFT, -1, 54, Color("753815"))

func _draw_hull() -> void:
	var frame := Transform2D(0.0,HULL_ORIGIN).scaled_local(Vector2.ONE * HULL_SCALE)
	draw_set_transform_matrix(_shell * frame)
	draw_polygon(_hull, PackedColorArray([_tint]), _hull_uv, _sheet)
	_draw_plate()
	if _gear < 0: return
	draw_set_transform_matrix(_shell * frame)
	for j in 3:
		var led := Vector2([401,491,598][j],319)
		draw_circle(led,19,INK,true,-1,true)
		draw_circle(led,14,[Color("5af6cc"), Color("fff28a"), Color("ff5854")][j]
				if j <= _gear else Color("544357"),true,-1,true)
		draw_circle(led - Vector2(4,5),5,Color.WHITE if j <= _gear else Color("857580"),true,-1,true)

func _draw_face() -> void:
	var head := Transform2D(_face_angle, head_center).scaled_local(Vector2.ONE*HEAD_SCALE)
	_sprite(head, FACE, HEAD_PIVOT, _tint * _face_tint)
	if _eyes == Eyes.OPEN: return
	# Only close the painted eye, leaving both jaw contours intact.
	for side in 2:
		var point := Vector2(1098,200) if side == 0 else Vector2(1292,185)
		var radius := Vector2(21.4,44.5) if side == 0 else Vector2(33.8,47.7)
		var lid := Transform2D(.49,point-HEAD_PIVOT)
		# Borrow the corresponding lit and shaded paint from the forehead.
		var outline := PackedVector2Array()
		var skin := PackedVector2Array()
		for j in 24:
			var p := Vector2.from_angle(TAU*j/24.0)
			outline.append(lid * (p * radius))
			var source := Vector2(1149,195) if side == 0 else Vector2(1348,191)
			skin.append((source + (p*radius).rotated(.49) * .63) * _texel)
		draw_set_transform_matrix(head)
		draw_polygon(outline,PackedColorArray([_tint * _face_tint]),skin,_sheet)
		draw_set_transform_matrix(head * Transform2D(-.06,point-HEAD_PIVOT+Vector2(5,1)))
		var a := Vector2(21 + 8*side,0)
		var b := Vector2(0,19)
		match _eyes:
			Eyes.BLINK:
				draw_polyline(PackedVector2Array([-a,Vector2(0,6),a]),INK,12,true)
			Eyes.SQUEEZE:
				if side == 1: a = -a
				draw_polyline(PackedVector2Array([-a-b,a,-a+b]),INK,14,true)
			Eyes.DAZED:
				draw_line(-a-b,a+b,INK,13,true)
				draw_line(-a+b,a-b,INK,13,true)
			Eyes.OUT:
				draw_line(-a,a,INK,12,true)

func _hose(side: int) -> void:
	var arm := _arm[side]
	var cuff: Vector2 = arm.cuff
	var socket: Vector2 = arm.sock
	var reach: float = arm.reach
	var length := cuff.distance_to(socket)
	var span := lerpf(minf(length * .62,82.0),length*.31,reach)
	var bow := (1.0-reach) * (0.52 if side == 0 else 1.0)
	var a := cuff + Vector2(span, 32*bow).rotated(arm.angle * .48)
	if side == 0:
		a.y += 24.0*reach
		a = a.lerp(cuff+Vector2(36,1),_split)
	var b := socket + Vector2(-span * .78 * reach + 14*bow, 67*bow + 12)
	var half_width := (HOSE_WIDTH - 4.0*reach - (4.0 if side==0 else 0.0)) * .5
	var vertices := PackedVector2Array()
	var uvs := PackedVector2Array()
	var indices := PackedInt32Array()
	# Play out more sleeve from the socket on extension. Repeat a complete
	# group of painted rings, sharing a cross-section at every UV seam.
	var links := maxf(3.0,length/(half_width * 1.33))
	var rows := ceili(links * 4)
	for i in rows + 1:
		var t := minf(i / (links*4.0),1.0)
		var p := cuff.bezier_interpolate(a,b,socket,t)
		var dir := cuff.bezier_derivative(a,b,socket,t).normalized()
		var normal := Vector2(-dir.y,dir.x) * half_width
		var seam := i > 0 and i % 12 == 0
		var x := 1051.0 + (3.0 if seam else fmod(t*links,3.0)) * 90.0
		var n := vertices.size()
		if i > 0: indices.append_array(PackedInt32Array([n-2,n,n-1,n-1,n,n+1]))
		vertices.append(p-normal)
		vertices.append(p+normal)
		uvs.append(Vector2(x,454)*_texel)
		uvs.append(Vector2(x,628)*_texel)
		if seam:
			vertices.append(p-normal)
			vertices.append(p+normal)
			uvs.append(Vector2(1051,454)*_texel)
			uvs.append(Vector2(1051,628)*_texel)
	var color := _tint * (STEEL if side == 0 else Color.WHITE)
	draw_set_transform_matrix(Transform2D.IDENTITY)
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),indices,vertices,
			PackedColorArray([color]),uvs,PackedInt32Array(),PackedFloat32Array(),_sheet.get_rid())
	# The end ferrule rotates with the last link inside the shoulder bearing.
	var joint := Transform2D((socket-b).angle(),socket).scaled_local(Vector2.ONE*half_width/72.0)
	_sprite(joint,Rect2(1452,449,72,181),Vector2(1484,540),color)
	if side == 0 and _split > 0:
		var tip := Transform2D((a-cuff).angle(),cuff).scaled_local(Vector2.ONE*half_width/76.0)
		_sprite(tip,Rect2(896,449,107,185),Vector2(944,540),Color(color,_split))
	draw_set_transform_matrix(Transform2D.IDENTITY)

func _glove(side: int) -> void:
	var arm := _arm[side]
	var region: Rect2 = GLOVES[side]
	var frame := Transform2D(arm.angle,arm.fist).scaled_local(arm.scale)
	_sprite(frame,region,region.get_center(),_tint * (Color("e0d6f0") if side == 0 else Color.WHITE))

func _draw() -> void:
	if _arm[0].is_empty(): return
	_shadow(Vector2(0,-4), 228, 19, .76)
	for foot in FEET: _shadow(foot, 57, 8, .96)
	for j in 4: _foot(j)
	_hose(0)
	_draw_hull()
	_glove(0)
	_hose(1)
	_draw_face()
	_glove(1)
	draw_set_transform_matrix(Transform2D.IDENTITY)
