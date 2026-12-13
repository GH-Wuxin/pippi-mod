extends RefCounted
## Folio's screen-space pen. Coordinates are relative to the real effect anchor.
## A single texture per process supplies the soft falloff; no assets or RNG.
const W := Color("fff9f1")
const P := Color("ff568c")
const B := Color("598eff")
const C := Color("5af3fe")
const Y := Color("ffcf58")
const V := Color("b68aff")
const D := Color("100e30")
const O := Vector2.ZERO
static var _radial: GradientTexture2D
var c: Node2D


func _init(canvas: Node2D) -> void:
	c = canvas
	if _radial == null:
		var ramp := Gradient.new()
		ramp.offsets = PackedFloat32Array([0.0, 0.09, 0.22, 0.42, 0.65, 0.86, 1.0])
		ramp.colors = PackedColorArray([Color.WHITE, Color(1,1,1,0.90), Color(1,1,1,0.64),
			Color(1,1,1,0.32), Color(1,1,1,0.11), Color(1,1,1,0.025), Color(1,1,1,0)])
		_radial = GradientTexture2D.new()
		_radial.width = 128
		_radial.height = 128
		_radial.fill = GradientTexture2D.FILL_RADIAL
		_radial.fill_from = Vector2(0.5, 0.5)
		_radial.fill_to = Vector2(1.0, 0.5)
		_radial.gradient = ramp


func v(a: float, r: float) -> Vector2:
	return Vector2(cos(a), sin(a)) * r


func k(t: float, a: float, b: float) -> float:
	return clampf((t - a) / (b - a), 0.0, 1.0) if absf(b - a) > 0.00001 else float(t >= b)


func env(t: float, attack: float = 0.12, release: float = 0.66) -> float:
	return smoothstep(0.0, maxf(attack, 0.0001), t) * (1.0 - smoothstep(minf(release, 0.9999), 1.0, t))


func out3(t: float) -> float:
	var n := 1.0 - clampf(t, 0.0, 1.0)
	return 1.0 - n * n * n


func in3(t: float) -> float:
	var n := clampf(t, 0.0, 1.0)
	return n * n * n


func ink(col: Color, opacity: float) -> Color:
	return Color(col, clampf(col.a * opacity, 0.0, 1.0))


func halo(p: Vector2, r: float, col: Color) -> void:
	if col.a > 0.003 and r > 0.3:
		c.draw_texture_rect(_radial, Rect2(p - Vector2.ONE*r, Vector2.ONE*r*2.0), false, col)


func haze(p: Vector2, rx: float, ry: float, col: Color) -> void:
	if col.a > 0.003 and minf(rx, ry) > 0.3:
		var rad := Vector2(rx, ry)
		c.draw_texture_rect(_radial, Rect2(p-rad, rad*2.0), false, col)


func disc(p: Vector2, r: float, col: Color, bloom: float = 0.0) -> void:
	if col.a < 0.003 or r <= 0.2:
		return
	if bloom > 0.0:
		halo(p, r*2.9+7.0, ink(col, 0.73*bloom))
	c.draw_circle(p, r, col, true, -1.0, true)


func seg(a: Vector2, b: Vector2, col: Color, w: float = 2.0, bloom: float = 0.0) -> void:
	if col.a < 0.003 or w <= 0.04 or a.distance_squared_to(b) < 0.01:
		return
	if bloom > 0.0:
		c.draw_line(a, b, ink(col, 0.11*bloom), w*2.3+8.0, true)
		c.draw_line(a, b, ink(col, 0.25*bloom), w*1.5+2.0, true)
	c.draw_line(a, b, col, w, true)


func beam(pts: PackedVector2Array, col: Color, w: float = 2.0, bloom: float = 0.0) -> void:
	if pts.size() < 2 or col.a < 0.003 or w <= 0.04:
		return
	if bloom > 0.0:
		c.draw_polyline(pts, ink(col, 0.11*bloom), w*2.2+6.0, true)
		c.draw_polyline(pts, ink(col, 0.25*bloom), w*1.4+2.0, true)
	c.draw_polyline(pts, col, w, true)


func poly(pts: PackedVector2Array, col: Color) -> void:
	if col.a > 0.003 and pts.size() >= 3:
		c.draw_colored_polygon(pts, col)


func ring(p: Vector2, r: float, col: Color, w: float = 2.0, start: float = 0.0, sweep: float = TAU, bloom: float = 0.0) -> void:
	if col.a < 0.003 or r <= 0.2 or w <= 0.04 or absf(sweep) < 0.0001:
		return
	var n := clampi(ceili(absf(sweep)*sqrt(r)*1.35), 4, 110)
	if bloom > 0.0:
		c.draw_arc(p, r, start, start+sweep, n, ink(col, 0.12*bloom), w*2.1+8.0, true)
		c.draw_arc(p, r, start, start+sweep, n, ink(col, 0.27*bloom), w*1.5+1.5, true)
	c.draw_arc(p, r, start, start+sweep, n, col, w, true)


func ellipse(p: Vector2, rx: float, ry: float, col: Color, w: float = 2.0, ang: float = 0.0, start: float = 0.0, sweep: float = TAU) -> void:
	if col.a < 0.003 or minf(rx,ry) < 0.1 or absf(sweep) < 0.001:
		return
	var n := clampi(ceili(absf(sweep)*sqrt(maxf(rx,ry))*1.17), 5, 90)
	var pts := PackedVector2Array()
	var dx := v(ang, rx)
	var dy := v(ang+PI*0.5, ry)
	for i in n+1:
		var a := start + sweep*i/n
		pts.push_back(p + dx*cos(a) + dy*sin(a))
	beam(pts, col, w)


func tick(p: Vector2, r: float, ang: float, length: float, col: Color, w: float = 2.0) -> void:
	seg(p + v(ang,r), p + v(ang,r+length), col, w)


func diamond(p: Vector2, r: float, col: Color, ang: float = 0.0, w: float = 0.0) -> void:
	if r < 0.2 or col.a < 0.003:
		return
	var x := v(ang, r)
	var y := x.orthogonal()
	if w > 0.0:
		beam([p+x,p+y,p-x,p-y,p+x],col,w)
	else:
		poly([p+x,p+y,p-x,p-y],col)


func spark(p: Vector2, rx: float, ry: float, col: Color, rot: float = 0.0) -> void:
	if minf(rx, ry) < 0.2 or col.a < 0.003:
		return
	var x := v(rot,rx)
	var y := v(rot+PI*0.5,ry)
	halo(p, maxf(rx,ry)*1.7, ink(col, 0.61))
	poly([p+x,p+(x+y)*0.18,p+y,p+(y-x)*0.18,p-x,p-(x+y)*0.18,p-y,p+(x-y)*0.18],col)


## Draw fading, tapered connected quads without triangulating a self-overlapping stroke.
func ribbon(pts: PackedVector2Array, col: Color, w: float, tail: float = 0.0) -> void:
	var last := pts.size()-1
	if last < 1 or w < 0.05 or col.a < 0.003:
		return
	var a := pts[0]
	var edge := (pts[1]-a).normalized().orthogonal()*maxf(0.045, tail*0.5)
	for i in range(1, last+1):
		var p := pts[i]
		if a.distance_squared_to(p) < 0.01:
			continue
		var frac := float(i)/last
		var vec := pts[mini(i+1,last)]-a
		var right := vec.normalized().orthogonal()*maxf(0.045,lerpf(tail,w,frac)*0.5)
		if right.dot(edge) < 0.0:
			right = -right
		# Split at the diagonal; the path can turn sharply at the slider head.
		var tint := ink(col, 0.16 + 0.84*frac)
		poly([a-edge,a+edge,p+right],tint)
		poly([a-edge,p+right,p-right],tint)
		a = p
		edge = right


func label(p: Vector2, text: String, size: int, col: Color, shadow: float = 0.65) -> void:
	if size < 5 or col.a < 0.005:
		return
	var font := ThemeDB.fallback_font
	var pos := p - 0.5*font.get_string_size(text,HORIZONTAL_ALIGNMENT_LEFT,-1,size)
	pos.y += font.get_ascent(size)
	if shadow > 0.0:
		c.draw_string_outline(font, pos, text, HORIZONTAL_ALIGNMENT_LEFT,-1,size,maxi(2,size/8),ink(D,col.a*shadow))
	c.draw_string(font, pos, text, HORIZONTAL_ALIGNMENT_LEFT,-1,size,col)


func note(p: Vector2, r: float, col: Color, n: int = 0, approach: float = 0.0) -> void:
	if col.a < 0.003 or r < 0.5:
		return
	var white := ink(W,col.a)
	disc(p, r+1.5, ink(D,col.a*0.75))
	disc(p, r, ink(col,0.74),0.5)
	ring(p, r, white, maxf(1.4,r*0.1))
	ring(p, r*0.83, ink(white,0.54), 1.3, -2.9,1.72)
	halo(p-Vector2(r*0.28,r*0.39), r*0.7, ink(white,0.32))
	if approach > 0.0:
		ring(p,r+approach,col,maxf(1.3,r*0.09),0,TAU,0.48)
	if n > 0:
		label(p,str(n),roundi(r*1.33),white,0.45)


func quad(a: Vector2, b: Vector2, d: Vector2, t: float) -> Vector2:
	return a.lerp(b,t).lerp(b.lerp(d,t),t)


func trail(a: Vector2, control: Vector2, b: Vector2, t: float, col: Color, w: float = 5.0, span: float = 0.32) -> void:
	if t <= 0.0 or col.a < 0.003 or t >= 1.0+span:
		return
	var pts := PackedVector2Array()
	for i in 12:
		pts.push_back(quad(a,control,b,lerpf(maxf(0.0,t-span),minf(t,1.0),i/11.0)))
	ribbon(pts,col,w)
	beam(pts,ink(col,0.37),w*0.39,0.58)
	spark(pts[-1],w*1.4,w*1.4,ink(W,col.a),t)


func burst(p: Vector2, t: float, col: Color, n: int = 10, r: float = 92.0, seed_angle: float = 0.0) -> void:
	if t <= 0.0 or t >= 1.0 or col.a < 0.003:
		return
	var f := out3(t)
	var a := ink(col, env(t,0.045,0.36))
	halo(p, r*(0.72+0.42*f),ink(a,0.8*(1.0-t)))
	for i in n:
		var ang := seed_angle + TAU*i/n + sin(i*2.7)*0.21
		var rad := r*(0.80+0.19*cos(i*5.2))
		var tip := p+v(ang,rad*f)
		var tail := p+v(ang,rad*(f*0.5+0.5*t))
		seg(tail, tip, a, 1.4+float(i%3)*0.7)
		if i%3 == 0:
			spark(tip, 5.0+4.0*t, 2.7, ink(W,a.a), ang+1.2)
		else:
			disc(tip, 1.85, a, 0.58)

