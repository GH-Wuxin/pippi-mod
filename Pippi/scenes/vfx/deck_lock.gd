extends Node2D

const GOLD = Color("ffda95")
const MILK = Color("fff3d7")
const ICE = Color("b5dfff")
var age = -1.
var halo: Texture2D
func sample(t:float):
	age=t
	queue_redraw()

func fade(c:Color,v:float)->Color:
	return Color(c,clampf(v,.0,1.))

func glow(center:Vector2,size:Vector2,c:Color,v:float):
	if v>.002:draw_texture_rect(halo,Rect2(center-size*.5,size),false,fade(c,v))

func _draw():
	var p=smoothstep(0.009,.078,age)
	var pulse=smoothstep(.335,.399,age)*(1.-smoothstep(.399,.508,age))
	var v=p*(1.-smoothstep(.507,.63,age))
	if v<=.001:return
	var size=Vector2(44.5,36.5) + Vector2.ONE*(6.*(1.-p)-1.6*pulse)
	var col=GOLD.lerp(MILK,pulse)
	for i in 4:
		var sg=Vector2.from_angle(PI*.5*(i+.5)).sign()
		var tip=sg*size
		var h=sg*Vector2(-1,0)
		var w=sg*Vector2(0,-1)
		var path=PackedVector2Array([tip+h*17.,tip+h*4,tip+w*4,tip+w*16])
		draw_polyline(path,fade(Color("0a1123"),v*.82),4.3,true)
		draw_polyline(path,fade(col,v),2.15,true)
		glow(tip,Vector2.ONE*31,GOLD,v*.34+pulse*.34)
	glow(Vector2(22,16),Vector2.ONE*83,GOLD,.26*pulse)
	var rise=smoothstep(.39,.612,age)
	if rise<=.001:return
	var strength=sin(rise*PI)
	var extent=Vector2(42,32)+Vector2.ONE*rise*10.
	for i in [-1.,1.]:
		var pos=Vector2(i*extent.x,0)
		draw_line(pos-Vector2(0,18.),pos+Vector2(0,18.),fade(ICE,strength*.55),1.3,true)
		draw_line(pos-Vector2(0,6.),pos+Vector2(0,6.),fade(MILK,strength*.92),1.8,true)
		glow(pos,Vector2(22,63),GOLD,strength*.37)
	var pt=Vector2(37,30)
	glow(pt,Vector2.ONE*31,MILK,strength*.43)
	var star=PackedVector2Array()
	for j in 8:
		star.append(pt+Vector2.from_angle(j*PI/4.)*Vector2(1.1,.95)*(1.3 if j%2 else 7.5)*strength)
	if strength>.025:draw_colored_polygon(star,fade(MILK,strength))
