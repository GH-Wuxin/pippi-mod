extends "res://Pippi/scenes/creature_visuals/performer/limelight.gd"
const CHARTS=[
	&"strike_pippi",&"combo",&"jump",&"high_ar",&"stream",
	&"opener",&"full_screen_jump",&"ending_spike",&"combo_x2",&"side_to_side",
	&"aim_lock",&"wait_for_approach",&"stream_attack",&"speed_change",&"low_ar",
	&"doubletap",&"rest_slider",&"snap_stop",&"accelerando",&"off_beat",
	&"follow_points",&"double_note",&"slider_tick",&"pen_lift",&"guide_ring",
	&"new_combo",&"slider_tail"
]

func text_at(p:Vector2,what:String,height:float,c:Color,alpha:float,rotation:=0.0):
	if alpha<.02 or height<2:return
	var font:=ThemeDB.fallback_font
	var width:=font.get_string_size(what,HORIZONTAL_ALIGNMENT_LEFT,-1,56).x
	var scale0:=height*.023
	var at0:=v(-width*.5,(font.get_ascent(56)-font.get_descent(56))*.5)
	var upright:float=-1 if a.get_global_transform_with_canvas().determinant()<0 else 1
	xf(p,rotation,v(upright,1)*scale0)
	a.draw_string(font,at0+v(1.8,3),what,HORIZONTAL_ALIGNMENT_LEFT,-1,56,fade(NIGHT,.62*alpha))
	a.draw_string(font,at0,what,HORIZONTAL_ALIGNMENT_LEFT,-1,56,fade(c,alpha))
	xf()

func ghost_note(p:Vector2,r:float,hue:Color,index:int,start:float,q:float):
	var fade0:=smoothstep(start-.78,start-.28,q)*(1-smoothstep(start+.05,start+.55,q))
	var travel:=smoothstep(start-.78,start,q)
	var snap:=smoothstep(start,start+.25,q)
	Silk.note(a,p,r*(1+.23*snap),hue,index,s*fade0,1-travel)
	if snap>0 and fade0>.1:Silk.glimmer(a,p,IVORY,snap,s*fade0)

func guide(p:Vector2,b:Vector2,z:Vector2,dots:int,color:Color,phase:float,opacity:float):
	for i in range(1,dots+1):
		var frac:=float(i)/(dots+1)
		var size:=1.7+2.4*maxf(0,1-absf(phase-frac)*5)
		var xy:=curve3(p,b,z,frac)
		Silk.wash(a,Silk.SOFT,xy,size*2,size*2,0,color,.85*opacity)
		Silk.wash(a,Silk.DISC,xy,size*.57,size*.57,0,Color.WHITE,opacity)

func pen_hit():
	var flying:=id==&"high_ar"
	var waiting:=id==&"wait_for_approach"
	var intro:=id==&"opener"
	var tint:=Color("32e3af") if flying else PINK
	var val:=smoothstep(-6 if flying else (-25 if waiting else -12),0,dt)
	var q:=stroke_time(.235)
	var mark:=imprint if beat>=0 else v(124,-177).lerp(imprint,val)
	var r:=(17 if id==&"strike_pippi" else 24)+7*q
	var power:=s*(1.0-q)
	if intro:
		var send:=smoothstep(2,19,dt)
		ticket(mark+v(51-32*send,-8-37*send),PINK,.16-.33*send,1.28*s*send,0)
		for j in 6:
			var phase:=fposmod(age*.66+.373*j,1)
			Art.stamp(a,&"PinkPetal",mark+v(-62+24*j+8*sin(phase*5+j),-55+107*phase),v(12,9),phase*4+j,s*sin(PI*phase))
	if id==&"strike_pippi":
		Silk.wash(a,Silk.SURFACE,mark,r,r,0,tint,power)
		Silk.wash(a,Silk.RIM,mark,r,r,0,Color.WHITE,power)
	else:
		Silk.note(a,mark,r,tint,1,power,1-val)
		if flying:
			for j in 3:
				var rr:=r+8+11*j+8*(1-val)
				Silk.wash(a,Silk.RIM,mark,rr,rr,0,tint,power*(.38-.09*j))
	if beat<0:return
	for i in 6:
		var ray:=Vector2.from_angle(-1.6+.64*i)
		Silk.streak(a,mark+ray*r*q,mark+ray*(r+10+4*(i%3)),2.6,tint,(1-q)*s)
	Silk.glimmer(a,mark,tint,1.28-q,power)

func pairs():
	var jump:=id==&"jump" or id==&"full_screen_jump"
	var flip:=id==&"side_to_side"
	var twice:=id==&"combo_x2"
	var low:=id==&"combo"
	var tint:=MOSS if jump else (SUN if flip else (BLUE if twice else PINK))
	var q:=stroke_time(.27)
	var p:=v(96,-154) if beat<0 else imprint
	var other:=p+v(53,-17) if not jump else v(154,-243)
	if jump or flip:
		p=v(-52,-92 if jump else -143)
		other=v(128,-232 if jump else -129)
		if id==&"jump":
			p=v(56,-239)
			other=imprint if beat>=0 else v(142,-126)
		if id==&"full_screen_jump":other.y=-190
	if beat>=1 and not jump and not flip:p-=v(49,-13)
	if beat>=1 and not jump and not flip:other=imprint
	if low:other.y-=19
	var centre:=p.lerp(other,.5)+v(0,-28 if flip else (29 if low else 9))
	guide(p,centre,other,9 if jump or flip else 4,tint,clampf(progress,0,1),s*(1-.6*q))
	var ar:=1-smoothstep(-14,1,dt)
	for j in 2:
		var pt:=other if j else p
		var strike0:=beat%2==j and beat>=0
		var k0:=q if strike0 else .0
		var amt:=s*(1.0-k0)
		if j==0 and beat>=1:amt*=.35 if twice else 0
		if id==&"jump" and beat>=0:amt=.63*s if j==0 else s*(1-q)
		var r:=17+4*k0
		Silk.note(a,pt,r,tint,1+j,amt,ar if j==0 else .35*(1-smoothstep(.55,1.5,progress)))
		if (strike0 and id!=&"jump") or (j==1 and id==&"jump" and beat>=0):Silk.glimmer(a,pt,IVORY,1.18*(1-q),amt)
	if twice:
		text_at(centre-v(0,26),"2x",24,IVORY,s)
		var lerp0:=smoothstep(.6,1.6,progress)
		Silk.glimmer(a,curve3(other,centre,p,lerp0),ICE,.7,s*sin(PI*lerp0))

func stream_notes():
	var tail:=id==&"ending_spike"
	var fast:=id==&"stream"
	var focus:=imprint if beat>=0 else v(115,-169).lerp(imprint,smoothstep(-10,0,dt))
	var q:=stroke_time(.21)
	if tail:
		focus=v(111,-143)
		var ramp:=smoothstep(-17,1,dt)
		var last:=clampi(int(smoothstep(-8,10,dt)*13),0,13)
		var next:=focus
		for i in range(13,-1,-1):
			var p:=focus+v(28*sin(float(i)*.54),-8.27*i)
			if i>=last:
				var hue:=Color("ffad3d").lerp(Color("f33c5c"),float(i)/13)
				Silk.note(a,p,10,hue,1+i%7,.98*s*(1-q))
				next=p
		Silk.glimmer(a,next,SUN,.8,s*(1-q))
		var tip:=focus+v(48,-130)
		Silk.streak(a,tip-v(97*ramp,0),tip,2,SUN,s)
		Silk.glimmer(a,tip,SUN,.61,s*ramp)
		return
	var rounds:=clampi(a.play.total,3,10)
	var shift:=progress-floorf(progress)
	var count:=mini(rounds,7)
	if beat>=0:count=clampi(a.play.total-beat,1,count)
	for j in range(count-1,-1,-1):
		var i:=float(j)-shift
		var at0:=focus+v(11*i,-10*i) if fast else focus+v(12*i,24*sin(.52*i))
		var c:=Color("f54280") if not fast else BERRY
		var amt:=s*((1-q) if beat>=0 and j==0 else .98)
		Silk.note(a,at0,10.8 if fast else 13.6,c,(maxi(0,beat)+j+1)%10 if fast else 0,amt)
	if beat>=0:Silk.glimmer(a,focus,PINK,1.22-q,(1-q)*s)

func slider():
	var rest0:=id==&"rest_slider"
	var lock:=id==&"aim_lock"
	var tick0:=id==&"slider_tick"
	var guard0:=id==&"slider_tail"
	var seg:=v(75,-135)
	var bend:=v(128,-211)
	var finish:=v(185,-164)
	var base:=Color("242641")
	var col:=BLUE
	var flow0:=smoothstep(-16,8,dt)
	if lock:
		finish=imprint.lerp(v(147,-177),.1)
		seg=finish-v(89,-48)
		bend=finish-v(34,-6)
		flow0=smoothstep(-16,0,dt)
	elif tick0:
		seg=v(69,-128)
		finish=v(177,-208)
		bend=seg.lerp(finish,.5)
		col=MINT
	elif rest0:
		bend=v(122,-121)
		seg=v(60,-153)
		finish=v(195,-169)
		flow0=smoothstep(-23,20,dt)
		col=SUN
	elif guard0:
		bend=v(139,-109)
		finish=v(108,-157)
		seg=v(189,-230)
		flow0=smoothstep(-16,0,dt)
	else:bend=v(188,-142)
	var path:=PackedVector2Array()
	for i in 29:path.append(curve3(seg,bend,finish,i/28.0))
	for item in [[Color("08091b"),37,.31],[Color.WHITE,32,1],[base,28,1]]:
		var width:float=item[1]*s
		strip(path,fade(item[0],s*item[2]),width)
		for point in [seg,finish]:ball(point,width*.5,fade(item[0],s*item[2]))
	for i in range(1,7):
		var pos:=curve3(seg,bend,finish,i/7.0)
		var amt:=smoothstep(-.04,.0,i/7.0-flow0)
		if amt>.02:ball(pos,(1.5 if not tick0 else 2.1)*s,fade(PALE,s*amt))
	var ball0:=curve3(seg,bend,finish,flow0)
	var r:=13.3*s
	Silk.note(a,ball0,r,col,0,s)
	Silk.wash(a,Silk.RIM,ball0,r*2.16,r*2.16,0,SUN,s)
	Silk.glimmer(a,ball0+v(-4,-3),Color.WHITE,.52,s)
	if guard0 or rest0:
		var extend:=smoothstep(.77,1.0,flow0)
		Silk.wash(a,Silk.SURFACE,ball0,33,28+29*extend,.1,ICE,s*extend)
		Silk.sheen(a,ball0,v(33,28+29*extend),.1,-1.93,1.33,ICE,s*extend,2.4)

func line_change():
	var red:=id==&"accelerando"
	if id==&"off_beat":
		var error:=band(dt,-14,-1,5,17)
		var tap:=v(107,-145)
		var shift0:=v(153,-177)+v(16,-18)*error
		Art.stamp(a,&"Switches",tap,v(68,39),.04,s)
		Silk.note(a,shift0,23,RED,1,s,1-smoothstep(-15,4,dt))
		Silk.streak(a,tap,shift0,2.6,RED,s*error)
		Silk.glimmer(a,tap+v(5,0),RED,.87,error*s)
		return
	var x:=v(134,-178)
	var sweep:=smoothstep(-16,12,dt)
	var point:=x+v(139*sweep-74,0)
	Silk.streak(a,x-v(92,0),x+v(96,0),2,IVORY,.65*s)
	for j in 9:
		var first:=j<3
		var hue:=BLUE if first else (Color("ff4852") if red else HONEY)
		var pos:=x+v((j-3)*(24 if first else 14),0)
		var charge:=maxf(0,1-absf(point.x-pos.x)/14)
		Silk.note(a,pos,(10.0 if first else 8.0)+2*charge,hue,j+1 if first else j-2,s)
		if charge>.02:Silk.glimmer(a,pos,hue,charge*.55,charge*s)
	if red:
		panel(x.x-8,x.y-50,16,24,fade(NIGHT,s),0,3)
		Silk.wash(a,Silk.SOFT,x-v(0,39),25,25,0,RED,s)
		Silk.note(a,x-v(0,39),6.5,RED,0,s)
	Silk.streak(a,point-v(0,40),point+v(0,27),2.7,RED if red else IVORY,s)

func arc_group():
	if id==&"doubletap":
		press_keys(0)
		for i in 2:
			var btn:=v(86+28*i,-185-22*i)
			ghost_note(btn,19,AQUA,i+1,0,(t-21-8*i)/16)
			Silk.streak(a,v(55+38*i,-122),btn,2.3,AQUA,s*band(t,16+8*i,21+8*i,23+8*i,29+8*i))
	elif id==&"low_ar":
		for j in range(3,-1,-1):
			var pos:=v(93+12*j,-137-15*j)
			var t0:=smoothstep(-27+4*j,3+4*j,dt)
			Silk.note(a,pos,17,BLUE,1+j,s*(1-t0*.56))
			var size:=18+41*(1-t0)
			Silk.wash(a,Silk.RIM,pos,size,size,0,SUN if j%2 else RED,s*.79)
	elif id==&"new_combo":
		var gain:=smoothstep(-9,6,dt)
		var cards0:bool=light and a.play.combo_before>=100
		for i in 2:
			Silk.note(a,v(73+22*i,-127-18*i),16,BLUE,i+7,s*(1-.86*gain))
		var p:=v(145,-175)
		Silk.note(a,p,23,PINK,1,gain*s,1-gain)
		if cards0:
			for j in (3 if plus else 2):
				ticket(p.lerp(f+v(18*j,4*j),gain),PINK,(j-1)*.29,s*gain,1)
	elif id==&"follow_points":
		var l:=imprint if beat>=0 else v(129,-180)
		var q0:=smoothstep(-3,12,dt)
		var home:=v(60,-145)
		var p0:=v(124,-105)
		guide(l,p0,home,8,SUN,q0,s)
		Silk.note(a,l,18,HONEY,2,(1-q0)*s)
		Silk.note(a,home,15,HONEY,1,(1-q0)*s)
		ticket(curve3(l,p0,home,q0),AQUA,-.28*q0,s*q0,1)
	else:
		var rise:=id==&"pen_lift"
		var p1:=v(87,-116) if rise else imprint
		var q1:=smoothstep(-4,21,dt)
		var c:=Color("ffab81") if rise else AQUA
		Silk.streak(a,p1-v(68,0),p1+v(64,0),3.1,c,s)
		Silk.wash(a,Silk.SOFT,p1,69,23,0,c,.5*s)
		for j in 3:
			var phase:=clampf(1.29*q1-.14*j,0,1)
			if phase<=.01:continue
			if rise:
				Silk.wash(a,Silk.RIM,p1,58*phase,12*phase,0,c,s*(1-phase))
			else:
				Silk.sheen(a,p1-v(0,18),v(24+j*6,27+j*6),-.55,-1.27+phase,1.89+phase,ICE,s*(1-phase),3.4)
		Silk.glimmer(a,p1,IVORY,(1-q1),s)
		if rise:
			var tip:Vector2=a.d.nib
			Silk.streak(a,p1,p1+(tip-p1)*v(.4,-.36),3.3,c,.71*s)

func chart_objects(layer:int):
	if layer!=0:return
	keep_stamp(layer)
	match id:
		&"opener",&"strike_pippi",&"wait_for_approach",&"high_ar":pen_hit()
		&"combo",&"jump",&"full_screen_jump",&"side_to_side",&"double_note",&"combo_x2":pairs()
		&"stream",&"stream_attack",&"ending_spike":stream_notes()
		&"rest_slider",&"slider_tick",&"slider_tail",&"aim_lock",&"guide_ring":slider()
		&"speed_change",&"accelerando",&"off_beat":line_change()
		_:arc_group()
