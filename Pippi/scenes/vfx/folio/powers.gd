extends "res://Pippi/scenes/vfx/folio/brush.gd"
## The cast is a vignette from the card illustration. The existing worn props,
## per-power counters, target changes and live reward/consumption cues stay live.
const FLAME := Color("ff6641")
const MINT := Color("88ffcb")
const GOLD := Color("ffb54a")
const LIME := Color("a5ff64")
const TEAL := Color("27bada")
const ICE_COLOR := Color("b5eaff")
const DARK := Color("17132d")
const BLOOD := Color("fa385e")


func paint(id: String, t: float, _src: Vector2, _beats: int, flags: int) -> void:
	if t <= 0.0 or t >= 1.0:
		return
	var light := (flags & 4) != 0
	match id:
		"burning_heart": _embers(t,light)
		"burst": _trill(t)
		"bp_fifty": _ranking(t)
		"slash_alt": _switch(t)
		"rest_slider": _dusk(t)
		"key_sequence": _sequence(t)
		"backhand_flick": _parry(t)
		"supporter": _letter(t)
		"combo_break": _broken(t)
		"ai_no_sukima": _strings(t)
		"autopilot_mod": _pilot(t)
		"composure": _still(t)
		"easy_mod": _bubbles(t,light)
		"half_time_mod": _sand(t)
		"hidden_mod": _dissolve(t)
		"mod_form": _choices(t,light)
		"nightcore_mod": _headset(t)
		"number_one": _podium(t)
		"perfect_mod": _laurel(t)
		"pp_rework": _roulette(t)
		"see_you_next_time": _farewell(t)
		"spun_out_mod": _pinwheel(t)
		"sudden_death_mod": _mirror(t)
		"freedom_dive": _wings(t)
		"blue_zenith": _zenith(t,light)
		"galaxy_collapse": _singularity(t,light)
		"harumachi_clover": _clover(t)
		"vibro": _tremor(t)


func _heart(p: Vector2, size: float, tint: Color, rot: float = 0.0) -> void:
	if size < 0.5 or tint.a < 0.004:
		return
	var pts := PackedVector2Array()
	for i in 33:
		var f := i*TAU/32.0
		var sn := sin(f)
		var pos := Vector2(16*sn*sn*sn,-13*cos(f)+5*cos(2*f)+2*cos(3*f)+cos(4*f))
		pts.append(p+pos.rotated(rot)*size/16.0)
	halo(p,2.2*size,ink(tint,0.7))
	poly(pts.slice(0,32),ink(tint,0.65))
	beam(pts,tint,2.2,0.66)


func _petal(p: Vector2, ang: float, length: float, tint: Color) -> void:
	if length < 0.2:
		return
	var x := v(ang,length)
	var y := x.orthogonal()*0.32
	poly([p,p+x*0.53+y,p+x*0.91+y*0.67,p+x,p+x*0.91-y*0.67,p+x*0.53-y],tint)
	seg(p,p+x*0.77,ink(W,tint.a*0.69),1.15)


func _slab(p: Vector2, dx: float, dy: float, angle: float, hue: Color, fill: float = 0.37) -> void:
	var x := v(angle,dx)
	var y := v(angle+PI/2,dy)
	poly([p-x-y,p+x-y,p+x+y,p-x+y],ink(DARK,hue.a*0.77))
	poly([p-x-y,p+x-y,p+x+y,p-x+y],ink(hue,fill))
	beam([p-x-y,p+x-y,p+x+y,p-x+y,p-x-y],hue,2,0.72)
	seg(p-x*0.87-y*0.84,p+x*0.87-y*0.84,ink(W,hue.a*0.52),1.1)


func _embers(t: float, light: bool) -> void:
	var a := env(t,0.068,0.66)
	var f := out3(t*1.6)
	var size := 39+8*sin(TAU*t*(1 if light else 2))
	for j in range(-2,3):
		var q := Vector2(0,27*j)
		seg(q-Vector2(123,-37),q+Vector2(123,-37),ink(FLAME,a*0.18),11)
	_heart(O,size,ink(BLOOD,a))
	beam([Vector2(-139,4),Vector2(-53,4),Vector2(-34,-5),Vector2(-18,6),Vector2(-8,-31),Vector2(6,24),Vector2(22,-8),Vector2(33,4),Vector2(139*f,4)],ink(Y,a),2.8,0.92)
	for i in 16:
		var s := fmod(t*1.22+i*0.37,1.0)
		var p := Vector2(sin(i*3.61)*61+12*cos(s*6+i),47-157*s)
		_petal(p,-1.74+0.39*cos(i+t*7),7+10*s,ink(FLAME if i%2 else Y,a*sin(PI*s)))
	for j in (1 if light else 2):
		ring(O,59+j*13+18*f,ink(P,a*f),2.4,0.29,2.56,0.82)


func _trill(t: float) -> void:
	var a := env(t,0.037,0.65)
	var path := PackedVector2Array()
	for j in 5:
		path.append(Vector2(52*j-104,48-23*j+6*cos(j+t*4)))
	for j in range(4,-1,-1):
		var u := k(t,j*0.081,0.42+j*0.086)
		var p := path[j]
		if j > 0:
			seg(path[j-1],p,ink(BLOOD,a*0.67),6,0.68)
		note(p,22+3*sin(PI*u),ink(BLOOD,a*(0.54+0.46*u)),j+1,(1-u)*17)
		if u > 0 and u < 1:
			ring(p,22+35*out3(u),ink(Y,a*sin(PI*u)),2.2,-2.66,3.43,0.61)
			spark(p+Vector2(-13,13),24,8,ink(Y,a*sin(PI*u)),0.7)
	trail(path[0],Vector2(-11,-18),path[4],t*1.31,ink(W,a),4,0.38)


func _ranking(t: float) -> void:
	var a := env(t,0.058,0.7)
	var f := out3(t/0.64)
	var p := Vector2(0,78-91*f)
	for j in 4:
		var s := 3-j
		_slab(p+Vector2(s*7,-s*4),62,47,0.12-0.12*s*f,ink(B if s else W,a),0.81 if s==0 else 0.24)
	label(p-Vector2(0,8),"#50",41,ink(DARK,a),0)
	label(p+Vector2(0,25),"pp",22,ink(BLOOD,a),0.21)
	for i in 11:
		var angle := TAU*i/11+t*1.3
		var q := p+Vector2(cos(angle)*125,sin(angle)*89)*f
		var r := (5+4*absf(sin(t*9+i)))*a
		ellipse(q,r,10,ink(Y,a),2.2,angle)
		halo(q,25,ink(GOLD,a*0.52))
		if i%3==0:
			spark(q,14,6,ink(W,a),angle)


func _switch(t: float) -> void:
	var a := env(t,0.04,0.69)
	for i: int in [-1,1]:
		var k0 := k(t,0.16*(i+1),0.56+0.16*(i+1))
		var p := Vector2(51*i,37+18*sin(PI*k0))
		var hue := P if i<0 else Y
		_slab(p,38,19,-0.06*i,ink(hue,a))
		seg(p-Vector2(36,-26),p+Vector2(36,26),ink(hue,a*0.71),6,1)
		var bolt := p+Vector2(112*i,-137)
		var joint := p+Vector2(11*i,-63)
		var pts := PackedVector2Array([bolt,joint, joint+Vector2(47*i,1),p])
		beam(pts,ink(hue,a*(0.45+0.55*sin(PI*k0))),9,0.81)
		beam(pts,ink(W,a),2.6)
		burst(p,k0,hue,8,66)
	ellipse(O,145,84,ink(B,a),2.7,-0.31,t*4,PI*1.39)


func _dusk(t: float) -> void:
	var a := env(t,0.085,0.71)
	var f := smoothstep(0.035,0.91,t)
	var path := PackedVector2Array()
	var sky := Vector2(0,23)
	halo(sky-Vector2(0,39),112,ink(FLAME,a*0.47))
	disc(sky-Vector2(0,48),27,ink(GOLD,a*0.82))
	for i in 9:
		var h := sky+Vector2(12*cos(i*6+t*5),i*6)
		var r := 122.0-i*8.2
		seg(h-Vector2(r,0),h+Vector2(r,0),ink(B.lerp(P,i/9.0),a*0.44),3)
	for j in 40:
		path.append(Vector2(-132+j*6.74,16*sin(j*TAU/39.0-2.07)))
	beam(path,ink(ICE_COLOR,a),37)
	beam(path,ink(DARK,a),34)
	for j in 6:
		disc(path[j*7],2.9,ink(W,a))
	var p := path[roundi(39*f)]
	disc(p,15,ink(B,a),0.84)
	ring(p,30,ink(Y,a),2.3,0,TAU,0.88)
	spark(p-Vector2(4,5),8,15,ink(W,a),-0.5)
	ellipse(sky+Vector2(p.x,18),52,8,ink(Y,a*0.61),2.5)


func _sequence(t: float) -> void:
	var a := env(t,0.042,0.68)
	_slab(Vector2(0,18),98,53,-0.09,ink(B,a*0.77),0.08)
	for i in 2:
		var q := Vector2(-43+86*i,15-i*8)
		var press := sin(PI*k(t,0.13*i,0.31+i*0.13))
		if i==0:
			press += sin(PI*k(t,0.44,0.85))
		var hue := C if i==0 else P
		var cap := q+Vector2(0,9*press)
		_slab(cap,33,26,-0.09,ink(hue,a),0.55+press*0.42)
		label(cap,"Z" if i==0 else "X",30,ink(W,a))
		haze(q+Vector2(0,37),42,12,ink(hue,a*press))
	for i in 3:
		var u := k(t,0.15*i,0.34+0.15*i)
		var p := Vector2(-38+38*i,-66+14*(1-u))
		var col := C if i!=1 else P
		_slab(p,14,14,0,ink(col,a*(0.34+0.66*u)))
		label(p,"X" if i==1 else "Z",16,ink(W,a))
		spark(p-Vector2(0,16),15,6,ink(Y,a*sin(PI*u)))


func _parry(t: float) -> void:
	var a := env(t,0.041,0.68)
	var f := out3(k(t,0.0,0.59))
	var pivot := Vector2(-72,17)
	var sweep := k(t,0.19,0.93)
	trail(Vector2(159,34),Vector2(-35,119),pivot,t*2.57,ink(V,a),13,0.61)
	ring(pivot,47,ink(C,a),5,-1.47,2.94,0.81)
	var end := Vector2(119,-64)
	var tip := quad(pivot,Vector2(-98,-133),end,sweep)
	trail(pivot,Vector2(-98,-133),end,sweep*1.16,ink(C,a),11.0,0.72)
	_slab(tip,17,24,7.0*sweep,ink(ICE_COLOR,a*f))
	seg(pivot,pivot+v(-0.49+PI*(1-f),92),ink(W,a),4.8,0.45)
	burst(pivot,k(t,0.19,0.9),C,9,81)
	note(end,18,ink(MINT,a*sweep),0,21*(1-sweep))


func _letter(t: float) -> void:
	var a := env(t,0.064,0.66)
	var f := out3(k(t,0.051,0.71))
	var q := Vector2(0,28)
	var left := q-Vector2(67,37)
	var right := q+Vector2(67,-37)
	var fold := q+Vector2(0,17-108*f)
	if absf(fold.y-left.y) > 0.5:
		poly([left,right,fold],ink(V,0.62*a))
	beam([left,fold,right],ink(W,a),2.1)
	_heart(q-Vector2(0,89*f),31,ink(P,a))
	_slab(q,67,37,0,ink(V,a),0.56)
	beam([left,q+Vector2(0,12),right],ink(W,a),2.2,0.67)
	diamond(q+Vector2(0,10),11,ink(Y,a))
	for i in 10:
		var ang := i*TAU/10+t
		var p := Vector2(116*cos(ang),83*sin(ang))
		ring(p,6+3*sin(i+t*5),ink(P if i%2 else C,a),2.3,0,TAU,0.58)
		if i%3==1:
			spark(p,14,7,ink(W,a),ang)


func _broken(t: float) -> void:
	var a := env(t,0.042,0.69)
	var f := out3(k(t,0.16,0.79))
	for i: int in [-1,1]:
		for j in 3:
			var q := Vector2(i*(19+38*j+26*f),-i*(6+j*11+13*f))
			ellipse(q,26,13,ink(P.lerp(W,j*0.25),a),4.3,-0.24+i*(1.0-j*0.4)*f,0.38 if not j else 0.0,5.03 if not j else TAU)
		seg(Vector2(-29*i,-32),Vector2(29*i,32),ink(BLOOD,a),11,0.94)
		seg(Vector2(-29*i,-32),Vector2(29*i,32),ink(W,a),3.6)
	burst(O,k(t,0.17,0.87),P,15,116)
	for j in 5:
		var q := Vector2(j*23-46,71+6*cos(j*2+t*5))
		diamond(q,7,ink(Y,a*f),0,2.0)


func _strings(t: float) -> void:
	var a := env(t,0.11,0.64)
	var f := out3(t)
	for i in 7:
		var q := Vector2(-97+i*32,-113)
		var dst := Vector2(78-26*i,103)
		var pivot := q.lerp(dst,0.47)+Vector2(14*sin(i*2+24*t)*(1.0-t),0)
		var hue := C.lerp(P,i/6.0)
		beam([q,pivot,dst],ink(hue,a*0.89),1.84,0.72)
		disc(q.lerp(pivot,f),4.3,ink(W,a),0.64)
	for i in 17:
		var angle := TAU*i/17.0+0.59*f
		var p := v(angle,64+27*cos(i*3.4))
		var hue := Y.lerp(P,(i%4)/4.0) if i%2 else MINT
		for j in 5:
			_petal(p,j*TAU/5+t+i,6+8*absf(sin(i+t*4)),ink(hue,a*f))
		disc(p,3.1,ink(W,a),0.9)
	_heart(O,21+7*f,ink(P,a))

func _pilot(t: float) -> void:
	var a := env(t,0.053,0.65)
	var f := smoothstep(0.012,0.63,t)
	_slab(Vector2(0,-11),107,63,-0.09,ink(B,a),0.21)
	var p := Vector2(-57,-28)
	var end := Vector2(48,2)
	note(p,19,ink(C,0.71*a),1)
	note(end,25,ink(C,a),2,24*(1-f))
	var q := quad(p,Vector2(5,-68),end,f)
	trail(p,Vector2(5,-68),end,t*1.8,ink(ICE_COLOR,a),6,0.6)
	for i in 4:
		var dir := i*PI*0.5
		ring(q,36,ink(W,a),2.4,dir-0.32,0.64,0.71)
		tick(q,30,dir,13,ink(Y,a),2.6)
	spark(q,17,12,ink(W,a),0.2)
	seg(Vector2(0,52),Vector2(0,76),ink(ICE_COLOR,a),5)
	seg(Vector2(-45,78),Vector2(45,78),ink(C,a),3,0.72)


func _still(t: float) -> void:
	var a := env(t,0.12,0.64)
	var f := out3(t)
	halo(O,161,ink(B,a*0.69))
	for j in 4:
		var strip := PackedVector2Array()
		for i in 23:
			strip.append(Vector2(i*12-132,51+12*j+7*sin(i*0.39+j+t*3)))
		beam(strip,ink(C,a*(0.58-j*0.09)),2.1)
	for i in 16:
		var s := fmod(i*0.17+t*0.86,1.0)
		var q := Vector2(102*cos(i*4.8)+6*sin(i+t*6),114-230*s)
		var r := 4+8*absf(cos(i*1.86))
		var alpha := a*sin(PI*s)
		disc(q,r,ink(B,alpha*0.53))
		ring(q,r,ink(ICE_COLOR,alpha),1.6,-2.89,1.73)
		disc(q-Vector2(0.28*r,0.42*r),1.7,ink(W,alpha))
	var radius := 52+6*sin(t*PI)
	disc(O,radius,ink(DARK,a*0.43))
	ring(O,radius,ink(B,a),2.6,-2.8,5.6*f,1.0)
	# The wildly oscillating pulse settles without ever flatlining.
	var pulse := PackedVector2Array()
	for i in 43:
		var x := i-21
		pulse.append(Vector2(x*2, sin(x*0.7)*exp(-absf(x)*0.12)*(9+32*(1-f))))
	beam(pulse,ink(MINT,a),2.9,0.86)


func _bubbles(t: float, light: bool) -> void:
	var a := env(t,0.082,0.69)
	var f := out3(t/0.64)
	for i in 12:
		var ang := i*TAU/12+0.44*f
		var p := Vector2(cos(ang)*128,sin(ang)*87)-Vector2(0,17*t)
		var r := 11+7*cos(i+5*t)
		disc(p,r,ink(LIME,a*0.36))
		ring(p,r,ink(MINT,a),1.9)
		spark(p-Vector2(0,r*0.44),3,5,ink(W,a),ang)
	for i in (1 if light else 2):
		var q := Vector2(0 if light else 89*i-44, 16*sin(t*4+i*PI))
		disc(q,39,ink(MINT,0.49*a),0.63)
		ring(q,41,ink(LIME,a),2.5,0,TAU,0.7)
		_heart(q,18+5*f,ink(W,a))
		ring(q,34,ink(W,a*0.8),3.2,-2.72,0.97)
	var at := Vector2(25,-78+9*(1-f))
	disc(at,8,ink(LIME,a),0.73)
	beam([at,at-Vector2(0,25),at+Vector2(13,-17)],ink(W,a),3)


func _sand(t: float) -> void:
	var a := env(t,0.064,0.68)
	var f := out3(k(t,0,0.72))
	var rot := 0.22+PI*(1.0-f)
	var axis := v(rot+PI/2,1)
	var side := v(rot,1)
	var s := k(t,0.2,0.93)
	for i: int in [-1,1]:
		var q := axis*88*i
		seg(q-side*56,q+side*56,ink(GOLD,a),11,0.5)
		seg(q-side*56-axis*4,q+side*56-axis*4,ink(W,a),2)
		var u := q*0.86
		var sp := side*41
		poly([u-sp,u+sp,O],ink(V,0.24*a))
		beam([u-sp,O,u+sp],ink(ICE_COLOR,a),2.8,0.81)
		var weight := 0.1+0.57*(s if i>0 else 1.0-s)
		var top := u*(1-weight)
		poly([u-sp,u+sp,top+sp*(1-weight),top-sp*(1-weight)],ink(Y,a*0.86))
		seg(q-side*49,-q-side*49,ink(GOLD,a*0.72),2.4)
	for j in 11:
		disc(axis*(fmod(t*2+j*0.12,1.0)*61-17),2.0,ink(W,a),0.49)
	ring(O,113,ink(V,a),2.4,t*2.28-2.7,2.5,0.68)
	spark(axis*88+side*53,18,6,ink(W,a),rot)


func _dissolve(t: float) -> void:
	var a := env(t,0.049,0.65)
	var cut := 127-251*smoothstep(0.18,0.94,t)
	var tint := ink(GOLD,a)
	halo(Vector2(cut,0),88,ink(Y,0.46*a))
	for iy in range(-6,7):
		var y := iy*14.0
		var dx := sqrt(maxf(0,92*92-y*y))
		var end := minf(cut,dx)
		if end > -dx:
			seg(Vector2(-dx,y),Vector2(end,y),ink(V,a*0.33),11.4)
		for j in 3:
			var f := k(t,(3-j)*0.09,0.77+j*0.07)
			var q := Vector2(dx*(1.0-0.19*j)+54*f,y-47*f+14*sin(j+iy))
			diamond(q,4+2*cos(j+iy),ink(ICE_COLOR,a*sin(PI*f)),f*2+iy)
	var r := 36+16*out3(t)
	for i: int in [-1,1]:
		var arc := PackedVector2Array()
		for j in 17:
			var q := quad(Vector2(-75,0),Vector2(0,i*r),Vector2(75,0),j/16.0)
			q.y *= 1.0-k(t,0.54,0.82)
			arc.append(q)
		beam(arc,tint,2.6,0.82)
	ring(O,17,ink(Y,a*(1-k(t,0.44,0.72))),2.8)
	seg(Vector2(cut,-96),Vector2(cut,96),ink(W,a*0.82),1.8,0.67)


func _choices(t: float, light: bool) -> void:
	var a := env(t,0.065,0.65)
	var f := out3(t)
	var n := 2 if light else 3
	halo(O,154,ink(V,a*0.68))
	for j in 2:
		var angle := t*2.5+j*PI
		ellipse(O,149,76,ink(Y if j else P,a*0.82),2.3,-0.23,angle,2.84)
		spark(Vector2(149*cos(angle),76*sin(angle)).rotated(-0.23),13,6,ink(W,a),angle)
	for i in n:
		var offset := (i-(n-1)*0.5)*f
		var q := Vector2(offset*88,-35+absf(offset)*31)
		var hue := C if i==0 else P if i==1 else Y
		_slab(q,30,41,offset*0.23,ink(hue,a))
		ring(q,19,ink(hue,a),2.0,0,TAU,0.61)
		label(q,"?",27,ink(W,a))
	var p := Vector2(0,66)
	diamond(p,22,ink(Y,a),0,2.5)
	spark(p,12,23,ink(W,a),t)
	trail(Vector2(-23,67),Vector2(0,23),Vector2(23,67),k(t,0.41,1.0),ink(Y,a),6)


func _headset(t: float) -> void:
	var a := env(t,0.05,0.71)
	var f := out3(t*1.42)
	haze(O,166,99,ink(V,a*0.58))
	for j in 2:
		var pts := PackedVector2Array()
		for i in 75:
			var x := (i-37)*4
			var h := (18+32*sin(x*0.036+3*t))*sin(x*(0.15+f*0.15)-18*t+j*PI)
			pts.append(Vector2(x,h*0.73-x*0.16))
		beam(pts,ink(C if j else P,a),2.4,0.76)
	ring(O,75,ink(V,a),11,-PI,PI*f,0.76)
	ring(O,75,ink(W,a),1.8,-PI,PI*f)
	for i: int in [-1,1]:
		var q := Vector2(i*78,8+17*(1.0-f))
		_slab(q,14,29,-i*0.22,ink(P if i<0 else B,a),0.57)
		spark(q,17,6,ink(W,a),-0.24)
		ellipse(O,148,55,ink(P if i<0 else C,a),2.2,-0.37,i*PI/2+6*t,2.8)
	burst(Vector2(0,35),k(t,0.28,1),P,14,112,0.74)


func _podium(t: float) -> void:
	var a := env(t,0.044,0.68)
	var f := out3(t/0.62)
	var p := Vector2(0,69-93*f)
	_slab(p,106,51,-0.07,ink(B,a),0.22)
	disc(p-Vector2(61,0),29,ink(P,a),0.52)
	label(p-Vector2(61,0),"#1",29,ink(W,a))
	for j in 3:
		var q := p+Vector2(-12,17*j-19)
		seg(q,q+Vector2((84-12*j)*out3(k(t,j*0.11,0.44+j*0.12)),0),ink(Y if j==0 else MINT if j==1 else V,a),8,0.55)
	var crown := p-Vector2(61,31)
	var edges := PackedVector2Array([crown+Vector2(-19,0),crown+Vector2(-25,-23),crown+Vector2(-9,-10),crown+Vector2(0,-33),crown+Vector2(12,-10),crown+Vector2(29,-26),crown+Vector2(22,0)])
	poly(edges,ink(Y,a*f))
	spark(crown-Vector2(0,34),20,11,ink(W,a),0.48)
	for i in 8:
		var q := Vector2(29*i-102,76)
		seg(q,q-Vector2(0,(i+2)*4*f),ink(C,a),9,0.47)


func _laurel(t: float) -> void:
	var a := env(t,0.061,0.71)
	var f := out3(t)
	halo(O,139,ink(GOLD,a*0.69))
	for i: int in [-1,1]:
		var base := Vector2(0,91)
		var crest := Vector2(i*61,-82)
		var ctl := Vector2(i*139,47)
		trail(base,ctl,crest,f,ink(Y,a),4,1.0)
		for j in 7:
			var u := (j+1)/8.0
			var q := quad(base,ctl,crest,u)
			var h := k(f,u-0.17,u+0.12)
			_petal(q,-PI/2+i*(0.67-u*1.1),25*h,ink(GOLD,a))
			_petal(q,-PI/2+i*(1.63-u*1.1),18*h,ink(Y,a))
		for j in 5:
			_petal(crest,j*TAU/5+t,16*f,ink(Y,a))
		spark(crest,14,7,ink(W,a),t)
	label(O,"S",73,ink(Y,a))
	spark(Vector2(31,-26),24,11,ink(W,a),0.21)
	diamond(Vector2(0,88),11,ink(W,a),0,2.5)

# Cost numbers are reels, never a claim about a card's final randomized value.
func _roulette(t: float) -> void:
	var a := env(t,0.038,0.72)
	var f := out3(k(t,0.04,0.87))
	var chart := PackedVector2Array()
	for i in 13:
		var x := i*21-126
		chart.append(Vector2(x,-73+119*f*i/12+15*cos(i*4+6*t)))
	beam(chart,ink(BLOOD,a),4.3,0.88)
	var tip := chart[-1]
	beam([tip-Vector2(19,7),tip,tip-Vector2(8,19)],ink(W,a),2.1)
	for i in 3:
		var u := k(t,i*0.087,0.58+i*0.1)
		var q := Vector2(63*i-63,10+23*sin(PI*u+PI*i))
		var hue := Y if i==1 else C if i==0 else P
		_slab(q,23,34,-0.03,ink(hue,a),0.23)
		var digit := (i+floori(out3(u)*6))%3
		label(q,str(digit),37,ink(W,a))
		for sign_y: int in [-1,1]:
			var p := q+Vector2(0,sign_y*44)
			beam([p-Vector2(7,0),p+Vector2(0,sign_y*7),p+Vector2(7,0)],ink(hue,a*0.78),2.5)
	for i: int in [-1,1]:
		var p := Vector2(i*105,64*out3(t))
		_petal(p,-1.56,27,ink(C,a))
		disc(p,7.3,ink(C,a),0.55)


func _farewell(t: float) -> void:
	var a := env(t,0.072,0.67)
	var f := out3(t)
	var p := Vector2(0,8+9*cos(PI*t))
	disc(p,61,ink(P,a*0.88),0.63)
	ring(p,61,ink(W,a),4,0,TAU,0.62)
	for i in 3:
		var rad := 62+48*k(t,0.13*i,0.69+0.13*i)
		ring(p,rad,ink(P,a*0.62),1.7,t*3+i,4.9,0.61)
	_heart(p,23+7*sin(t*PI),ink(W,a))
	for j in 8:
		var s := fmod(t+j*0.31,1.0)
		var q := Vector2((88+26*cos(j))*(-1 if j%2 else 1),88-188*s)
		var alpha := a*sin(s*PI)
		seg(q-Vector2(8,0),q+Vector2(8,0),ink(MINT,alpha),4,0.79)
		seg(q-Vector2(0,8),q+Vector2(0,8),ink(MINT,alpha),4,0.79)
	spark(p+v(-0.48-f*0.36,61),26,11,ink(W,a),0.21)


func _pinwheel(t: float) -> void:
	var a := env(t,0.075,0.65)
	var f := out3(t)
	var radius := 91*f
	disc(O,radius+5,ink(DARK,a*0.81))
	ring(O,radius+5,ink(TEAL,a),2.1,0,TAU,0.71)
	for j in 6:
		var pts := PackedVector2Array()
		var angle := j*TAU/6+4.1*t
		for i in 18:
			var u := i/17.0
			pts.append(v(angle+1.61*u,5+radius*0.83*u))
		ribbon(pts,ink(C if j%2==0 else TEAL,a),24*f,1.1)
		beam(pts,ink(ICE_COLOR,a*0.69),1.4)
		var q := v(angle+1.61,radius+12)
		spark(q,10,5,ink(C,a),angle)
	ring(O,116,ink(P,a),2.1,t*8,3.86,0.72)
	ellipse(O,138,38,ink(MINT,a*0.79),2.6,-0.34,TAU*t,4.72)
	disc(O,8,ink(W,a),0.71)


func _mirror(t: float) -> void:
	var a := env(t,0.032,0.66)
	var f := out3(k(t,0.03,0.68))
	haze(O,153,96,ink(BLOOD,a*0.44))
	for i: int in [-1,1]:
		var p := Vector2(i*39*f,7*i)
		var hue := BLOOD if i==1 else V
		_slab(p,31,50,0.23*i,ink(hue,a))
		for j: int in [-1,1]:
			var shift := Vector2(17,25*j)
			seg(p-shift,p+shift,ink(hue,a),8,0.89)
			seg(p-shift,p+shift,ink(W,a),2.0)
		var echo := p+Vector2(i*34*f,0)
		beam([echo+Vector2(0,-49),echo+Vector2(i*23,0),echo+Vector2(0,49)],ink(hue,a),3.6,0.64)
	var crack := PackedVector2Array([Vector2(14,-114),Vector2(-7,-58),Vector2(4,-45),Vector2(-11,-9),Vector2(6,-2),Vector2(-9,28),Vector2(6,46),Vector2(-12,104)])
	beam(crack,ink(BLOOD,a),6.2,0.81)
	beam(crack,ink(W,a),1.8)
	for i in 12:
		var q := v(i*TAU/12,102*f)
		diamond(q,3+i%4,ink(W,a),t*3+i)


func _wings(t: float) -> void:
	var a := env(t,0.074,0.72)
	var f := out3(k(t,0.02,0.77))
	var p := Vector2(0,-40+59*f)
	haze(p,162,101,ink(ICE_COLOR,a*0.64))
	for i: int in [-1,1]:
		for j in 6:
			var spread := 74.0+8.0*j
			var start := p+Vector2(i*(32+j*3),12-j*6)
			var tip := start+Vector2(i*spread*f,-(31+j*8)*f+21*sin(4*t))
			var ctrl := start+Vector2(i*spread*0.73*f,14-j*4)
			var pts := PackedVector2Array()
			for h in 14:
				pts.append(quad(tip,ctrl,start,h/13.0))
			ribbon(pts,ink(W if j%2 else C,a),13)
		ring(p+Vector2(i*83,-71),30,ink(LIME if i<0 else Y,a),4.5,2.5*t,5.32,0.74)
	disc(p,47,ink(B,a*0.73),0.69)
	ring(p,49,ink(W,a),2.7)
	label(p,"222",34,ink(W,a))
	var floor_y := 83.0
	seg(Vector2(-139,floor_y),Vector2(139,floor_y),ink(FLAME,a),4.2,0.98)
	for i in 3:
		var q := Vector2(i*33-33,floor_y-14)
		beam([q-Vector2(9,6),q+Vector2(0,3),q+Vector2(9,-6)],ink(Y,a),3)
	burst(Vector2(0,floor_y),k(t,0.26,1),Y,11,89)


func _zenith(t: float, light: bool) -> void:
	var a := env(t,0.073,0.73)
	haze(O,171,96,ink(B,a*0.52))
	for i in 27:
		var x := i*10-130
		var s := k(t,0.006*absf(x)/5,0.61+0.009*(i%6))
		var h := (33+29*cos(i*1.34)+18*sin(i*3.12)+54*absf(x)/130)*out3(s)
		h = maxf(4,h)
		var da := Vector2(x,-108)
		var tip := da+Vector2(0,h)
		poly([da-Vector2(4,0),da+Vector2(4,0),tip],ink(B,a*0.81))
		seg(da,tip,ink(C,a*(0.54 if i%3 else 0.95)),1.7,0.58)
		seg(Vector2(x,97),Vector2(x,97-h*0.49),ink(B,a*0.72),3.4,0.73)
		if i%4==1:
			spark(tip,6,15,ink(ICE_COLOR,a),0.06)
	# A contract has three possible rewards. No current payout is implied.
	var values := [7,27,72] if light else [7,72,727]
	for i in 3:
		var f := out3(k(t,0.12+0.07*i,0.6+0.1*i))
		var q := Vector2((i-1)*60,27-29*f+absf(i-1)*9)
		diamond(q,29,ink(B,a*f),0.03,2.4)
		label(q,str(values[i]),18,ink(W,a*f))
		halo(q,48,ink(B,a*0.39))


func _singularity(t: float, light: bool) -> void:
	var a := env(t,0.04,0.72)
	var f := smoothstep(0.03,0.78,t)
	var angle := -0.24
	halo(O,168,ink(V,a*0.78))
	for j in 3:
		var pts := PackedVector2Array()
		for i in 40:
			var u := i/39.0
			var ang := j*TAU/3+u*5.7+4*t
			var rad := 151-112*u
			var p := Vector2(rad*cos(ang),rad*sin(ang)*0.51).rotated(angle)
			pts.append(p)
			if i%4==0:
				disc(p+v(i*3.9,11*sin(j+i*1.44)),2.3,ink(W,a),0.81)
		ribbon(pts,ink(FLAME if j==0 else V if j==1 else B,a),8.1,0.8)
		beam(pts,ink(W,a*0.79),1.5,0.52)
	disc(O,37+8*f,ink(Color.BLACK,a))
	ring(O,38+8*f,ink(Y,a),3.4,0,TAU,0.9)
	ellipse(O,124,22,ink(FLAME,a),6,angle,0.0,PI)
	ellipse(O,125,22,ink(W,a),2.1,angle,0.0,PI)
	for i in (2 if light else 3):
		var q := v(1.07+i*2.11-1.7*t,132-23*f)
		_slab(q,11,15,1.37-1.87*t+i,ink(ICE_COLOR,a))
		diamond(q,5,ink(Y,a))
	spark(v(-0.21,45),29,7,ink(W,a),angle)


func _clover(t: float) -> void:
	var a := env(t,0.061,0.71)
	var f := out3(t/0.69)
	var p := Vector2(0,-19)
	haze(p,144,122,ink(LIME,a*0.41))
	for i: int in [-1,1]:
		seg(Vector2(i*104,-98),Vector2(i*104,88),ink(Y,a*0.58),4)
		seg(Vector2(-119,i*84),Vector2(119,i*84),ink(ICE_COLOR,a*0.53),4)
		_slab(Vector2(i*76,7),16,22,i*0.21,ink(MINT,a*0.74))
		_slab(Vector2(i*86,7),16,22,i*0.21,ink(W,a*0.76))
	var stem := PackedVector2Array()
	for j in 15:
		stem.append(quad(p,Vector2(47,21),Vector2(-3,93),j/14.0))
	beam(stem,ink(MINT,a),4,0.52)
	for j in 4:
		var rot := j*PI/2+0.63-0.44*f
		var q := p-v(rot+PI/2,27*f)
		_heart(q,21*f,ink(MINT if j%2 else LIME,a),rot)
	disc(p,6,ink(Y,a),0.87)
	# The falling pink petal foreshadows the deadline without displaying a fake turn count.
	var q := quad(Vector2(8,-88),Vector2(98,-32),Vector2(42,89),t)
	_petal(q,5*t,21,ink(P,a))
	ring(p,66,ink(BLOOD,a),2.8,-PI/2,TAU*(1.0-t),0.66)


func _tremor(t: float) -> void:
	var a := env(t,0.036,0.69)
	var q := Vector2(0,28)
	haze(q,174,84,ink(P,a*0.71))
	_slab(q,104,18,0,ink(P,a),0.22)
	for j in 4:
		var f := k(t,0.11*j,0.62+0.11*j)
		var radius := 136*out3(f)
		ellipse(q,radius,0.26*radius,ink(Y if j%2==0 else P,a*sin(PI*f)),4.1)
		spark(q,43,16,ink(W,a*sin(PI*f)),0.31)
	for i: int in [-1,1]:
		var hand := q+Vector2(i*77,-115)
		var contact := q+Vector2(i*21,-absf(sin(t*PI*7+i*0.73))*25)
		seg(hand,contact,ink(P,a),11,0.77)
		seg(hand,contact,ink(W,a),3.1)
		spark(contact,16,19,ink(Y,a),t*4)
		var pts := PackedVector2Array()
		for j in 25:
			var u := j/24.0
			pts.append(q+Vector2(i*(21+124*u),39+31*sin(j*1.36-21*t)*(1-u)))
		beam(pts,ink(Y,a),2.4,0.59)
		var p := q+Vector2(i*62,-33)
		beam([p+Vector2(-11,7),p+Vector2(0,-8),p+Vector2(11,7)],ink(ICE_COLOR,a),3.1,0.72)
		beam([p+Vector2(-11,-8),p+Vector2(0,-23),p+Vector2(11,-8)],ink(ICE_COLOR,a),3.1,0.72)

