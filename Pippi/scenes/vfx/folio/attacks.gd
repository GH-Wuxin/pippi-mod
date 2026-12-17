extends "res://Pippi/scenes/vfx/folio/brush.gd"
# The timing origin is the command's RESOLVED hit. No projectile can arrive late and declare a miss a hit.
const ROSE := Color("ff80b6")
const LIME := Color("9ef769")
const MINT := Color("48ffba")
const CORAL := Color("ff6646")
const INDIGO := Color("6362e8")
const CRIMSON := Color("ed1455")
const ICE := Color("bdedff")

func paint(id: String, t: float, src: Vector2, beats: int, flags: int) -> void:
	var a := env(t,0.035,0.48)
	var f := out3(t)
	var flip := 1.0 if beats % 2 == 0 else -1.0
	var axis := src.normalized() if src.length() > 3.0 else Vector2.LEFT
	var back := axis * minf(250.0, src.length())
	if flags & 2048 and (id=="ending_spike" or id=="finger_switch"):
		for j in 3:
			var tap := Vector2((j-1)*44,-105+25*(1.0-f))
			diamond(tap,23,ink(Y,a*f),PI/4,2)
			label(tap,"X" if j==1 else "Z",22,ink(W,a))
	match id:
		"strike_pippi":
			# One pink cursor splits the hit circle at the contact point.
			var w := Vector2(1.0,-0.43).normalized()
			for side: float in [-1.0,1.0]:
				var p := w.orthogonal()*side*44.0*f
				ring(p,40.0+10.0*f,ink(ROSE,a),5.0,w.angle()+(PI if side > 0 else 0.0),PI,0.9)
				ring(p,32.0+10.0*f,ink(W,a*0.76),1.6,w.angle()+(PI if side > 0 else 0.0),PI)
			var tip := w*(144.0*f)
			ribbon([back,-w*56.0,O,tip],ink(P,a),14.0)
			seg(-w*102.0,tip,ink(W,a),2.8,0.9)
			spark(tip,28.0,10.0,ink(W,a),w.angle())
			burst(O,t,P,7,112.0,-0.44)
		"combo":
			# A stroke of the pen carries the little pearls into a four-point sparkle.
			var tail := Vector2(-157,53)
			var bend := Vector2(-60,95)
			for i in 7:
				var u := fposmod(0.5*t+i/7.0,1.0)
				var p := quad(tail,bend,O,u)
				disc(p,2.0+u*6.0,ink(ROSE,a*u),1.0)
				ring(p,4.0+u*7.0,ink(W,a*u),1.7)
			trail(tail,bend,O,0.68+t,ink(P,a),7.0,0.62)
			note(O,29.0+5.0*f,ink(P,a),0,45.0*(1.0-t))
			spark(Vector2(7,-5),66.0*f,82.0*f,ink(W,a),-0.4+0.2*f)
			for i in 4:
				var p := Vector2(28+i*28,-25-i*16)*f
				diamond(p,10.0-i,ink(Y,a),0.15+t*2.0,2.2)
		"jump":
			# Two widely separated green jumps, connected only by a dashed afterimage.
			var p := Vector2(-144.0+52*t,-72.0-26*t)
			seg(p,O,ink(LIME,a*0.26),2.0)
			for i in 8:
				disc(p.lerp(O,(i+1)/9.0),2.2,ink(W,a),0.5)
			note(p,22.0,ink(LIME,a*0.72),1,21.0*t)
			note(O,34.0,ink(LIME,a),2,25.0*(1.0-t))
			for i in 6:
				var u := t*2.3+i*0.15
				var q := quad(O,Vector2(68.0,-179),Vector2(136,38),minf(u,1.0))
				if u < 1.0:
					diamond(q,7.0-i*0.6,ink(W,a*(1.0-u)),u)
			ellipse(Vector2(0,33),142.0*f,30.0*f,ink(MINT,a),3.0,-0.13)
		"repeat_slider":
			var x := flip*128.0
			var p := Vector2(-x,52)
			var bend := Vector2(-x*0.42,-78)
			var path := PackedVector2Array()
			for j in 18:
				path.append(quad(p,bend,O,j/17.0))
			beam(path,ink(W,a*0.64),43.0)
			beam(path,ink(D,a*0.93),37.0)
			beam(path,ink(B,a*0.67),26.0,0.58)
			note(p,19,ink(C,a))
			note(O,25.0,ink(B,a))
			var q := quad(O,bend,p,smoothstep(0.13,0.78,t))
			ring(q,30.0,ink(ICE,a),3.5,0.0,TAU,0.85)
			for i in 2:
				var d := Vector2(20.0*flip,0.0)
				var h := Vector2(flip*(18.0-i*16.0-33.0*f),-38.0)
				beam([h+d-Vector2(0,15),h,h+d+Vector2(0,15)],ink(Y,a),5.0,0.8)
		"high_ar":
			# A rapid telescope closure; a second counter-rotating dial at the high BPM landmark.
			for i in 3:
				var u := fposmod(1.27*t+i*0.324,1.0)
				var x := 132.0-93.0*u
				for side: float in [-1.0,1.0]:
					var p := Vector2(x*side,-17.0+39.0*u)
					var vec := Vector2(18.0*side,0)
					beam([p+vec-Vector2(0,15),p,p+vec+Vector2(0,15)],ink(MINT,a*(1.0-0.63*u)),3.6,0.75)
			haze(O,178,18,ink(C,a*0.58))
			for i in (5 if flags & 512 else 3):
				var u := clampf((t-0.038*i)*3.6,0.0,1.0)
				var r := 158.0-129.0*out3(u)+i*7.0
				var off := (t*4.0+i*0.49)*(-1.0 if i%2 else 1.0)
				ring(O,r,ink(MINT,a*(1.0-0.11*i)),3.0,off,TAU*0.93,0.58)
				tick(O,r,off,14.0,ink(W,a),3.5)
			for i in 24:
				tick(O,94.0+22.0*f,TAU*i/24.0,14.0 if i%3==0 else 5.0,ink(C,a*0.64),2.0)
			note(O,31,ink(MINT,a),1)
			burst(O,t,ICE,9,148.0,0.11)
		"stream":
			# Keys bend along the entering stream. Its leading number follows the actual contact.
			for i in 6:
				var p := Vector2(-i*23.0,flip*(-i*13.0+19.0*sin(i*0.67+t*3.0)))
				var r := 19.0-i*1.3
				disc(p,r,ink(D,a*0.8))
				note(p,r,ink(P,a*(1.0-i*0.11)),(beats+i)%9+1)
			var end := Vector2(106.0*f,-flip*51.0*f)
			ribbon([Vector2(-71.0,flip*12),O,end],ink(ROSE,a),12)
			spark(end,25,8,ink(W,a),-flip*0.46)
		"opener":
			# The pink one appears under a transparent concentric cursor, scattering cherry petals.
			var flower := Vector2(-86.0,-44.0)*f
			var arch := PackedVector2Array()
			for j in 23:
				var u := j/22.0
				arch.append(quad(Vector2(-159,75),Vector2(-107,-127),Vector2(88,-47),u*f))
			ribbon(arch,ink(ROSE,a*0.9),5.7)
			for j in 5:
				var ang := j*TAU/5.0-0.76+t*0.33
				var petal := flower+v(ang,17.0*f)
				ellipse(petal,17.0*f,8.0*f,ink(ROSE,a),3.4,ang)
				seg(flower,petal,ink(W,a*0.69),1.6)
			disc(flower,4.8,ink(Y,a),0.8)
			trail(Vector2(-142,58),flower,O,t*1.31,ink(W,a),5.4,0.67)
			note(O,47.0,ink(ROSE,a),1,92.0*(1.0-f))
			for i in 9:
				var u := (i*0.689-0.41)+t*0.54
				var q := v(u,(85.0+(i%3)*33.0)*f)+Vector2(26*t,-38*t)
				var l := v(u+t*3.2,11.0)
				var d := l.orthogonal()*0.58
				poly([q-l,q+d,q+l,q-d*0.56],ink(ROSE.lerp(W,i%3*0.25),a))
				seg(q-l,q,ink(W,a),1.45)
		"full_screen_jump":
			# A diagonal jump skips a dark field, leaving pale snow, with endpoints at opposite corners.
			var diag := Vector2(-138.0,flip*-88.0)
			var end := Vector2(112,flip*68.0)
			var q := diag.lerp(end,0.54+0.46*f)
			seg(diag,q,ink(W,a*0.23),15.0)
			seg(diag,q,ink(ICE,a*0.8),2.0,0.64)
			note(diag,22,ink(LIME,a*0.72),1,22*t)
			note(q,29,ink(LIME,a),2,28*(1.0-t))
			for i in 18:
				var point := Vector2(-160.0+fmod(i*91.0,329.0),-126.0+fmod(i*38.0+112.0*t,240.0))
				spark(point,3.0+i%3,2.0+i%2,ink(ICE,a*0.8),i+t)
			spark(O,35.0,82.0,ink(W,a),flip*0.48)
		"ending_spike":
			# The orange stream curls back under the final red rail, physically closing its lane.
			var nodes := PackedVector2Array()
			for i in 11:
				var u := i/10.0
				var p := Vector2(-122.0+220.0*u,-67.0*sin(PI*u*2.0)-43.0+37.0*u)
				nodes.append(p)
			beam(nodes,ink(CORAL,a),9.0,0.65)
			for i in 9:
				var u := i/8.0
				var p := nodes[i]
				note(p,14.5,ink(CORAL.lerp(Y,u),a),i+1)
			for i in 2:
				var offset := Vector2(0.0,51.0+i*10.0)
				seg(offset+Vector2(-128.0*f,0),offset+Vector2(128.0*f,0),ink(CRIMSON,a),4.5,0.85)
			var blade := Vector2(77,51)
			poly([blade+Vector2(-22,-123)*f,blade,blade+Vector2(22,-123)*f],ink(W,a*0.98))
			burst(blade,t,CORAL,12,115.0)
		"farm_pp":
			var rise := Vector2(0.0,26.0-109.0*f)
			for i in 5:
				var x := i*32.0-64.0
				var peak := (21.0+i*18)*out3(k(t,i*0.059,0.74))
				seg(Vector2(x,57.0),Vector2(x,57.0-peak),ink(P.lerp(Y,i/4.0),a),20.0,0.53)
			haze(rise,107,51,ink(Y,a*0.42))
			label(rise,"+pp",42,ink(W,a))
			for i in 6:
				var p := Vector2((-1 if i%2 else 1)*(63.0+i*10.0),80.0-(123.0+(i%3)*42.0)*f)
				spark(p,7.0,13.0,ink(Y,a),i+t*3.2)
		"finger_switch":
			# The two mechanical switches interlock, the active one sinks and emits the current hit.
			for i in 2:
				var active := bool(i == beats % 2)
				var tint := C if i==0 else CORAL
				var p := Vector2(-49+i*98,27.0*sin(PI*f) if active else -12.0)
				var s := Vector2(39,26)
				poly([p-s,p+Vector2(46,-26),p+s,p+Vector2(-46,26)],ink(D,a*0.9))
				beam([p-s,p+Vector2(46,-26),p+s,p+Vector2(-46,26),p-s],ink(tint,a),3.4,0.79)
				seg(p+Vector2(-46,34),p+Vector2(39,34),ink(tint,a),5.0)
				label(p,"Z" if i==0 else "X",29,ink(W,a))
				if active:
					burst(p,t,tint,9,89.0)
					seg(p+Vector2(19,-130.0*(1.0-f)-26),p+Vector2(0,4),ink(tint,a),6.3,0.8)
		"pen_pry":
			# A contact exists only after real block was removed. The two shield halves leave separately.
			for side: float in [-1.0,1.0]:
				var p := Vector2(86.0*f*side,-59.0*sin(PI*t)+39*t)
				var path := PackedVector2Array()
				for r: Vector2 in [Vector2(0,-64),Vector2(60,-48),Vector2(50,28),Vector2(0,69),Vector2(7,12),Vector2(-8,-4),Vector2(5,-22),Vector2(0,-64)]:
					path.append(p+(r*Vector2(side,1)).rotated(side*f*0.71))
				poly(path,ink(B,a*0.55))
				beam(path,ink(C,a),3.5,0.62)
			var tip := Vector2(52.0*f,-17.0-33.0*f)
			seg(Vector2(-126,52),tip,ink(D,a),14.0)
			seg(Vector2(-126,47),tip,ink(ICE,a),3.0)
			burst(O,t,C,15,152.0)
		"combo_x2":
			var slope := Vector2(138,-79)
			for i in 2:
				var p := Vector2(0,22.0*i-11)
				seg(p-slope*f,p+slope*f,ink(P if i else B,a),10,0.55)
				note(p+(slope if i==1 else -slope)*f,22.0,ink(P if i else B,a),i+1)
			if flags & 4:
				trail(slope,-slope.orthogonal(),back,t,ink(Y,a),6,0.55)
			elif beats == 0:
				label(O,"2×",55,ink(W,a))
			else:
				for i in 2:
					ring(O,(98.0+i*33.0)*f,ink(B if i else ROSE,a),4.0,0,TAU,0.8)
			burst(O,t,ICE,10,121.0)
		"side_to_side":
			# Cliff-to-cliff relay. Reverse direction on the second resolved contact.
			var left := Vector2(-123*flip,33)
			var right := Vector2(123*flip,-33)
			var bend := Vector2(0,-148)
			trail(left,bend,right,0.25+t*1.27,ink(Y,a),9.0,0.6)
			for i in 2:
				var p := left if i==0 else right
				note(p,26.0,ink(Y,a if i==1 else a*0.6),i+1)
				for j in 3:
					var q := Vector2(p.x*0.78,72.0+j*10.0)
					seg(q-Vector2(27+j*10,0),q+Vector2(27+j*10,0),ink(ICE,a*(0.61-0.12*j)),2.2)
			haze(O,163,9,ink(C,a))
			spark(O,21,64,ink(W,a),-0.65*flip)
		"aim_lock":
			var begin := Vector2(-169,83)
			var bend := Vector2(-142,-52+75.0*f)
			var track := PackedVector2Array()
			for i in 22:
				track.append(quad(begin,bend,O,i/21.0))
			beam(track,ink(ICE,a),36.0)
			beam(track,ink(D,a*0.95),31.5)
			for i in 6:
				disc(track[i*3+2],2.5,ink(Y,a))
			var q := quad(begin,bend,O,0.56+0.44*out3(k(t,0.0,0.52)))
			note(q,19.0,ink(ICE,a))
			ring(O,39.0,ink(Y,a),4.0,0,TAU,0.85)
			for i in 4:
				var ang := i*PI/2+0.16*(1.0-f)
				var p := v(ang,47.0+51.0*(1.0-f))
				beam([p+v(ang-0.78,26),p,p+v(ang+0.78,26)],ink(Y,a),3.6,0.56)
			diamond(O,9.5,ink(W,a),-PI*t)
		"overaim":
			# The stylus overshoots the first approach ring. No extra hit is invented on the right.
			var d := Vector2(0.89,-0.456).normalized()
			var q := d*(168.0*f)
			var tail := d*(-144+52*t)
			seg(tail,q,ink(CORAL,a*0.32),19.0)
			seg(tail,q,ink(Y,a),3.5,0.68)
			note(O,30.0,ink(CORAL,a),beats+1)
			for i in 7:
				var p := d*(i*24.0-85.0)
				seg(p+d.orthogonal()*18,p+d.orthogonal()*26,ink(W,a*0.8),1.4)
			haze(q,72,18,ink(Y,a))
			spark(q,33,13,ink(W,a),d.angle())
			if beats > 0:
				burst(O,t,Y,12,109.0)
		"map_bounty":
			# Tack a paper bounty to the target, then stamp the portrait's two nodes.
			var y := 40.0-60.0*f
			var p := Vector2(0,y)
			var sheet := PackedVector2Array([p+Vector2(-67,-78),p+Vector2(77,-61),p+Vector2(59,80),p+Vector2(-83,60)])
			poly(sheet,ink(Color("faf0ce"),a*0.95))
			beam([sheet[0],sheet[1],sheet[2],sheet[3],sheet[0]],ink(Y,a),2.3,0.33)
			label(p+Vector2(4,-41),"BOUNTY",23,ink(Color("87224f"),a),0.0)
			var l := p+Vector2(-36,16)
			var r := p+Vector2(31,-3)
			seg(l,r,ink(D,a),16.0)
			seg(l,r,ink(P,a),10.0)
			note(l,13.5,ink(P,a))
			note(r,13.5,ink(MINT,a))
			disc(p+Vector2(6,-69),7.5,ink(CORAL,a),0.85)
			for i in 3:
				spark(p+Vector2(3+i*17,47.0-i*4),10,9,ink(CORAL,a),i+t)
			burst(p+Vector2(55,35),t,Y,10,75)
		"fingerlock":
			# Keys drop together and jam. The square shackle clunks shut above them.
			var p := Vector2(0,16+15.0*sin(t*PI))
			for i in 2:
				var q := p+Vector2((1.0-2*i)*(29.0+50.0*(1.0-f)),0)
				diamond(q,36.0,ink(D,a),PI*0.25)
				diamond(q,36.0,ink(ROSE if i else C,a),PI*0.25,3.3)
				label(q,"Z" if i else "X",23,ink(W,a))
			var h := p+Vector2(0,-53-44.0*(1-f))
			ring(h,33.0,ink(V,a),8.5,PI,PI,0.72)
			for i: float in [-1.0,1.0]:
				seg(h+Vector2(i*33,0),h+Vector2(i*33,32),ink(V,a),8.5)
				for j in 3:
					var r := p+Vector2(i*(80+j*11),-28+j*20)
					seg(r,r+Vector2(i*(24-j*4),-8+j*8),ink(W,a*(1.0-t)),3.5)
			seg(p+Vector2(-69,29),p+Vector2(69,29),ink(Y,a),5,0.7)
		"wait_for_approach":
			# One additional engraved lane for each retention, following the actual held charge.
			var charge := (flags>>7)&3
			for j in 3:
				var theta := PI*0.5+(j-1.0)*0.34
				var pos := v(theta,86.0+17.0*f)
				diamond(pos,11.0,ink(Y if j<charge else ROSE,a),theta,0.0 if j<charge else 1.85)
			if charge>0:
				haze(O,98+charge*13,41,ink(Y,a*0.41))
			for i in range(1+charge):
				var u := out3(k(t,i*0.034,0.49))
				var radius := 44.0+13.0*i+(1.0-u)*121
				ring(O,radius,ink(ROSE.lerp(W,i*0.18),a),4.0,0,TAU,0.67)
				for j in 4:
					tick(O,radius-6.0,TAU*j/4.0+i*0.3+t,13.0,ink(Y,a),2.0)
			note(O,32,ink(P,a),1)
			burst(O,t,ROSE,8+charge*3,94.0+charge*28.0)
		"hard_rock_mod":
			# Angular mirrored horizon rotates upside-down; the top and bottom peaks shear apart.
			var spin := PI*out3(k(t,0.0,0.62))
			for side: float in [-1,1]:
				var points := PackedVector2Array()
				for i in 12:
					var tooth := (12.0+absf(sin(i*4.1))*66.0)*(1.0 if i%2 else 0.24)
					points.append(Vector2(-132.0+24.0*i,side*(tooth+9.0+26.0*t)).rotated(spin))
				beam(points,ink(CRIMSON,a),7.5,0.65)
				beam(points,ink(Y,a),2.2)
				note(Vector2(side*53.0,-side*22.0).rotated(spin),20.5,ink(CORAL,a),(side+3)/2)
			spark(O,146.0,21.0,ink(W,a),spin-0.15)
			burst(O,t,CORAL,11,142,0.9)
		"flashlight_mod":
			# A local aperture with a real caster direction, never a fullscreen blackout.
			var ray := axis.rotated(flip*0.18*sin(PI*t))
			var start := ray*minf(286.0,src.length())
			var perp := ray.orthogonal()
			poly([start,O+perp*79,O-perp*79],ink(Color("ffdea1"),a*0.29))
			seg(start,O+perp*79,ink(Y,a*0.64),1.7)
			seg(start,O-perp*79,ink(Y,a*0.64),1.7)
			halo(O,103.0,ink(Color("ffedb9"),a))
			ring(O,75.0-21.0*f,ink(D,a*0.83),28.0)
			ring(O,59.0-21.0*f,ink(Y,a*0.94),2.0)
			for i in 7:
				var angle := i*TAU/7.0+t
				seg(v(angle,58.0-18*f),v(angle+0.36,87.0-18*f),ink(W,a*0.47),1.5)
			note(O,22.0,ink(Y,a),1+beats%9)
		"touch_device_mod":
			var corner := Vector2(-117.0,-65.0)
			var x := Vector2(198.0,-27.0)
			var y := Vector2(36.0,131.0)
			var q := corner+x+y
			poly([corner,corner+x,q,corner+y],ink(D,a*0.47))
			beam([corner,corner+x,q,corner+y,corner],ink(B,a),3.0,0.46)
			var p := Vector2(7.0*flip,-8)
			disc(corner+y*0.5+x*0.045,3.4,ink(W,a))
			note(p,23.0,ink(MINT,a),1+beats%9)
			for i in 3:
				var u := k(t,0.104*i,1.0)
				ellipse(p,23.0+86.0*u,21.0+47.0*u,ink(C,a*(1-u)),3.2,-0.18)
			seg(Vector2(43,88),p,ink(W,a*0.49),15.0)
			disc(p,6.0,ink(ICE,a),0.79)
		"daidai_genome":
			# A genomic strip of orange peel untwists into two strands past the centre.
			for i in 17:
				var u := i/16.0
				var x := (u-0.5)*256.0
				var y := sin(u*TAU*1.58-4.0*t)*46.0
				var p := Vector2(x,y).rotated(-0.35)
				var q := Vector2(x,-y).rotated(-0.35)
				seg(p,q,ink(ICE,a*0.48),2.0)
				disc(p,3.7+2.3*sin(u*PI),ink(C,a),0.79)
				disc(q,4.9,ink(CORAL,a),0.84)
			for i in 6:
				var theta := i*TAU/6.0+f
				var p := v(theta,32.0+43.0*f)
				poly([p,p+v(theta-0.39,29),p+v(theta,34),p+v(theta+0.39,29)],ink(Y,a*0.81))
				seg(p,p+v(theta,31),ink(W,a),1.35)
		"ooparts":
			# The original cobalt geode fractures lengthwise around a small six-petal crystal.
			halo(O,122.0,ink(C,a*0.51))
			for i in 13:
				var theta := i*TAU/13.0+sin(i*3.1)*0.17+t*0.43
				var p := v(theta,(34.0+30.0*(i%2))*f)
				var outer := p+v(theta,58.0+23.0*sin(i*5.3))
				var l := p+v(theta-0.39,34)
				var r := p+v(theta+0.39,34)
				poly([p,l,outer],ink(INDIGO.lerp(V,i%4*0.18),a*0.88))
				poly([p,r,outer],ink(C.lerp(B,i%3*0.33),a*0.74))
				seg(p,outer,ink(W,a*0.77),1.3)
				seg(l,outer,ink(C,a),1.8)
			for i in 6:
				var theta := TAU*i/6.0-t
				ellipse(v(theta,14),17,6.5,ink(ICE,a),2.1,theta)
			spark(O,53,86,ink(W,a),t+0.1)
		"the_big_black":
			# A black vinyl core catches the seven original spectrum paths, one track per actual tick.
			var spin := t*4.5+beats*0.42
			var palette := [CRIMSON,CORAL,Y,LIME,C,B,V]
			for i in 7:
				var path := PackedVector2Array()
				for j in 17:
					var u := j/16.0
					path.append(Vector2(-207.0+169.0*u,(1.0-u)*(39.0*sin(6*u+spin+i*0.41)+i*10-27)))
				beam(path,ink(palette[i],a*0.82),2.3,0.23)
			disc(O,53.0,ink(Color("060714"),a*0.95))
			for i in 4:
				ring(O,28.0+7*i,ink(W,a*0.23),1.4,spin+i*0.32,4.9)
			disc(O,13.0,ink(P,a),0.73)
			disc(O,5,ink(D,a))
			for i in 7:
				ring(O,61.0+12*t,ink(palette[i],a),4.0,spin+i*TAU/7.0,0.76,0.57)
			for i in 5:
				tick(O,70.0+11*f,i*0.32-0.71,31.0+16.0*cos(i*7.0+spin),ink(W,a),2.7)
		"yomi_yori":
			# A thorn rose and six curving red petals grow out of a single white incision.
			halo(O,171,ink(CRIMSON,a*0.72))
			for i in 6:
				var theta := i*TAU/6.0+0.21*f
				var path := PackedVector2Array()
				for j in 17:
					var u := j/16.0
					var p := v(theta+1.22*u,13.0+142.0*u*f)
					path.append(p)
					if j%4==2:
						poly([p,p+v(theta+u,25.0),p+v(theta+u+1.63,11.0)],ink(CRIMSON,a))
				ribbon(path,ink(Color("900d38"),a),16.0)
				beam(path,ink(CRIMSON,a),3.2,0.8)
				ellipse(v(theta,46.0*f),47.0*f,16+8.0*t,ink(CORAL,a),1.7,theta+0.32)
			var edge := Vector2(166,-135)*f
			seg(-edge,edge,ink(CRIMSON,a),17.5,0.79)
			seg(-edge,edge,ink(W,a),4.5,1.0)
			spark(edge,43,13,ink(W,a),-0.68)
			burst(O,t,Y,16,167,0.47)
		"stream_attack":
			# The ancient chart splinters from above at each random target.
			var p := Vector2(flip*95,-142)
			var q := Vector2(flip*27,-63)
			var r := Vector2(flip*58,-67)
			beam([p,q,r,O],ink(CRIMSON,a),16.0,0.64)
			beam([p,q,r,O],ink(W,a),4.0,0.76)
			for i in 3:
				ellipse(Vector2(0,i*11),f*(77.0+i*34.0),f*(21+i*8.0),ink(P if i!=1 else W,a*(1.0-i*0.22)),3.2,flip*-0.13)
			for i in 5:
				var theta := 0.23+i*0.615+beats*0.23
				var pos := v(theta,87.0*f)
				beam([O,pos*0.53+Vector2(5,-8),pos*0.63+Vector2(-17,0),pos],ink(CORAL,a),2.3)
			spark(O,86.0,33.0,ink(W,a),-0.17)
