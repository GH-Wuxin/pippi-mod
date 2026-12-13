extends "res://Pippi/scenes/vfx/folio/brush.gd"
# A cue starts at the actual acting seat, not always at Pippi. It never advances the relay.
const SEATS := [P,C,Y,Color("b3ff74")]

func paint(id: String,t: float,src: Vector2,beats: int,_flags: int) -> void:
	var a := env(t,0.07,0.53)
	var f := out3(t)
	var d := src.limit_length(480.0)
	var bend := d*0.5+Vector2(0,-98)
	match id:
		"host_rotate":
			# Pass the host crown along a curved baton lane; fan the draw silhouettes at reception.
			trail(d,bend,O,t*1.47,ink(Y,a),9.0,0.56)
			var p := quad(d,bend,O,smoothstep(0.0,0.68,t))
			var crown := PackedVector2Array([p+Vector2(-37,11),p+Vector2(-47,-33),p+Vector2(-19,-12),
				p+Vector2(0,-48),p+Vector2(19,-12),p+Vector2(47,-33),p+Vector2(37,11)])
			poly(crown,ink(Y,a))
			beam(crown,ink(W,a),3.2,0.7)
			seg(p+Vector2(-36,20),p+Vector2(36,20),ink(Color("f0774f"),a),5.0)
			diamond(p,9,ink(P,a))
			for i in 4:
				var u := out3(k(t,0.39+i*0.05,0.89))
				var ang := PI*0.5+(i-1.5)*0.56
				var q := v(ang,81.0*u)
				var x := v(ang,20)
				var y := x.orthogonal()*0.63
				poly([q-x-y,q+x-y,q+x+y,q-x+y],ink(SEATS[i],u*a*0.65))
				beam([q-x-y,q+x-y,q+x+y,q-x+y,q-x-y],ink(W,u*a),1.65)
		"spectate":
			# The observation glass watches the ally. A fine line returns to the observer.
			seg(d,O,ink(C,a*0.44),2.2,0.34)
			var lens := Vector2(-6,-17)
			var handle := lens+Vector2(80,82)*f
			seg(lens+Vector2(32,32),handle,ink(D,a),18.0)
			seg(lens+Vector2(32,32),handle,ink(Y,a),9.0)
			disc(lens,53.0,ink(C,a*0.23))
			ring(lens,55.0,ink(Y,a),6.0,0,TAU,0.46)
			ring(lens,46.0,ink(W,a),2.4,3.5,1.35)
			for side: float in [-1,1]:
				var path := PackedVector2Array()
				for j in 15:
					path.append(quad(lens+Vector2(-36,0),lens+Vector2(0,side*40.0*f),lens+Vector2(36,0),j/14.0))
				beam(path,ink(W,a),3.1)
			disc(lens+Vector2(9.5*sin(TAU*t),0),13,ink(C,a),0.96)
			for i in 3:
				note(lens+v(-0.78+0.47*i,97),15.0,ink(C,a),i+1)
		"mutual":
			for i in 2:
				var s := -1.0 if i else 1.0
				var p := d if i else O
				var q := O if i else d
				var h := d*0.5+Vector2(0,105.0*s)
				var color: Color = Color("ff91b6") if i else Y
				trail(p,h,q,t*1.35,ink(color,a),9.0,0.64)
				var center := quad(p,h,q,out3(k(t,0.0,0.88)))
				var outline := PackedVector2Array()
				for j in 32:
					var u := j*TAU/31.0
					outline.append(center+Vector2(16*pow(sin(u),3.0),-13*cos(u)+5*cos(2*u)+2*cos(3*u)+cos(4*u))*1.63)
				beam(outline,ink(color,a),3.8,0.6)
				diamond(center,8.5,ink(W,a))
		"multiplayer":
			# One beam per actual player's attack. Position comes from PartyVisuals.Hit.
			var color: Color = SEATS[beats%4]
			var normal := d.normalized().orthogonal()
			var approach := d.lerp(O,0.44)
			for side: float in [-1.0,1.0]:
				seg(approach+normal*side*14.0,O,ink(color,a*0.64),3.8,0.55)
			seg(d,O,ink(W,a*0.79),3.1,0.87)
			var p := Vector2(0,-14.0*t)
			note(p,32.5,ink(color,a),beats+1)
			for i in 4:
				ring(p,48.0+48.0*f,ink(SEATS[i],a),5.0,TAU*i/4+t*1.4,1.31,0.74)
			burst(p,t,color,11,114)
		"tag_co_op":
			# Four keyboard lanes on the artwork hand over the lead clockwise.
			var points := [Vector2(-62,46),Vector2(-62,-46),Vector2(62,-46),Vector2(62,46)]
			for i in 4:
				var p: Vector2 = points[i]*f
				var q: Vector2 = points[(i+1)%4]*f
				seg(p,q,ink(SEATS[i],a*0.4),4.8)
				note(p,24,ink(SEATS[i],a),1)
			var index := mini(3,int(t*4))
			var lead: Vector2 = points[index].lerp(points[(index+1)%4],fposmod(t*4,1.0))*f
			ring(lead,31.0,ink(W,a),3.2,0,TAU,0.89)
			label(O,"TAG",21,ink(W,a))
		"ready":
			# The lobby opens in the waiting state. It does not falsely certify all energy exhausted.
			var p := Vector2(-84,-70)
			for i in 4:
				var u := out3(k(t,i*0.056,0.6))
				var q := p+Vector2(0,34*i)
				seg(q,q+Vector2(168.0*u,0),ink(D,a*0.83),27.0)
				disc(q+Vector2(14,0),6.8,ink(SEATS[i],a*u),0.53)
				seg(q+Vector2(34,0),q+Vector2(34.0+72.0*u,0),ink(SEATS[i],a*u),4.0)
				ring(q+Vector2(147,0),7.4,ink(W,a*u),2.3,PI*3*t+i,4.4)
			haze(Vector2(0,68),144,34,ink(B,a*0.82))
			label(Vector2(0,65),"READY?",25,ink(W,a))
		"collab":
			# Four staffs cross in the centre and unfold two visual repeats.
			for i in 4:
				var p := Vector2(-156.0,i*47.0-70)
				var q := Vector2(156.0,70.0-i*47.0)
				seg(p,q,ink(SEATS[i],a*0.58),2.6)
				var u := k(t,0.035*i,0.8+i*0.035)
				for j in 2:
					var at := p.lerp(q,clampf(u-j*0.17,0.0,1.0))
					note(at,16.0-j*3,ink(SEATS[i],a*(1.0-j*0.32)),j+1)
			for i in 2:
				var theta := PI*i+f*3.0
				ring(O,56.0,ink(W,a),4.3,theta,2.29,0.59)
				var p := v(theta+2.29,56)
				beam([p+v(theta,16),p,p+v(theta+1.6,16)],ink(W,a),3.1)
			spark(O,41,21,ink(Y,a),PI*t)
