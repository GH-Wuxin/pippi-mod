extends "res://Pippi/scenes/vfx/folio/brush.gd"
## 12/13 illustrations. beat is a zero-based, observed impact, never a prediction.
## bit 0: upgraded, 1: combo < 100, 2: Light, 3: auto/replay,
## bit 4: affordable offset shift, bits 5–6: other retained cards (at most two).
## bit 10: actual Hit Sound block or Muscle Memory BPM granted, not a second acquisition.
const RED := Color("ff3247")
const MINT := Color("58ffc5")
const ORANGE := Color("ff8239")
const ICE := Color("aceaff")
const DARK := Color("11142a")


func paint(id: String, t: float, src: Vector2, beats: int, flags: int) -> void:
	if t <= 0.0 or t >= 1.0:
		return
	var up := (flags & 1) != 0
	var manual := (flags & 8) == 0
	match id:
		"snap_stop":
			var shield := float((flags>>12)&63)
			if shield>0:
				var edge := Vector2(0,43)
				for j in 3:
					ring(edge,32+shield+j*8,ink(ICE,env(t)*(1.0-0.15*j)),3.6,PI*0.94,PI*1.12,0.5)
			_snap(t,src)
		"accelerando": _redline(t)
		"off_beat": _missed(t,up)
		"follow_points": _summits(t,src)
		"double_note": _festival(t,beats,(flags & 2) != 0)
		"cross_screen": _sweep(t,src)
		"kiai_time": _arena(t,up)
		"slider_tick": _river(t)
		"pen_lift": _reflection(t)
		"grip_tape": _wrap(t)
		"count_in": _ready(t,up)
		"tempo_brake": _vinyl(t)
		"hit_window": _window(t,manual,up)
		"guide_ring": _bend(t,src,up)
		"new_combo": _reset(t,(flags & 2) != 0)
		"chord_snap": _chord(t,beats)
		"reupload": _upload(t,beats,(flags>>12)&63)
		"slider_tail": _catch(t,src,mini(2,(flags >> 5) & 3))
		"map_editor":
			if flags & 1024:
				diamond(O,58*out3(t),ink(Y,env(t)),0.12,3)
				label(O,"+",55,ink(W,env(t)))
			else: _editor(t,manual)
		"offset_shift": _calibrate(t,(flags & 16) != 0)
		"sight_read": _read(t,manual)
		"practice_loop": _loop(t,manual)
		"score_push": _promotion(t)
		"hit_sound": _gong(t,src,(flags & 1024) != 0)
		"muscle_memory": _echo(t,(flags & 1024) != 0)


func _tile(p: Vector2, x: float, y: float, rot: float, tint: Color) -> void:
	var dx := v(rot,x)
	var dy := v(rot+PI/2.0,y)
	var a := p-dx-dy
	var b := p+dx-dy
	var d := p+dx+dy
	var e := p-dx+dy
	poly([a,b,d,e],ink(D,tint.a*0.78))
	poly([a,b,p+dx,p-dx],ink(tint,0.28))
	beam([a,b,d,e,a],tint,1.6,0.44)
	diamond(p,minf(x,y)*0.52,tint,rot,1.4)


func _nib(p: Vector2, angle: float, length: float, col: Color) -> void:
	var axis := v(angle,1)
	var side := axis.orthogonal()
	var head := p+axis*15.0
	var tail := p+axis*length
	seg(head,tail,ink(DARK,col.a),12.0)
	seg(head+side*4.2,tail+side*4.2,col,1.4,0.2)
	seg(head-side*4.2,tail-side*4.2,ink(col,0.54),1.4)
	poly([p,head+side*5.4,head-side*5.4],col)
	seg(p,head-side*1.4,ink(D,col.a),1.8)
	seg(head+side*5.5,head-side*5.5,ink(W,col.a),1.5)
	disc(tail,5.5,col)


func _key(p: Vector2, size: float, col: Color, press: float) -> void:
	var x := Vector2(size,0)
	var y := Vector2(0,size*0.47)
	var u := p+y*0.86*press
	var l := u-x+y
	var r := u+x+y
	var b := p+y*2.1
	poly([l,r,b+x,b-x],ink(D,col.a))
	poly([u-x*0.76-y,u+x*0.76-y,r,l],ink(col,0.65))
	beam([u-x*0.76-y,u+x*0.76-y,r,l,u-x*0.76-y],col,1.9,0.72)
	seg(b-x,b+x,col,2.1,press)
	seg(l,r,ink(W,col.a*press),2.2,0.7)
	haze(b,size*1.74,size*0.63,ink(col,0.69*press))


# Brake a stroke at the contact plane; the initial splash folds back into a guard.
func _snap(t: float, src: Vector2) -> void:
	var a := env(t,0.04,0.71)
	var from := src.normalized()*178.0 if src.length() > 50 else Vector2(-175,-24)
	var at := Vector2(0,30)
	var stop := out3(t/0.26)
	var point := (at+from).lerp(at,stop)
	haze(at,181,29,ink(C,a*0.76))
	# Compression glints hug the contact plane; the blue wake rebounds upward.
	for j in 7:
		var flare := k(t,j*0.021,0.52+j*0.047)
		var surf := at+Vector2(-21*j,10+3*(j%2))
		seg(surf-Vector2(43*flare,0),surf,ink(ICE,a*sin(PI*flare)),1.6,0.56)
	haze(at+Vector2(53,-62),83,95,ink(B,a*0.38))
	for i in 4:
		var q := point+Vector2(0, i*3-3)
		seg(q+from*(1.0-t)*(0.91-i*0.12),q,ink(ICE,a*(0.76-i*0.12)),2+i,0.62)
	_nib(point,-1.97+0.58*stop-0.65*k(t,0.39,0.91),92,ink(Y,a))
	var f := k(t,0.13,0.94)
	for i in 3:
		var arc := PackedVector2Array()
		for j in 18:
			var u := j/17.0
			arc.append(quad(at,at+Vector2(137-i*15,-21-i*7),at+Vector2(16,-141+i*15),u*out3(f)))
		ribbon(arc,ink(C.lerp(W,i/3.0),a),7.8,1.9)
		beam(arc,ink(W,a*0.72),1.2,0.66)
		for j in 3:
			var p := arc[14+j]+Vector2(j*12-9,-24*f+38*f*f)
			disc(p,2.2+i,ink(ICE,a),0.97)
	burst(at,f,ICE,12,79,0.4)


# Rail crossings: wide blue timing gaps are squeezed into red headway.
func _redline(t: float) -> void:
	var a := env(t,0.035,0.68)
	var p := Vector2(-24,4)
	var move := 33.0*(1.0-out3(t/0.37))
	seg(p-Vector2(0,123),p+Vector2(0,89),ink(RED,a),4,1.0)
	disc(p-Vector2(0,88),22,ink(DARK,a))
	disc(p-Vector2(0,88),13,ink(RED,a),1.3)
	spark(p-Vector2(0,88),38,8,ink(Y,a*0.85))
	seg(Vector2(-155,13),Vector2(160,13),ink(W,a*0.84),1.8)
	for i in range(-2,7):
		var x := p.x+(i*(57.0 if i < 0 else 26.0))+move
		var f := a*k(t,0.045*i,0.14+0.045*i)
		seg(Vector2(x,12),Vector2(x,38),ink(W,f),1.8)
		note(Vector2(x,-7),12.0 if i != 0 else 17.0,ink(B if i<0 else RED,f),i+4 if i<0 else i+1)
	var tip := Vector2(lerpf(-166,176,out3(k(t,0.04,0.91))),65)
	for j in 5:
		var y := Vector2(0,5*j)
		seg(tip+y-Vector2(112+j*14,0),tip+y,ink(ORANGE.lerp(W,j/5.0),a),3.8,0.46)
	beam([tip-Vector2(44,14),tip+Vector2(18,17),tip+Vector2(-63,23)],ink(W,a),3.0,0.83)
	burst(p,k(t,0.15,0.89),RED,9,118)


# The two keys disagree by one subdivision. The split hit circle buckles sideways.
func _missed(t: float, up: bool) -> void:
	var a := env(t,0.056,0.7)
	var late := k(t,0.18,0.48)
	var p := Vector2(-19, -37)
	haze(O,169,117,ink(RED,0.49*a))
	_key(Vector2(-40,32),36,ink(C,a*0.79),sin(PI*k(t,0,0.43)))
	_key(Vector2(40,32),36,ink(RED,a),sin(PI*k(t,0.21,0.92)))
	for i: int in [-1,1]:
		var q := p+Vector2(i*late*11,i*late*15)
		ring(q,33,ink(W,a),2.4,PI/2*i,PI,0.85)
		ring(q,37+23*(1.0-late),ink(RED,a),3.8,PI/2*i,PI)
		beam([q+Vector2(-5,-14),q+Vector2(3,-20),q+Vector2(3,15)],ink(W,0.69*a),4)
	var d := Vector2(117,-37)*out3(late)
	seg(p-d,p+d,ink(Y,a),2.9,1.0)
	for i in (2 if up else 1):
		var q := Vector2(82+i*23,-44+i*12)
		beam([q-Vector2(9,31),q+Vector2(4,-11),q-Vector2(8,5),q+Vector2(8,14)],ink(Y,a*late),3.6,1.0)
	burst(p, k(t,0.2,1),RED,8,104,0.8)


func _summits(t: float, src: Vector2) -> void:
	var a := env(t,0.03,0.66)
	var dst := Vector2(23,-25)
	var first := dst + (src.normalized()*161 if src.length()>80 else Vector2(-155,0)) + Vector2(0,48)
	for p: Vector2 in [first,dst]:
		for j in 3:
			var h := p+Vector2(13*(j-1),26+18*absf(j-1))
			poly([h-Vector2(7,0),h+Vector2(7,0),h+Vector2(18,83),h+Vector2(-16,66)],ink(B,a*0.39))
			seg(h-Vector2(7,0),h+Vector2(7,0),ink(Y,a),3.0)
		haze(p+Vector2(0,82),88,29,ink(ICE,a*0.51))
	var track := (dst-first).normalized()
	for i in 8:
		var f := a*env(k(t,i*0.042,0.66+i*0.041),0.15,0.62)
		var p := first.lerp(dst,0.21+i*0.081)
		var norm := track.orthogonal()*4
		beam([p-track*5+norm,p,p-track*5-norm],ink(W,f),2.2,1)
	note(first,20,ink(ORANGE,a*(1.0-k(t,0.25,0.63))),1)
	note(dst,23,ink(Y,a),2,(1.0-k(t,0.04,0.51))*26)
	trail(first,(first+dst)*0.5,dst,k(t,0,0.51)*1.05,ink(W,a),6)
	var f := k(t,0.42,1)
	trail(dst,Vector2(43,106),first+Vector2(-15,80),f,ink(C,a),4)
	_tile(quad(dst,Vector2(43,106),first+Vector2(-15,80),f),10,14,0.23-f,ink(W,a*f))
	burst(dst,f,Y,12,91)


# Only the actual second hit lights lantern two; there is no fabricated damage beat.
func _festival(t: float, beats: int, pair: bool) -> void:
	var a := env(t,0.045,0.67)
	var p := Vector2(0,-9) if not pair else Vector2(41 if beats>0 else -39,-7 if beats==0 else -33)
	for i: int in [-1,1]:
		var q := Vector2(i*106,-88+12*sin(t*5+i))
		seg(q-Vector2(0,34),q,ink(Y,a),1.7)
		haze(q,53,58,ink(ORANGE,a*0.92))
		seg(q-Vector2(0,12),q+Vector2(0,12),ink(RED,a),23.0)
		ellipse(q,12,16,ink(Y,a),2.1)
		seg(q+Vector2(0,16),q+Vector2(0,32),ink(RED,a),3.5)
	var f := out3(t)
	for i in 9:
		var angle := TAU*i/9
		var vel := v(angle,143+14*sin(2.1*i))
		var base := p+v(angle,27)
		trail(base,p+vel*0.82-Vector2(0,40),p+vel+Vector2(0,62),f*1.27,ink(ORANGE,a),4.2,0.66)
	for i in 22:
		var ang := TAU*i/22
		var ray := v(ang,94+cos(i*2)*24)
		var q := p+ray*f+Vector2(0,44*t*t)
		var back := p+ray*(f-0.26*(1.0-t))+Vector2(0,30*t*t)
		seg(back,q,ink(ORANGE if i%2 else Y,a),2.1,0.6)
		disc(q,2.4,ink(W,a),0.81)
	note(p,30.0-6.0*t,ink(P,a),2 if beats>0 else 1,34*maxf(0,1-3*t))
	if beats>0:
		beam([p-Vector2(51,-18),p-Vector2(38,-14)],ink(W,a),3,0.7)
		burst(p,k(t,0.08,0.78),W,8,74)


func _sweep(t: float, src: Vector2) -> void:
	var a := env(t,0.035,0.66)
	var side := -1.0 if src.x > 0 else 1.0
	var start := Vector2(-181*side,69)
	var end := Vector2(184*side,-82)
	var control := Vector2(-38*side,-40)
	for i in 4:
		var shift := Vector2(6*i,15*i)
		trail(start+shift,control+shift,end+shift,t*1.61-i*0.052,ink(MINT if i%2 else ICE,a),15-i*2,0.65)
	var f := k(t,0.16,0.94)
	for i in 10:
		var angle := TAU*i/10+0.26
		var q := v(angle,out3(f)*(99+33*sin(i)))+Vector2(0,48*f*f)
		var axis := v(angle+4*f,12)
		var cross := axis.orthogonal()*0.48
		poly([q-axis,q+cross,q+axis,q-cross],ink(Y if i%3 else MINT,a*f*2))
		seg(q-axis,q+axis,ink(W,a*f),1.1)
	burst(O,f,C,11,123,0.44)


# Three nested stage decks ignite from the stylus. The star fan opens before the after-ring.
func _arena(t: float, up: bool) -> void:
	var p := Vector2(0,35)
	var a := env(t,0.03,0.61)
	var f := out3(k(t,0.07,0.92))
	haze(p,223,93,ink(P,a*0.88))
	_nib(p+Vector2(38*(1.0-f),-113*in3(1.0-t*5)), -2.02,99,ink(W,a))
	for j in 4:
		var rad := f*(165-j*27)
		ellipse(p,rad,rad*0.28,ink(P,a*0.7),7.1,t*0.12+j*0.04)
		ellipse(p,rad,rad*0.28,ink(Y,a),2.1,t*0.12+j*0.04)
	for i in 11:
		var ang := -PI*0.96+i*PI*0.092
		var rad := (105+38*float(i%2))*(1.16 if up else 1.0)
		var head := p+v(ang,rad*f)
		var size := (10+6*float(i%2))*a
		seg(p+v(ang,rad*f*t*t),head,ink(P,a),4.0,0.95)
		seg(p+v(ang,rad*f*t*t),head,ink(W,a),1.5)
		var star := PackedVector2Array()
		for j in 10:
			star.append(head+v(ang+TAU*j/10.0+t*(i%3-1),size*(0.47 if j%2 else 1.0)))
		poly(star,ink(Y,a))
		halo(head,size*2.8,ink(ORANGE,a*0.81))
		spark(head,4,8,ink(W,a),ang)
	spark(p,87*(1.0-t),38*(1.0-t),ink(W,a))
	burst(p,k(t,0.27,1.0),Y,18,148)


func _river(t: float) -> void:
	var a := env(t,0.035,0.68)
	var axis := v(-0.39,167)
	var f := smoothstep(0.0,0.88,t)
	var q := axis*(f*2.0-1.0)
	# Maple tips and river caustics remain behind, never crossing the slider head.
	for i in 7:
		var s := (i+0.5)/7
		var leaf := axis*(2.0*s-1.0)+axis.normalized().orthogonal()*(57 if i%2 else -55)
		var shade := MINT if i%3 else Y
		var wind := 1.39*sin(t*3.7+i)
		for j in range(-2,3):
			var end := leaf+v(wind+j*0.62,17-absf(j)*3.7)
			var stem := (end-leaf).orthogonal()*0.21
			var mid := leaf.lerp(end,0.55)
			poly([leaf,mid+stem,end,mid-stem],ink(shade,a*0.81))
		seg(leaf,leaf-v(wind,8),ink(W,a*0.74),1.3)
		haze(leaf+Vector2(9,11),45,11,ink(C,a*0.48))
	seg(-axis,axis,ink(W,a),40)
	seg(-axis,axis,ink(DARK,a),36)
	for i in range(1,8):
		var u := i/8.0
		var p := axis*(2*u-1.0)
		ring(p,4,ink(W,a*(1.0-k(f,u,u+0.12))),1.8)
		var touch := k(f,u-0.04,u+0.25)
		ring(p,26*out3(touch),ink(MINT,a*sin(PI*touch)),2.4)
		if i%2:
			var leaf := p+axis.normalized().orthogonal()*(32+13*sin(i+t*6))
			spark(leaf,14,5,ink(Y,a*0.8),i+t)
	halo(q,49,ink(MINT,a))
	disc(q,15,ink(MINT,a),0.75)
	disc(q-Vector2(4,5),6,ink(W,a*0.82))
	ring(q,33,ink(Y,a),2.5,0,TAU,0.82)

# Dusk reflected in the glass rises in perfect opposition to the lifted pen.
func _reflection(t: float) -> void:
	var a := env(t,0.11,0.65)
	var water := Vector2(-22,2)
	var h := out3(k(t,0.08,0.9))*51
	haze(water,184,39,ink(ORANGE,a*0.62))
	seg(water-Vector2(134,0),water+Vector2(167,0),ink(Y,a),2.0,0.97)
	_nib(water-Vector2(0,h),-0.62,109,ink(Y,a))
	_nib(water+Vector2(0,h),0.62,109,ink(V,a*0.66))
	for j in 3:
		var f := k(t,j*0.13,0.72+j*0.12)
		var radius := out3(f)*127
		ellipse(water,radius,radius*0.19,ink(ICE,a*sin(PI*f)),2.8,-0.03)
		for i: int in [-1,1]:
			var shard := water+Vector2(i*radius*0.72,-h*(0.5+j*0.37))
			diamond(shard,4.5,ink(Y,a),0.55*f)
	spark(water,16+h,6,ink(W,a))


# Each lit band is laid down perpendicular to the barrel. The last overwrap seals it.
func _wrap(t: float) -> void:
	var a := env(t,0.06,0.73)
	var dir := v(-0.43,1)
	var cross := dir.orthogonal()
	var tip := -dir*116
	_nib(tip,-0.43,226,ink(MINT,a))
	seg(-dir*68,dir*86,ink(DARK,a),36)
	for i in 8:
		var s := k(t,i*0.061,0.23+i*0.064)
		if s <= 0.001:
			continue
		var p := dir*(-61.0+i*17)
		var lo := p-cross*21-dir*7
		var hi := lo+(cross*42+dir*14)*out3(s)
		var hue := P.lerp(Color("ffadc5"),0.26+0.17*cos(i))
		seg(lo,hi,ink(hue,a),15.4)
		seg(lo-dir*6,hi-dir*6,ink(W,a*0.59),1.6)
		seg(lo+dir*6,hi+dir*6,ink(RED,a*0.72),1.4)
	var spool := k(t,0.025,0.69)
	var pay := dir*(-67+132*spool)+cross*16*sin(8*PI*spool)
	var roll := dir*(-45+152*spool)-cross*(54+8*cos(8*PI*spool))
	var fade := a*(1.0-k(t,0.51,0.77))
	seg(pay,roll,ink(P,fade),14)
	seg(pay-dir*5,roll-dir*5,ink(W,fade*0.62),1.55)
	ring(roll,19,ink(P,fade),11,0,TAU,0.63)
	ring(roll,13,ink(W,fade),2.2)
	ring(roll,24,ink(W,fade),2.1,8*PI*spool,1.6)
	spark(roll+v(8*PI*spool,18),12,6,ink(W,fade))
	var f := out3(k(t,0.44,0.78))
	var apex := Vector2(0,76)
	for i: int in [-1,1]:
		beam([apex,apex+Vector2(55*i,-32)*f,apex+Vector2(68*i,-108)*f,apex+Vector2(0,-146)*f],ink(MINT,a*f),2.8,1.0)
	spark(apex,30*f,20*f,ink(W,a*f))


func _ready(t: float, up: bool) -> void:
	var a := env(t,0.038,0.69)
	var f := k(t,0.22,0.64)
	for i: int in [-1,1]:
		_key(Vector2(i*40,43),34,ink(V if i<0 else B,a),0.69+sin(PI*f)*0.31)
	haze(Vector2(-34,-17),118,97,ink(V,a*0.73))
	var at := Vector2(-27,-26+14*out3(t*3))
	label(at,"1",104,ink(W,a))
	for j in range(1,5):
		var angle := -1.7+j*0.32
		tick(at,48+6*j,angle,15+k(t,0.04,0.37)*21,ink(Y,a*k(t,0.028*j,0.16*j)),3.2)
	for i in (2 if up else 1):
		var q := Vector2(73+i*23,25-74*out3(f)+i*9)
		_tile(q,16,23,0.15+i*0.27,ink(ICE,a*f))
		beam([q+Vector2(-9,-31),q+Vector2(0,-39),q+Vector2(9,-31)],ink(W,a*f),2.3,0.8)


func _vinyl(t: float) -> void:
	var a := env(t,0.06,0.72)
	var q := Vector2(-12,5)
	# Integrated deceleration: the record stops but its last coloured groove coasts on.
	var spin := 7.2*out3(t/0.69)
	disc(q,91,ink(DARK,a*0.81))
	ring(q,94,ink(B,a),2.3,0,TAU,0.91)
	for i in 15:
		var r := 34+i*3.94
		ring(q,r,ink(ICE,a*0.21),1)
		for j in 2:
			var angle := spin+PI*j+sin(i*3)*0.2
			ring(q,r,ink(C if j==0 else ORANGE,a*(0.37+0.43*sin(i+0.8))),2.8,angle,0.91)
	disc(q,27,ink(ORANGE,a),0.53)
	disc(q,5.4,ink(D,a))
	disc(q,2.3,ink(W,a))
	var pin := Vector2(99,-75)
	var needle := pin+v(2.73-out3(t*2)*0.75,87)
	seg(pin,needle,ink(W,a),4,0.4)
	disc(pin,11,ink(B,a),0.63)
	seg(needle,needle+Vector2(-10,5),ink(Y,a),9)
	for i in 3:
		var g := k(t,i*0.09,0.71+i*0.09)
		var at := Vector2(-96-i*12,13+45*out3(g))
		beam([at+Vector2(-12,-9),at,at+Vector2(12,-9)],ink(C,a*sin(PI*g)),3.1,0.86)
	spark(needle,21,6,ink(Y,a*env(k(t,0.35,1))))


func _window(t: float, manual: bool, up: bool) -> void:
	var a := env(t,0.048,0.71)
	var f := out3(k(t,0.02,0.55))
	var q := Vector2(0,-9)
	haze(q,209,69,ink(B,a*0.56))
	for j in 5:
		var dot := Vector2(j*53-106,-72+6*sin(2.1*j))
		haze(dot,34,19,ink(C if j<3 else ORANGE,a*0.71))
		disc(dot,3.9,ink(W,a*0.74),0.74)
	seg(q-Vector2(153,0),q+Vector2(153,0),ink(DARK,0.91*a),33.0)
	seg(q-Vector2(149,0),q+Vector2(149,0),ink(W,a*0.82),23.5)
	for i: int in [-1,1]:
		seg(q,q+Vector2(i*147,0),ink(Y,a),20)
		seg(q,q+Vector2(i*102,0),ink(MINT,a),20)
		seg(q,q+Vector2(i*50,0),ink(C,a),20,0.44)
	for j in range(-13,14):
		var x := float(j)*(11.5-4.7*f)+sin(3.4*j)*(1-f)*10
		var h := 13.0+11*absf(cos(j*4.2))
		seg(q+Vector2(x,-h),q+Vector2(x,h),ink(DARK,a*0.58),2.6)
		seg(q+Vector2(x,-h),q+Vector2(x,h),ink(W,a*(0.48 if j%3 else 0.91)),1.6)
	var arrow := q+Vector2(136*(1.0-f),-29)
	poly([arrow+Vector2(-10,-11),arrow+Vector2(10,-11),arrow],ink(W,a))
	seg(arrow,arrow+Vector2(0,54),ink(W,a),2.4,0.91)
	var count := 5 if up else 4
	for i in count:
		var u := k(t,0.17+i*0.057,0.59+i*0.057)
		var offset := i-(count-1)*0.5
		var p := q+Vector2(offset*45,60+absf(offset)*4)*out3(u)
		_tile(p,13,18,offset*0.12,ink(ICE if i!=1 or not manual else Y,u*a))
		if i==1 and manual:
			ring(p,24,ink(Y,u*a),2,-2.1,4.2,0.98)


# The follow circle traverses a U turn. A second fan curls back toward the source.
func _bend(t: float, src: Vector2, up: bool) -> void:
	var a := env(t,0.065,0.71)
	var path := PackedVector2Array()
	for i in 33:
		path.append(quad(Vector2(-108,-83),Vector2(212,9),Vector2(-109,84),i/32.0))
	beam(path,ink(ICE,a),39)
	beam(path,ink(DARK,a),34)
	var f := smoothstep(0.0,0.85,t)
	var q := path[roundi(32*f)]
	disc(q,15,ink(B,a),0.9)
	disc(q-Vector2(0,6),7,ink(ICE,a*0.76))
	ring(q,40,ink(Y,a),3.4,0,TAU,0.97)
	for i: int in [-1,1]:
		var d := Vector2(120,26*i)
		beam([d+Vector2(10,-11),d,d+Vector2(10,11)],ink(P,a),4,0.78)
		if up:
			beam([d+Vector2(24,-11),d+Vector2(14,0),d+Vector2(24,11)],ink(Y,a),2.8,0.7)
	var end := src.normalized()*166 if src.length()>20 else Vector2(-155,-7)
	trail(path[24],Vector2(-92,68),end,k(t,0.48,1),ink(C,a),9)
	ring(end,41,ink(C,a*f),3.4,-1.13,2.26,0.6)


func _reset(t: float, low: bool) -> void:
	var a := env(t,0.034,0.73)
	var f := out3(k(t,0.08,0.66))
	for i in 2:
		var old := Vector2(-84+30*i,33-44*i)-Vector2(39,-6)*f
		note(old,20,ink(B,a*(1.0-0.93*f)),7+i)
	for j: int in [-1,1]:
		var from := Vector2(-142,20*j)
		var dest := Vector2(146,-27*j)
		trail(from,Vector2(5,j*151),dest,t*1.29,ink(P,a),12,0.66)
	var q := Vector2(27,-18)
	note(q,26+9*f,ink(P,a),1,(1.0-f)*45)
	burst(q,k(t,0.15,0.91),P,13,109,0.5)
	if low:
		for i in 3:
			var p := q + Vector2(50+i*19,16-39*f)
			beam([p+Vector2(-8,-13),p+Vector2(6,0),p+Vector2(-8,13)],ink(Y,a*f),3,0.96)

# Both fingers depress together; observed bonus strikes extend out to purple lanes.
func _chord(t: float, beats: int) -> void:
	var a := env(t,0.032,0.69)
	var press := sin(PI*k(t,0.03,0.96))
	haze(Vector2(0,51),178,53,ink(C,a*0.68))
	for i: int in [-2,-1,1,2]:
		var extra := absi(i) == 2
		var live := not extra or beats >= (2 if i<0 else 3)
		var hue := (V if extra else (MINT if i<0 else C))
		var x := signf(i)*(80.0 if extra else 27.0)
		var q := Vector2(x,27)
		var visible := a*(1.0 if live else 0.18)
		seg(q+Vector2(21,0),Vector2(x*0.66+15,-119),ink(hue,visible*0.73),2.3,0.87)
		poly([q-Vector2(24,0),q+Vector2(24,0),Vector2(x*0.66+16,-119),Vector2(x*0.66-16,-119)],ink(hue,visible*0.17))
		_key(q,24,ink(hue,visible),press if live else 0.0)
		if live:
			var pos := q.lerp(Vector2(x*0.66,-119),1.0-out3(k(t,0.02,0.53)))
			var pos2 := q.lerp(Vector2(x*0.66,-119),1.0-smoothstep(0.22,0.81,t))
			seg(pos2-Vector2(15,0),pos2+Vector2(15,0),ink(hue,a),4.5,0.91)
			seg(pos-Vector2(18,0),pos+Vector2(18,0),ink(W,a),5.8,1.0)
			spark(q+Vector2(0,18),19,31,ink(hue,a*press))
	var target := Vector2(27 if beats%2 else -27,55)
	burst(target,k(t,0.2,1),Y if beats > 1 else C,9,86,beats*0.76)


func _upload(t: float, beats: int, total: int) -> void:
	var a := env(t,0.05,0.75)
	var f := out3(t/0.59)
	var p := Vector2(0,63)
	var slot := clampi(ceili(4.0*(beats+1)/total)-1,0,3) if total>0 else clampi(beats,0,3)
	haze(p,158,46,ink(MINT,a*0.78))
	seg(p-Vector2(106,0),p+Vector2(106,0),ink(DARK,a),21)
	for i in 4:
		var q := p+Vector2(i*51-76,0)
		seg(q-Vector2(22,0),q+Vector2(22,0),ink(MINT,(1.0 if i<=slot else 0.16)*a),9,0.74)
	var q := p.lerp(Vector2(0,-48),f)
	for j: int in [-1,1]:
		trail(p+Vector2(32*j,0),Vector2(j*115,0),q+Vector2(24*j,-23),t*1.27,ink(V,a),7,0.52)
		var eye := q + Vector2(j*15,-18)
		ring(eye,7,ink(MINT,a),3.1,PI,PI,0.76)
	ring(q-Vector2(0,11),43,ink(Y,a),3.3,-PI*1.03,PI*1.06,0.58)
	_tile(q+Vector2(0,23),34,22,sin(t*7)*0.11,ink(ORANGE,a))
	beam([q+Vector2(-12,22),q+Vector2(0,10),q+Vector2(12,22)],ink(Y,a),3.0,1.0)
	seg(q+Vector2(0,10),q+Vector2(0,34),ink(Y,a),3.0)
	for i in slot+1:
		var angle := -2.68+0.65*i
		var at := q+v(angle,76+14*sin(t*4+i))
		_tile(at,9,13,angle+t,ink(V,a))
		burst(at,k(t,0.22,0.99),Y,4,27,angle)


func _catch(t: float, src: Vector2, held: int) -> void:
	var a := env(t,0.032,0.74)
	var axis := src.normalized() if src.length()>20 else Vector2.LEFT
	var q := Vector2(4,3)
	var path := PackedVector2Array()
	for i in 28:
		var u := i/27.0
		path.append(q+axis*(1.0-u)*183+axis.orthogonal()*35*sin(u*TAU))
	beam(path,ink(ICE,a),33,0.35)
	beam(path,ink(DARK,a),28)
	var f := out3(k(t,0.02,0.58))
	var head := path[roundi(27*f)]
	for i: int in [-1,1]:
		ring(q,28+22*f,ink(C,a),4.3,t*3.4+i*PI*0.5,2.47,0.95)
		trail(Vector2(-137,79*i),Vector2(110,134*i),q,t*1.28,ink(C,a),8,0.58)
	disc(head,20,ink(C,a),0.83)
	halo(head,46,ink(W,a*0.84))
	spark(head,29,18,ink(W,a),t*2)
	burst(q,k(t,0.18,0.91),ICE,12,104)
	for i in held:
		var d := k(t,0.21+0.13*i,0.63+0.13*i)
		var arc := axis.angle()+0.76*i-0.35
		var card := q+v(arc,84*out3(d))
		_tile(card,15,21,arc+PI,ink(Y,a*d))
		ring(q,105+i*19,ink(MINT,a*d),5.2,arc-0.54,1.08,1.0)


func _editor(t: float, manual: bool) -> void:
	var a := env(t,0.056,0.72)
	var f := smoothstep(0.09,0.73,t)
	var left := Vector2(-86,36)
	var right := Vector2(89,-24)
	var target := Vector2(-35,-82).lerp(Vector2(35,102),f)
	poly([Vector2(-137,-87),Vector2(137,-87),Vector2(137,89),Vector2(-137,89)],ink(DARK,a*0.71))
	for i in range(-5,6):
		seg(Vector2(i*24,-56),Vector2(i*24,87),ink(B,a*0.26),1.4)
	for i in range(-2,4):
		seg(Vector2(-130,i*24),Vector2(130,i*24),ink(B,a*0.26),1.4)
	var path := PackedVector2Array()
	for i in 27:
		path.push_back(quad(left,target,right,i/26.0))
	beam(path,ink(W,a),25)
	beam(path,ink(B,a),21,0.32)
	beam([left,target,right],ink(Y,a*0.78),1.4)
	note(left,18,ink(MINT,a),1)
	note(right,14,ink(Y,a),2)
	seg(Vector2(-126,-71),Vector2(126,-71),ink(ICE,a),1.9)
	for i in 6:
		disc(Vector2(i*43-108,-71),6,ink(MINT if i<4 else Y,a),0.61)
	seg(Vector2(219*f-109,-87),Vector2(219*f-109,81),ink(RED,a),1.7,0.73)
	diamond(target,7,ink(RED,a))
	if manual:
		poly([target,target+Vector2(7,24),target+Vector2(11,15),target+Vector2(22,14)],ink(W,a))
		spark(target,26,11,ink(Y,a*env(k(t,0.39,1))))


func _calibrate(t: float, paid: bool) -> void:
	var a := env(t,0.052,0.7)
	var q := Vector2(0,10)
	var f := out3(t/0.58)
	var angle := -PI/2.0-(1.0-f)*0.93+sin(21*t)*0.36*(1-f)
	disc(q,74,ink(DARK,a*0.76))
	ring(q,75,ink(Y,a),5,0,TAU,0.64)
	ring(q,65,ink(ORANGE,a),1.8)
	for i in 40:
		tick(q,64,i*TAU/40,-13 if i%5==0 else -6,ink(W,a),2.1 if i%5==0 else 1.3)
	seg(q-Vector2(0,76),q-Vector2(0,94),ink(Y,a),9)
	seg(q-Vector2(14,94),q+Vector2(14,-94),ink(Y,a),6.8,0.62)
	seg(q-v(angle,10),q+v(angle,55),ink(ICE,a),4.2,0.83)
	disc(q,7,ink(Y,a),0.92)
	for sign_x: int in [-1,1]:
		var wave := PackedVector2Array()
		for i in 22:
			var x := sign_x*(77+4*i)
			var amp := 18 if paid else 10
			wave.append(q+Vector2(x,sin(i*1.97-t*13)*amp*(1+sin(i*0.33))))
		beam(wave,ink(C,a),2.1,0.83)
		if paid:
			var p := q+Vector2(sign_x*(80+41*f),-48)
			beam([p+Vector2(sign_x*18,-14),p,p+Vector2(sign_x*18,14)],ink(P,a*f),4.4,0.94)
	if paid:
		ring(q,86+30*f,ink(P,a*f),2.4,t*4,PI*1.37,0.84)
		burst(q-Vector2(0,53),k(t,0.25,1),P,9,85)


func _read(t: float, manual: bool) -> void:
	var a := env(t,0.04,0.61)
	var eye := Vector2(-58,0)
	haze(eye,108,52,ink(MINT,0.57*a))
	for j in 4:
		var edge := eye+Vector2(-36-j*9,-21+4*j)
		seg(edge,edge-Vector2(16,10-j),ink(ICE,a),2,0.5)
	var f := smoothstep(0.05,0.68,t)
	var height := 37*(1-0.84*exp(-pow((t-0.75)/0.068,2)))
	for j: int in [-1,1]:
		var rim := PackedVector2Array()
		for i in 15:
			rim.append(quad(eye-Vector2(68,0),eye+Vector2(0,2*height*j),eye+Vector2(68,-8),i/14.0))
		beam(rim,ink(ICE,a),2.5,0.94)
	var pupil := eye+Vector2(17*f,-7*f)
	disc(pupil,minf(25,height),ink(MINT,a),0.7)
	disc(pupil,minf(14,height*0.52),ink(D,a))
	spark(pupil+Vector2(9,-8),9,14,ink(W,a),0.62)
	for i in 3:
		var q := Vector2(48+i*38,37-i*42)
		var glow := k(t,0.08+i*0.11,0.28+i*0.11)
		seg(pupil,q,ink(C,0.23*a*glow),1.3)
		note(q,16,ink(C,a*(0.32+0.68*glow)),i+2,15*(1.0-glow))
	if manual:
		var slot := Vector2(-26,-73)
		beam([slot+Vector2(-25,5),slot+Vector2(0,-9),slot+Vector2(25,5)],ink(Y,a*f),2.3,0.95)


func _loop(t: float, manual: bool) -> void:
	var a := env(t,0.052,0.71)
	var f := out3(k(t,0.0,0.83))
	for j in range(3,-1,-1):
		var q := Vector2(2*j,7*j-16)
		_tile(q,86,54,-0.13+0.022*j,ink(V if j else ICE,a))
	for i in 4:
		var q := Vector2(-50+31*i,-11+13*(-1 if i%2 else 1))
		note(q,13,ink(P,a),i+1,11*(1.0-k(t,0.1*i,0.24+0.1*i)))
	for i: int in [-1,1]:
		if i<0 and not manual:
			continue
		var ang := PI/2.0*i+3.91*f
		var q := Vector2(130*cos(ang),86*sin(ang))
		ellipse(O,130,86,ink(Y if i<0 else C,a),2.6,0,ang-2.5,2.43)
		_tile(q,12,17,ang,ink(Y if i<0 else C,a))
		beam([q+v(ang-1.1,23),q+v(ang-1.6,33),q+v(ang-2.1,23)],ink(W,a),2.2)


func _promotion(t: float) -> void:
	var a := env(t,0.053,0.69)
	var f := out3(t/0.68)
	var p := Vector2(0,83-116*f+9*sin(t*10)*(1.0-t))
	var x := Vector2(115,0)
	haze(p,199,92,ink(P,a*0.86))
	for i: int in [-1,1]:
		for j in 3:
			var q := p+Vector2(i*(52+j*26),-36)
			seg(q,q+Vector2(i*(16+j*11),-20-12*j)*f,ink(Y,a),4.2,0.82)
	seg(p-x,p+x,ink(D,a),58)
	seg(p-x,p+x,ink(P,a),51,0.46)
	seg(p-x-Vector2(0,23),p+x-Vector2(0,23),ink(Y,a),2)
	label(p-Vector2(47,0),"#727",28,ink(W,a))
	label(p+Vector2(9,0),"S",41,ink(Y,a))
	for i in 3:
		var h := p+Vector2(46+i*20,0)
		beam([h+Vector2(-6,8),h+Vector2(2,-7),h+Vector2(10,8)],ink(Y,a),3.1,0.82)
	var q := p+Vector2(0,67)
	var hex := PackedVector2Array()
	for j in 7:
		hex.append(q+v(PI*j/3.0,23))
	beam(hex,ink(MINT,a*f),3.1,0.82)
	diamond(q,11,ink(W,a*f))
	burst(q,k(t,0.36,1),Y,13,96)

# Acquisition is the engraved bronze cymbal. Only real granted block adds the sound-guard.
func _gong(t: float, src: Vector2, proc: bool) -> void:
	var a := env(t,0.032,0.69)
	var f := out3(t)
	var q := Vector2(0,-3)
	if proc:
		var d := src.normalized() if src.length()>1.0 else Vector2.RIGHT
		var angle := d.angle()
		trail(d*153,d*97+Vector2(0,-33),d*42,t*2.2,ink(Y,a),10,0.49)
		for i in 3:
			var radius := 32+i*18+32*f
			ring(q,radius,ink(C,a*(1.0-0.17*i)),5-i,angle-1.36,2.72,0.91)
		spark(d*71,34,21,ink(W,a),angle)
		burst(d*67,k(t,0.12,1),ICE,11,74)
		return
	var radius := 76+4.7*sin(32*t)*(1-t)
	haze(q,135,121,ink(ORANGE,a*0.46))
	disc(q,radius,ink(DARK,a*0.87))
	ring(q,radius,ink(Y,a),6,0,TAU,0.85)
	ring(q,radius-7,ink(ORANGE,a),3)
	for i in 12:
		var angle := i*TAU/12+sin(t*21)*(1-t)*0.17
		var b := v(angle,47)
		ring(b,15,ink(Y,a),1.9,angle-2.1,PI*1.39)
		spark(v(angle,60),5.4,2.5,ink(ORANGE,a),angle)
	disc(q,28,ink(ORANGE,a))
	halo(q-Vector2(4,6),35,ink(Y,a))
	var mallet := q+Vector2(67,56)*(1-sin(PI*k(t,0.07,0.81)))
	seg(mallet,mallet+Vector2(74,50),ink(Y,a),5)
	disc(mallet,14,ink(P,a),0.8)
	for i in 3:
		var r := radius+(11+18*i)*f
		for j: int in [-1,1]:
			ring(q,r,ink(Y,a*0.84),2.2,j*PI/2-0.78,1.56,0.72)
	burst(q,k(t,0.26,1.0),Y,10,133)


# Motor memory is a second, delayed hand path, not a second card.
func _echo(t: float, proc: bool) -> void:
	var a := env(t,0.04,0.66)
	for i: int in [-1,1]:
		var u := k(t,0.095*(i+1),0.68+0.12*(i+1))
		var q := Vector2(33*i,48)
		var hue := P if i<0 else C
		_key(q,29,ink(hue,a),sin(PI*u))
		var touchdown := Vector2(33*i,47)
		var start := Vector2(-118+24*i,-60)
		var ctrl := Vector2(79,-142+i*32)
		for j in 7:
			var f := (j+1)/8.0
			var p := quad(start,ctrl,touchdown,f)
			disc(p,2.8,ink(hue,a*(0.17+0.69*k(u,f-0.2,f))),0.43)
		trail(start,ctrl,touchdown,u*1.15,ink(hue,a),7,0.41)
		if proc:
			for j in 2:
				var p := q+Vector2(0,-46-23*j-36*out3(u))
				beam([p+Vector2(-17,12),p,p+Vector2(17,12)],ink(Y,a*u),3,0.83)
		else:
			var ear := Vector2(49+22*i,-45)
			var paw := Vector2(49+i*19,-9+6*sin(t*8+i))
			disc(paw,8.3,ink(Y,a*0.81),0.53)
			disc(paw,4.6,ink(P,a*0.82))
			poly([ear-Vector2(12,0),ear+Vector2(9*i,-21),ear+Vector2(12,0)],ink(Y,a*0.81))
	if not proc:
		var p := Vector2(49,-37)
		disc(p,26,ink(D,a))
		ring(p,26,ink(Y,a),1.7)
		for i: int in [-1,1]:
			ring(p+Vector2(10*i,-3),5,ink(W,a),2.3,0.0,PI)
			seg(p+Vector2(18*i,6),p+Vector2(34*i,3),ink(Y,a),1.4)
		diamond(p+Vector2(0,6),3,ink(P,a))
	else:
		burst(Vector2(0,-21),k(t,0.21,1),C,12,114)
