extends "res://Pippi/scenes/vfx/command_base.gd"

const Program = preload("res://Pippi/scenes/vfx/purge_card.gdshader")
const CUT = .400
const END = .632
const GOLD = Color("ffdca1")
const AMBER = Color("c68d53")
const SILVER = Color("eff7ff")
const COLD = Color("b8d9ff")
const DEEP = Color("090e23")
const VIOLET = Color("afb6ff")
const FOAM = Color("fff5d9")
const SHADOW = Color("030414")
const CARD = Vector2(284,376)
const FS = 27
const CY = 5.
var age = -1.
var display: Sprite2D
var rim_layer: Node2D
var process_card: ShaderMaterial
var typeface: Font
static var italic: SystemFont
var row = []
var line_width = 0.
var halo_tex: GradientTexture2D
var rim = PackedVector2Array()

func setup(tex: Texture2D, name_string: String):
	is_purge = true
	duration = .82
	typeface = mono
	if italic == null: italic = terminal_font(true)
	rim_layer = Node2D.new()
	rim_layer.show_behind_parent = true
	add_child(rim_layer)
	rim_layer.draw.connect(draw_rim)
	display = Sprite2D.new()
	process_card = ShaderMaterial.new()
	process_card.shader = Program
	process_card.set_shader_parameter("glyphs",glyphs)
	display.material = process_card
	display.texture = tex
	display.show_behind_parent = true
	display.scale = CARD / tex.get_size()
	face = display
	add_child(display)
	# The simulated terminal completes the selected card's name as one token.
	for token in [["deck",COLD,.029,.009],[".",SILVER,.068,.0],["remove",GOLD,.077,.008],["(",SILVER,.126,.0],['"',COLD,.136,.0],[name_string,FOAM,.144,.017/maxi(name_string.length(),1)],['"',COLD,.162,.0],[")",SILVER,.171,.0]]:
		var i=0
		for ch in token[0]:
			var w=typeface.get_string_size(ch,HORIZONTAL_ALIGNMENT_LEFT,-1,FS).x
			row.append([ch,line_width,w,token[1],token[2]+i*token[3]])
			i+=1
			line_width+=w
	halo_tex = GradientTexture2D.new()
	halo_tex.width = 128
	halo_tex.height = 128
	var g = Gradient.new()
	g.offsets = PackedFloat32Array([.0,.12,.26,.51,.74,1.])
	g.colors = PackedColorArray([Color.WHITE,Color(1,1,1,.77),Color(1,1,1,.43),Color(1,1,1,.14),Color(1,1,1,.038),Color(1,1,1,0)])
	halo_tex.gradient = g
	halo_tex.fill=GradientTexture2D.FILL_RADIAL
	halo_tex.fill_from=Vector2(.5,.5)
	halo_tex.fill_to=Vector2(1,.5)
	for corner in 4:
		var mid=Vector2.from_angle((corner+.5)*PI*.5).sign()*Vector2(102,152)
		for i in 11:
			rim.append(mid+Vector2.from_angle((corner+i/10.)*PI*.5)*18.)
	rim.append(rim[0])

func sample(t:float):
	age=t
	visible=t<END
	display.visible=t<CUT
	rim_layer.visible=t<.078
	rim_layer.queue_redraw()
	process_card.set_shader_parameter("age",t)
	queue_redraw()

func shade(col:Color,a:float):
	return Color(col,clampf(a,0.,1.))

func glow(p:Vector2,size:Vector2,c:Color,a:float):
	if a>.002:
		draw_texture_rect(halo_tex,Rect2(p-size*.5,size),false,shade(c,a))

func spark(p:Vector2,r:float,c:Color,a:float):
	if a<=.005 or r<=.05: return
	glow(p,Vector2.ONE*r*5.,c,.58*a)
	var shape = PackedVector2Array()
	for i in 8:
		shape.append(p+Vector2.from_angle(i*PI/4.)*Vector2(1.25,.92)*r*(.172 if i%2 else 1.))
	draw_colored_polygon(shape,shade(FOAM,a))

func box_points(e:Vector2,k:float):
	var pts = PackedVector2Array()
	for v in [Vector2(1,-1),Vector2(1,1),Vector2(-1,1),Vector2(-1,-1)]:
		if v.x*v.y<0:
			pts.append(v*(e-Vector2(k,0)))
			pts.append(v*(e-Vector2(0,k)))
		else:
			pts.append(v*(e-Vector2(0,k)))
			pts.append(v*(e-Vector2(k,0)))
	return pts

func outline(e:Vector2,k:float,c:Color,w:float):
	var pts=box_points(e,k)
	pts.append(pts[0])
	draw_polyline(pts,c,w,true)

func draw_rim():
	var p=smoothstep(.008,.078,age)
	if p<1.:
		for w in [[31.,.14],[18.5,.34],[6.,.93]]:
			rim_layer.draw_polyline(rim,shade(Color("01e9fd"),(1.-p)*w[1]),w[0],true)

func frame():
	var p=smoothstep(.008,.078,age)
	var kick=smoothstep(.315,.351,age)*(1.-smoothstep(.351,.40,age))
	if p<=0.:return
	var size=Vector2(155,196).lerp(Vector2(131,178),p)-Vector2(3,3)*kick
	var col=GOLD.lerp(SILVER,kick*.7)
	var accent=smoothstep(.071,.194,age)
	outline(size,8,shade(COLD,(.18+.2*kick)*p),1.1)
	for j in 4:
		var sign2=Vector2.from_angle((j+.5)*PI*.5).sign()
		var tip=size*sign2
		var along=-sign2*Vector2(1,0)
		var vertical=-sign2*Vector2(0,1)
		var line=PackedVector2Array([tip+along*38.,tip+along*8.,tip+vertical*8.,tip+vertical*39.])
		draw_polyline(line,shade(SHADOW,p*.76),5.7,true)
		draw_polyline_colors(line,PackedColorArray([shade(AMBER,p*.6),shade(FOAM,p),shade(col,p),shade(AMBER,p*.76)]),2.9,true)
		var outer=tip+sign2*Vector2(2,2)
		draw_line(outer+vertical*18.,outer+vertical*10.,shade(col,p*.95),1.6,true)
		draw_line(outer+along*10.,outer+along*18.,shade(col,p*.95),1.6,true)
		glow(tip,Vector2.ONE*60,col,.18*p+.24*kick)
		if j%2==0:
			var point=tip+(along+vertical)*4
			var power=sin(PI*clampf((age-.033)/.12,0.,1.))+kick*.56
			spark(point,6+4*power,col,p*power)
	for direction in [-1.,1.]:
		var center=Vector2(0.,direction*size.y)
		var d=Vector2(6,0)
		var v=Vector2(0.,3.)
		if accent>.005:
			draw_colored_polygon(PackedVector2Array([center-d,center-v,center+d,center+v]),shade(col,accent))
		for xdir in [-1.,1.]:
			draw_line(center+Vector2(10*xdir,0),center+Vector2(38*xdir,0),shade(GOLD,.65*accent),1.2,true)
	var sweep=lerpf(-.10,1.10,smoothstep(.102,.305,age))*376.-188.
	if absf(sweep)<169.:
		var opacity=1.-smoothstep(150.,169.,absf(sweep))
		glow(Vector2(0,sweep),Vector2(455,41),GOLD,.21*opacity)
		for xdir in [-1.,1.]:
			var spot=Vector2(size.x*xdir,sweep)
			draw_line(spot-Vector2(13*xdir,0),spot+Vector2(4*xdir,0),shade(FOAM,opacity),1.7,true)
			spark(spot,6.8,GOLD,opacity)

func lane(ext:Vector2,alpha:float,heat:float,response:bool):
	var body=box_points(ext,7.)
	draw_colored_polygon(body,shade(DEEP,alpha*.985))
	var col_a=Color("151d3b").lerp(Color("293453"),heat)
	var col_b=Color("0e1026").lerp(Color("151b37"),heat)
	var ramp=PackedColorArray()
	for pt in body: ramp.append(shade(col_a.lerp(col_b,(pt.y/ext.y+1.)*.5),alpha))
	draw_polygon(body,ramp)
	outline(ext,7.,shade(Color("8794d4"),alpha*.40),1.15)
	var glint=clampf((age-.062)/.274,0.,1.)
	for sg in [-1.,1.]:
		var top=Vector2(0,ext.y*sg)
		var available=ext.x-7.
		var peak=lerpf(-available,available,glint)
		draw_line(top-Vector2(available,0),top+Vector2(available,0),shade(GOLD,alpha*(.36+heat*.32)),1.25,true)
		if not response and glint>0. and glint<1.:
			var pos=top+Vector2(peak,0.)
			glow(pos,Vector2(148,9),GOLD,.64*alpha)
			spark(pos,6.1,GOLD,.70*sin(glint*PI)*alpha)
		var r=Vector2(sg*ext.x,0)
		var a=Vector2(sg*-7,-ext.y)
		var b=Vector2(sg*-7,ext.y)
		draw_polyline(PackedVector2Array([r+a,r+Vector2(0,-ext.y+7),r+Vector2(0,ext.y-7),r+b]),shade(GOLD,alpha*.88),1.9,true)

func command():
	var p=smoothstep(.008,.043,age)
	if p<=.001:return
	var pulse=smoothstep(.314,.34,age)*(1.-smoothstep(.34,.373,age))
	var extent=Vector2((line_width+91.)*.5,20.+p*6.)
	draw_set_transform(Vector2(0,CY),0.,Vector2.ONE*minf(1.,270./extent.x))
	glow(Vector2.ZERO,extent*Vector2(2.95,4.6),SHADOW,p*.72)
	lane(extent,p,pulse,false)
	var start=-extent.x+25.
	var prompt=PackedVector2Array([Vector2(start-5,-8),Vector2(start+4,0),Vector2(start-5,8)])
	draw_polyline(prompt,shade(GOLD,p),3.15,true)
	var x=start+19.
	var cursor=x
	for part in row:
		if age<part[4]:break
		var pos=Vector2(x+part[1],8)
		var color:Color=part[3]
		draw_string(typeface,pos,part[0],HORIZONTAL_ALIGNMENT_LEFT,-1,FS,shade(color.lerp(SILVER,.44*pulse),p))
		cursor=pos.x+part[2]+6
	if age<.326:
		draw_rect(Rect2(cursor,-11,10.5,23.5),shade(FOAM,p))
	else:
		var point=Vector2(cursor+9,0)
		draw_polyline(PackedVector2Array([point+Vector2(6,-9),point+Vector2(6,3),point+Vector2(-8,3)]),GOLD,2.6,true)
		draw_polyline(PackedVector2Array([point+Vector2(-2,-3),point+Vector2(-8,3),point+Vector2(-2,9)]),GOLD,2.6,true)
	draw_set_transform(Vector2.ZERO)

func response():
	var t=age-CUT
	var p=1.-smoothstep(.167,.229,t)
	var cut=1.-smoothstep(.0,.089,t)
	draw_set_transform(Vector2(0,CY))
	if cut>.005:
		glow(Vector2.ZERO,Vector2(640,44)*Vector2(.5+.5*cut,1),GOLD,.47*cut)
		for sg in [-1.,1.]:
			var q=Vector2((75+166.*cut)*sg,0)
			draw_line(Vector2(65*sg,0),q,shade(FOAM,cut*.94),1.35,true)
			spark(q,8.*cut,GOLD,cut)
	glow(Vector2.ZERO,Vector2(253,97),SHADOW,.65*p)
	lane(Vector2(74,24),p,.06,true)
	draw_polyline(PackedVector2Array([Vector2(-43,-7),Vector2(-52,0),Vector2(-43,7)]),shade(GOLD,p),2.75,true)
	draw_string(italic,Vector2(-27,8),"null",HORIZONTAL_ALIGNMENT_LEFT,-1,30,shade(COLD.lerp(SILVER,cut),p))
	if t<.113: draw_rect(Rect2(50,-10,3,22),shade(GOLD,p))
	draw_set_transform(Vector2.ZERO)

func _draw():
	if age<CUT:
		frame()
		command()
	elif age<END:
		response()
