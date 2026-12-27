extends Node2D
## Two independent clockwork beaters. All points are in the painting's space.
const FELT := preload("res://Pippi/scenes/monsters/taiko_works/beaters.png")
const AXLES := [Vector2(734,458),Vector2(952,458)]
const PIVOTS := [Vector2(322,1261),Vector2(761,1261)]
const COLOURS := [Color("5dedff"),Color("ff844b")]
const DRUM := Vector2(844,284)
const REST := -.20
const CONTACT := .47
const SPRITE_SCALE := .155
const STUDS := [Vector2(742,258),Vector2(761,218),Vector2(796,189),
	Vector2(845,177),Vector2(893,190),Vector2(927,219),Vector2(946,258)]
var _age := Vector2(1,1)
var _return_time := Vector2(.24,.24)
var _wind := Vector2.ZERO
var _clock := 0.0
var _turn := 0.0
var _shutdown := 0.0
var _air := 0.0
var _charge := 0.0
var _shine := GradientTexture2D.new()
var _paint_age := 0.0
var _last := Vector2(REST,REST)
var _drop_from := Vector2.ZERO

func _ready() -> void:
	_shine.fill = GradientTexture2D.FILL_RADIAL
	_shine.fill_from = Vector2(.5,.5)
	_shine.fill_to = Vector2(1,.5)
	_shine.gradient = Gradient.new()
	_shine.gradient.offsets = PackedFloat32Array([.0,.32,1.0])
	_shine.gradient.colors = PackedColorArray([Color.WHITE,Color(1,1,1,.4),Color(1,1,1,0)])

func strike(side: int,both: bool,roll: bool) -> void:
	for j in 2:
		if j == side or both:
			_age[j] = 0.0
			_return_time[j] = .107 if roll else .235
	queue_redraw()

func stop() -> void:
	_drop_from = _last

func advance(dt: float,wind: Vector2,gear: float,charge: float,air: float,shutdown: float) -> void:
	_clock += dt
	_turn += dt*(1.45+.63*gear)*(1.0-smoothstep(.0,2.4,shutdown))
	_age += Vector2.ONE*dt
	_wind = wind
	_charge = charge
	_air = air
	_shutdown = shutdown
	_paint_age += dt
	if _age.x < .55 or _age.y < .55 or not wind.is_zero_approx() or shutdown > 0.0 or _paint_age >= 1.0/24.0:
		_paint_age = fmod(_paint_age, 1.0/24.0)
		queue_redraw()

func _glow(at: Vector2,radii: Vector2,tint: Color) -> void:
	draw_texture_rect(_shine,Rect2(at-radii,radii*2),false,tint)

func _swing(side: int) -> float:
	# Gravity releases the two ratchets separately as the boss comes apart.
	if _shutdown > 0:
		var t := maxf(0,_shutdown - (.96 if side == 0 else 1.85))
		var k := minf(1.0,t/.42)
		var bounce := maxf(0,t-.42)
		return lerpf(_drop_from[side],-1.88,k*k) + .24*absf(sin(17*bounce))*exp(-5*bounce)
	var cycle := _age[side]/_return_time[side]
	var release := smoothstep(.11,1.0,cycle)
	var kick := .082*sin(cycle*TAU)*exp(-1.8*cycle)
	var ready := REST+.031*sin(_turn*1.6+side*PI)-.16*_charge
	var angle := lerpf(ready,CONTACT,_wind[side])
	return lerpf(CONTACT,angle,release) + kick

func _draw() -> void:
	var off := smoothstep(.2,3.45,_shutdown)
	# The studs are part of the artwork. Catch warm light in sequence.
	for j in STUDS.size():
		var u := sin(j*.98-_turn*2.0)*.5+.5
		var brightness := (1.0-off)*(.08+.20*_charge+.46*u*u*u*u)
		_glow(STUDS[j],Vector2(16,15),Color("ffc373",brightness))
	for side in 2:
		var sign_x := 1.0 if side == 0 else -1.0
		var pos: Vector2 = AXLES[side]
		var tint: Color = COLOURS[side]
		var strength := exp(-10.0*_age[side])
		_last[side] = _swing(side)
		var angle := _last[side]*sign_x
		var tip := pos + Vector2(0,-1029*SPRITE_SCALE).rotated(angle)
		if strength > .01:
			_glow(tip,Vector2.ONE*55,Color(tint,.46*strength))
			draw_arc(DRUM,32+194*_age[side],0,TAU,60,Color(tint,.48*strength),2,true)
		var source := Rect2(side*543,0,543,1448)
		var rect := Rect2(source.position-PIVOTS[side],source.size)
		draw_set_transform(pos+Vector2(4,6),angle,Vector2.ONE*SPRITE_SCALE)
		draw_texture_rect_region(FELT,rect,source,Color(.03,.03,.06,.55))
		draw_set_transform(pos,angle,Vector2.ONE*SPRITE_SCALE)
		var paint := Color(.84,.85,.91).lerp(Color(.45,.49,.61),off)
		draw_texture_rect_region(FELT,rect,source,paint)
		draw_set_transform(Vector2.ZERO)
		_glow(pos,Vector2.ONE*31,Color(tint,(.24+.52*strength+.28*_charge)*(1-off)))
		if off > 0: draw_circle(pos,5,Color(.09,.12,.19,.88*off),true,-1,true)
		# Steam expands outwards from the two sleeve joints and dissipates.
		for j in 6:
			var t := fposmod(_clock*.82+j/6.0,.999)
			var origin := Vector2(656 if side == 0 else 1020,383)
			var drift := Vector2(-sign_x*(14+45*t+9*sin(j*6.4+t*6)), -97*t*t)
			var opacity := (.033*(1-off)+.13*_air+.04*_charge)*sin(PI*t)
			_glow(origin+drift,Vector2(13,10)*(1+2.4*t),Color("cee4f6",opacity))
	# Dust stays behind the playable area, well clear of both health bars.
	for i in 32:
		var t := fposmod(_clock*(.07+.014*sin(i))+i*.617,1.0)
		var p := Vector2(841+sin(i*34.23)*344+18*sin(i+4*t),519-353*t)
		var a := sin(t*PI)*(.24+.17*cos(_clock*2.3+i))*(1.0-off)
		# Both sizes use the same radial texture, keeping all dust in one batch.
		_glow(p,Vector2.ONE*9,Color("ffac51",a*.55))
		_glow(p,Vector2.ONE*(2.3+1.2*sin(i*7.)),Color("ffcf77",a))
