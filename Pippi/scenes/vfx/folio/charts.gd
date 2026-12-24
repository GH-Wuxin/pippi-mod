extends "res://Pippi/scenes/vfx/folio/brush.gd"

const Charts := preload("res://Pippi/scenes/vfx/folio/tracks.gd")
const VERMILION := Color("ff4c28")

func paint(id: String, t: float, src: Vector2, beat: int, flags: int) -> void:
	if t <= 0.0 or t >= 1.0 or not Charts.NOTES.has(id):
		return
	var row: Array = Charts.NOTES[id]
	var a := Color(row[0][0])
	var b := Color(row[0][1])
	var e := env(t)
	var f := out3(t)
	var r := 65.0 + 39.0 * f
	var u := TAU * t
	var sw := 1.0 if src.x <= 0.0 else -1.0
	var p := Vector2.ZERO
	var q := Vector2.ZERO
	var w := ink(W,e)
	var ac := ink(a,e)
	var bc := ink(b,e)
	var rise := sin(t*PI)
	var spin := float(beat) * 2.4
	haze(O,121,86,ink(a,e*0.36))
	match id:
		"new_beginnings":
			trail(Vector2(-132,60),Vector2(20,-169),Vector2(119,17),t,ac,12,0.45)
			for j in 3:
				p = Vector2((j-1)*76,-52+45*abs(j-1))
				note(p,20,ink(a.lerp(b,j*0.5),env(t-j*0.085)),j+1,38*(1-f))
			spark(Vector2(-7,-56),5,28,w,u*0.25)
		"circles":
			for j in 6:
				p = v(j*TAU/6+u*0.37,82*rise)
				note(p,14.0+4*sin(u+j),ac if j%2==0 else bc)
			ring(O,82*rise,bc,3,u,4.7,0.8)
			trail(O,Vector2(-110*sw,-160),src.limit_length(385),t,bc,9)
		"kyu_kurarin":
			for j in 9:
				p = v(j*TAU/9+u*0.14,61*rise)
				ellipse(p,11,30,ac,6,j*TAU/9+u*0.14+PI/2)
			disc(O,29,bc)
			for j in 5:
				p = Vector2(-85+sin(53*t+j)*48,-56+24*j)
				seg(p,p+Vector2(119,0),ink(W,0.56*rise),1+j*2)
			label(O,"!",28,w)
		"quaver":
			for j in 5:
				var staff := PackedVector2Array()
				for h in 33:
					staff.append(Vector2(-159+h*10,(j-2)*13+29*sin(h*0.22-u)))
				beam(staff,ink(a,0.72*e),1.8)
			for j in 3:
				p=Vector2((j-1)*69,23*sin(3*j+u))
				disc(p,12,bc,1)
				seg(p+Vector2(10,0),p+Vector2(10,-50),w,4)
				seg(p+Vector2(10,-50),p+Vector2(26,-41),bc,5)
		"padoru":
			for j in 13:
				p=v(TAU*j/13+u,95*rise)
				spark(p,6,12,w if j%2 else ac,u+j)
			var box := Vector2(0,35-59*rise)
			poly([box+Vector2(-36,-28),box+Vector2(36,-28),box+Vector2(36,36),box+Vector2(-36,36)],ac)
			seg(box+Vector2(0,-29),box+Vector2(0,36),w,10)
			p=box-Vector2(0,28+46*k(t,0.38,0.67))
			seg(p-Vector2(43,0),p+Vector2(43,0),bc,15)
			for j in [-1,1]: ellipse(p+Vector2(15*j,-12),16,9,w,4,-0.5*j)
		"tear_rain":
			for j in 12:
				p=Vector2(j*22-123,fposmod(j*74+310*t,168)-125)
				seg(p,p+Vector2(-9,30),ac,3,0.55)
			for j in 3: ellipse(Vector2(0,43+j*6),r-j*14,22,bc,3)
			diamond(Vector2(0,-26),44,w,0,4)
		"tower_of_heaven":
			for j in 8:
				var lim := k(t,j*0.039,j*0.039+0.23)
				p=Vector2(-51+j*13,62-19*j+34*(1-lim))
				seg(p-Vector2(32,0),p+Vector2(32,0),ink(a,e*lim),7,0.6)
			trail(Vector2(-61,59),Vector2(18,-25),Vector2(54,-146),t,bc,9)
			spark(Vector2(49,-105),19,44,w)
		"ange_du_blanc_pur":
			for side in [-1,1]:
				for j in 8:
					p=Vector2(side*(50+10*j),-112*rise+j*14)
					trail(Vector2(0,26),p+Vector2(3,-50),p,t*0.84,ac if j%2 else bc,12,0.83)
			ellipse(Vector2(0,-77),57,12,w,3)
			diamond(O,41,w,u*0.13,5)
		"down":
			for j in 4:
				p=Vector2(0,-127+fposmod(t*208+j*55,219))
				beam([p+Vector2(-45,-25),p,p+Vector2(45,-25)],ac if j%2 else bc,8,0.72)
			seg(Vector2(-102,54),Vector2(102,54),w,3)
			burst(Vector2(0,54),t,a,12,72)
		"a_fool_moon_night":
			disc(O,55,bc,0.8)
			disc(Vector2(-21+13*t,-12),50,ink(D,e))
			for j in 3:
				p=v(u+j*TAU/3+spin,93)
				spark(p,13,24,w,u)
				ring(O,93,ac,4,u+j*TAU/3+spin-1,1,0.6)
		"cant_defeat_airman":
			for j in 11:
				p=Vector2(19*sin(u*2+j*0.55),79-j*16)
				ellipse(p,19+7*j,7+0.6*j,ac if j%3 else w,3,0.12,u*2+j,5.2)
			for j in 4:
				p=v(u*1.4+PI*0.5*j,50+beat*7)
				spark(p,8,23,bc,u*1.4+j*PI*0.5)
		"lionheart":
			for j in 16:
				p=v(j*PI/8,41*rise)
				q=v(j*PI/8+0.21,r+16*(j%2))
				poly([p,q,p.rotated(0.35)],ac if j%2 else bc)
			diamond(O,41,w,0,5)
			seg(Vector2(-40,-7),Vector2(40,-7),bc,4)
		"first_storm":
			for j in 3:
				p=Vector2((j-1)*64,-112)
				beam([p,p+Vector2(-23,56),p+Vector2(0,43),p+Vector2(-31,123)],ac if j!=1 else w,5,0.8)
			ellipse(Vector2(-19,25),124*rise,28,bc,4,u*0.05)
			burst(O,t,a,12,105)
		"kyouran_hey_kids":
			for j in 4:
				p=Vector2(-57+j*23,31)
				trail(p+Vector2(-53,43),p+Vector2(54,-52),p+Vector2(121,-133),t,ac if j%2 else w,11,0.49)
			diamond(O,r,bc,-u*0.23,2)
		"no_title":
			for j in 3: _slip(Vector2((j-1)*32,-21*rise-j*7),0.24*(j-1),ac if j==1 else bc,1.0)
			seg(Vector2(-99,15-84*t),Vector2(99,15-84*t),w,4,1)
		"mou_ii_kai":
			for j in 3:
				ring(O,r-j*21,ac if j%2 else bc,5,-u+j*1.1,4.9,0.8)
				diamond(v(-u+j*1.1,r-j*21),11,w,u)
			label(O,"?",54,w)
		"heat_abnormal":
			for j in 9:
				var wave := PackedVector2Array()
				for h in 14:
					wave.append(Vector2(23*j-94+12*sin(0.68*h+u*2+j),58-h*12))
				beam(wave,ink(a.lerp(b,float(j)/9.0),e*0.9),3,0.9)
			disc(Vector2(0,31),23,ac,1)
			seg(Vector2(0,31),Vector2(0,-87*f),w,7,1)
			label(Vector2(54,-55),"×2",30,w)
		"everything_will_freeze":
			for j in 6:
				var ang := TAU*j/6+0.18
				seg(O,v(ang,r),bc,5,0.65)
				for side in [-1,1]:
					seg(v(ang,r*0.56),v(ang,r*0.56)+v(ang+0.75*side,34),w,3)
			ring(O,r*0.56,ac,3)
			diamond(O,30,w,PI/4,3)
		"true_dj_mag":
			disc(O,72,ink(D,e))
			for j in 6: ring(O,32+7*j,bc if j==5 else ac,2,u+j,5.7)
			disc(O,25,ac,0.6)
			beam([Vector2(100,-68),Vector2(100,-19),v(u*0.3,50)],w,6)
			disc(v(u*0.3,50),10,bc,1)
		"genryuu_kaiko":
			for side in [-1,1]:
				p=Vector2(side*(120-92*f),59-108*rise)
				trail(Vector2(side*122,86),Vector2(side*110,-147),p,t,ac,7,0.72)
				_slip(p,side*0.2,bc,0.78)
			for j in 8: diamond(v(u+PI*j/4,112*rise),6,w,u)
		"rule_cut":
			_slip(Vector2(-33*f,23*f),-0.53,ac,0.89)
			_slip(Vector2(33*f,-23*f),0.53,bc,0.89)
			trail(Vector2(-138,84),O,Vector2(138,-84),t,w,14,0.41)
			burst(O,t,a,14,107)
		"uta":
			for j in 10:
				p=v(j*TAU/10+0.34*f,57*rise)
				diamond(p,30*rise,ac if j%2 else bc,j*TAU/10+f)
			disc(O,21,ink(D,e))
			spark(O,12,38,w,u*0.26)
		"ascension_to_heaven":
			for j in 6:
				p=Vector2((j-2.5)*29,82)
				seg(p,p-Vector2(0,80+103*absf(sin(0.74*j+spin+t))),bc if j%2 else ac,4,1)
			for j in 3: ellipse(Vector2(0,57-187*t+j*31),90,19,w,2,0.13)
		"bassdrop_freaks":
			for side in [-1,1]:
				p=Vector2(side*(53+12*rise),-10)
				disc(p,36,ink(D,e))
				for j in 3: ring(p,13+j*14+f*15,ac if j==1 else bc,4)
			seg(Vector2(-143,57),Vector2(143,57),w,3)
		"gumbarlzo":
			for j in 3:
				p=v(PI*2*j/3+u*0.18,64*rise)
				diamond(p,33,ac if j==1 else bc,PI/4,5)
				label(p,"X" if j==1 else "Z",21,w)
			burst(O,t,b,15,123,0.57)
		"mmmmmmm":
			for j in 7:
				p=Vector2((j-3)*31,-39*absf(cos(PI*j/3)))
				seg(p,p+Vector2(0,71),bc if beat%7==j else ink(a,0.67*e),8,0.85)
				if j==beat%7: spark(p,14,35,w)
			seg(Vector2(-141,30),Vector2(141,30),w,2)
		"image_material":
			for j in 4:
				diamond(O,31+j*24,ac if j%2 else bc,spin*0.2+u*(0.18+j*0.05),3.5)
				spark(v(spin+PI*j/2,101*rise),11,26,w,spin+PI*j/2)
		"sound_chimera":
			for j in 2:
				var path := PackedVector2Array()
				for h in 36:
					path.append(Vector2(-144+h*8,sin(h*0.43+u+PI*j)*(27+19*sin(h*0.29-u))))
				beam(path,ac if j==1 else bc,5,0.87)
				p=path[clampi(int(t*35),0,35)]
				disc(p,9,w,1)
			diamond(O,41,w,u/3,3)
		"capriccio_in_blue":
			for j in 12:
				var ang := TAU*j/12+u*0.2
				seg(v(ang,56),v(ang,93),bc if j%3==0 else ac,12,0.6)
			if flags & 4:
				for j in 4:
					var phase:=t-.18*j
					note(v(j*PI*.5-PI*.5,40),14,ink(a,env(phase*2.4)),j+1,20*(1-k(phase,.03,.2)))
			else:
				_slip(v(u,41),u,ac,0.59)
				_slip(v(u+PI,41),u+PI,bc,0.59)
		"through_the_fire_and_flames":
			for j in 5:
				p=Vector2(-121,(j-2)*16+53)
				q=p+Vector2(242,-106)
				beam([p,Vector2(0,(j-2)*14+sin(u*2+j)*13),q],w if beat%5==j else ac,3,1)
				trail(p,Vector2(0,-132+19*j),q,t,bc,9,0.35)
			burst(O,t,VERMILION,14,r,spin)
		"operation_zenithfall":
			for j in 5:
				p=Vector2(-100+42*j,-120-19*(j%3))
				q=v(spin+j,34)
				trail(p+Vector2(59,0),p*0.61,q,f,bc if j%2 else ac,7,0.67)
			spark(O,57,94,w,0.28)
			ellipse(O,r,29,ac,4,spin*0.1)
		"yuuaku_no_inori":
			for j in 8:
				p=v(j*PI/4+u*0.1,61*rise)
				ellipse(p,43,16,ac,3,j*PI/4+u*0.1)
			_slip(Vector2(0,31-68*rise),-0.16,bc,0.75)
			ring(O,r,bc,3,-u,5.8,0.68)
	if id == "gumbarlzo" and flags & 2048:
		ring(O,122*f,w,4,0,TAU,0.6)
		burst(O,t,Y,16,139)
	_trace(row[1], t, beat, a, b, flags)

func _trace(points: Array, t: float, beat: int, a: Color, b: Color, flags: int) -> void:
	var edge := clampf(t*1.68,0,1)
	var last := Vector2.ZERO
	var fade := env(t,0.06,0.48)
	for j in points.size():
		var idx: int = (j+beat)%points.size()
		var pt := Vector2(points[idx][0],points[idx][1])
		var rel := float(points[j][2])
		var alpha := fade*clampf(1.0-absf(edge-rel)*2.7,0,1)
		var tint := a.lerp(b,float(j)/6)
		if j>0:
			seg(last,pt,ink(W,alpha*0.53),1.7)
		if alpha > 0.25:
			note(pt,6+alpha*4,ink(tint,alpha),0,absf(edge-rel)*28)
		last=pt
	if flags&1: spark(O,21,45,ink(W,fade),t)

func _slip(p: Vector2, angle: float, tint: Color, scale: float) -> void:
	var x := v(angle,30*scale)
	var y := v(angle+PI*0.5,43*scale)
	poly([p-x-y,p+x-y,p+x+y,p-x+y],ink(D,tint.a))
	beam([p-x-y,p+x-y,p+x+y,p-x+y,p-x-y],tint,3*scale,0.69)
	diamond(p,13*scale,tint,angle)
