extends "res://Pippi/scenes/vfx/command_base.gd"

const Program = preload("res://Pippi/scenes/vfx/command_card.gdshader")
const CUT = .333
const END = .475
const TYPE_SIZE = 31
const TITLE_SIZE = 27
const COLOR_KEY = Color("ff5374")
const COLOR_PROMPT = Color("ff89b2")
const PAPER = Color("fff6fa")
const STRING = Color("ffdd99")
const CORNER = Color("ff446b")
const BG = Color("100d1d")
var time = -1.0
var card: Sprite2D
var material_card: ShaderMaterial
var border = PackedVector2Array()
var parts: Array
var band = StyleBoxFlat.new()
var left_edge = 0.
var cursor_x = 0.
var band_width = 0.

func setup(tex: Texture2D, title: String):
	duration = END
	var line = make_line(title)
	parts = line[0]
	band_width = 25+22+7+line[1]+24+13
	left_edge = -band_width*.5
	material_card = ShaderMaterial.new()
	material_card.shader = Program
	material_card.set_shader_parameter("glyphs",glyphs)
	card = Sprite2D.new()
	card.show_behind_parent = true
	card.material = material_card
	card.texture = tex
	card.scale = Vector2(284,376) / tex.get_size()
	face = card
	add_child(card)
	for corner in 4:
		var mid = Vector2.from_angle((float(corner)+0.5)*PI*.5).sign()*Vector2(102,152)
		for j in 11:
			border.append(mid+Vector2.from_angle((float(corner)+j/10.0)*PI*.5)*18.0)
	border.append(border[0])
	band.bg_color = BG
	band.set_corner_radius_all(4)
	band.shadow_color = Color(.025,0.01,.05,.40)
	band.shadow_size = 8
	band.shadow_offset = Vector2(0,3)

func make_line(title:String) -> Array:
	var chars = []
	var x = 0.
	for token in [['delete',COLOR_KEY,.025,.009],['(',PAPER,.077,.0],['"',STRING,.081,.0],[title,STRING,.092,.016/maxi(title.length(),1)],['"',STRING,.109,0.],[')',PAPER,.112,0.]]:
		var value: String = token[0]
		var j = 0
		for ch in value:
			var han = ch.unicode_at(0)>127
			var font:Font = chinese if han else mono
			var sz = TITLE_SIZE if han else TYPE_SIZE
			var wide = font.get_string_size(ch,HORIZONTAL_ALIGNMENT_LEFT,-1,sz).x
			chars.append([ch,x,wide,font,sz,token[1],token[2]+token[3]*j,10 if han else 9])
			x += wide
			j += 1
	return [chars,x]

func sample(t: float):
	time = t
	visible = time<END
	card.visible = time<CUT
	if not visible: return
	material_card.set_shader_parameter("age",time)
	cursor_x = left_edge+44
	queue_redraw()

func tint(c: Color, a: float):
	return Color(c,clampf(a,0.,1.))

func rounded_line(points: PackedVector2Array, color: Color, width:float):
	draw_polyline(points,color,width,true)

func marks():
	var p = smoothstep(.009,.066,time)
	var select = smoothstep(.104,.192,time)
	var enter = smoothstep(.25,.28,time)*(1.-smoothstep(.286,.310,time))
	if 1.-p>.01:
		for pass_width in [[31.0,.14],[18.5,.34],[6.,.93]]:
			rounded_line(border,tint(Color("01e9fd"),(1.-p)*pass_width[1]),pass_width[0])
	if p<=.001: return
	var bounds = Vector2(145,189).lerp(Vector2(131,176),p) - Vector2(2.,2.)*enter
	var length = 18+p*7
	var col = CORNER.lerp(Color("ff98ac"),enter)
	for j in 4:
		var v = Vector2.from_angle(PI*.5*(j+.5)).sign()
		var pt = bounds*v
		var h = Vector2(-v.x*length,0)
		var w = Vector2(0,-v.y*length)
		var piece = PackedVector2Array([pt+h,pt,pt+w])
		rounded_line(piece,tint(Color("210818"),.77*p),6.)
		rounded_line(piece,tint(col,p),3.1)
		draw_line(pt+h,pt+h*1.8,tint(col,p*select*.43),1.6,true)
		draw_line(pt+w,pt+w*1.8,tint(col,p*select*.43),1.6,true)
	if time>=.108 and time<.234:
		var y = lerpf(-.13,1.12,smoothstep(.104,.238,time))*376-188.
		if absf(y)<166.:
			for j in [-1,1]:
				draw_line(Vector2(j*120,y),Vector2(j*133,y),Color("ff5e7d"),2.5,true)

func prompt(p: Vector2, color: Color):
	draw_polyline(PackedVector2Array([p+Vector2(-6,-9), p+Vector2(4,0),p+Vector2(-6,9)]),color,3.8,true)

func caret(p: Vector2, color: Color):
	draw_rect(Rect2(p-Vector2(1,13),Vector2(12,28)),color)

func command():
	if time<.012: return
	if time>=CUT:
		if time<.383 or time>.418:
			var p = Vector2(-7,9)
			draw_rect(Rect2(p-Vector2(3,15),Vector2(19,34)),Color(.07,.01,.07,.47))
			caret(p,Color("ffb6c3"))
		return
	draw_set_transform(Vector2.ZERO,0.,Vector2.ONE*minf(1.,540./band_width))
	var pop = smoothstep(.009,.038,time)
	var a = smoothstep(.012,.026,time)
	var confirm = smoothstep(.268,.283,time)*(1-smoothstep(.283,.316,time))
	var y = 9.0
	var bounds = Rect2(left_edge,y-25.5*pop,band_width,51*pop)
	band.bg_color = tint(BG.lerp(Color("4a0b25"),confirm),.975*a)
	draw_style_box(band,bounds)
	draw_rect(Rect2(left_edge,y-25.5*pop,3,51*pop),tint(COLOR_KEY,a))
	var start = Vector2(left_edge+23.,y)
	prompt(start,tint(COLOR_PROMPT,a))
	var x = left_edge+43
	for piece in parts:
		if time < piece[6]: break
		var letter: String = piece[0]
		var font: Font = piece[3]
		var ink: Color = piece[5]
		var pos = Vector2(x+piece[1],y+piece[7])
		draw_string(font,pos,letter,HORIZONTAL_ALIGNMENT_LEFT,-1,piece[4],tint(ink.lerp(PAPER,confirm*.44),a))
		cursor_x = x+piece[1]+piece[2]+4.
	if time<.266:
		caret(Vector2(cursor_x,y),tint(PAPER,a))
	else:
		var end = Vector2(cursor_x+7.,y)
		var mark = PackedVector2Array([end+Vector2(7.,-9.),end+Vector2(7.,3.),end+Vector2(-7.,3.)])
		draw_polyline(mark,PAPER,2.6,true)
		draw_polyline(PackedVector2Array([end+Vector2(-1.,-3.),end+Vector2(-7.,3.),end+Vector2(-1.,9.)]),PAPER,2.6,true)

func _draw():
	if time<0 or time>=END: return
	if time<CUT: marks()
	command()
