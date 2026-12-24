extends "res://Pippi/scenes/creature_visuals/performer/showpiece.gd"

func present(layer:int):
	if layer==1:
		at(n+v(-6,17),.2*wave,s)
		ball(v(-6,6),21,RED,1.8)
		poly([v(-17,1),v(-13,-14),v(-18,-24),v(5,-22),v(2,-8),v(15,1)],RED,1.6)
		line(v(-13,-10),v(6,-8),SUN,4)
		star(v(-10,7),10,PALE,5)
		xf()
	if layer!=2:return
	at(h+v(-2,-52).rotated(head),head,s)
	poly([v(-34,8),v(-39,-21),v(-53,-5),v(-49,-28),v(-31,-42),v(-7,-41),v(17,-32),v(31,-11),v(30,1)],RED,2)
	for j in 9:ball(v(-34+j*8,5-11*sin(.42*j)),7,PALE)
	ball(v(-52,-3+wave*3),10,PALE,1.4)
	xf()
	for j in (1 if light else 3):
		var jump:=smoothstep(-22+8*j,3+7*j,dt)
		var pos:Vector2=(n-v(2,21)).lerp(f+v(30+36*j,-6+9*(j%2)),jump)-v(0,81*sin(jump*PI))
		at(pos,(1-jump)*2.4+.19*(j-1),s*jump)
		var color:Color=[MINT,PINK,BLUE][j]
		panel(-15,-10,30,25,color,1.4,2)
		panel(-17,-15,34,8,color.lightened(.3),1.6,1.3)
		box(-3,-14,6,29,SUN)
		for side in [-1,1]:ring(v(side*5,-18),4,SUN,2.7)
		xf()

func tea(layer:int):
	if layer!=1:return
	var sip:=smoothstep(-16,-2,dt)*(1-smoothstep(8,24,dt))
	var pos:=center+v(.6,-3)
	var mouth:=h+v(13.5,-11.2).rotated(head)
	var turn:=-.32*sip
	pos=pos.lerp(mouth+v(9.1,9.0).rotated(turn),sip)
	# The rim follows the lips during the sip. Vapour drifts up and away
	# from the mouth during the breath just before the cup touches it.
	for i in 3:
		var delta:=fposmod(age*1.71+i*.35,1)
		var blow:=smoothstep(-21,-13,dt)*(1.0-smoothstep(-12,0,dt))
		var opacity:=s*sin(PI*delta)*(.63-.37*sip)
		var q:=pos+v(4+29*delta*blow+7*sin(age*8+i),-14-28*delta)
		q.x+=sip*(15+delta*9)
		Art.stamp(a,&"Steam",q,v(21,34)*(.44+.86*delta),.18*sin(age*4+i),opacity,i==1)
	Art.stamp(a,&"Tea",pos,v(33,26)*s,turn,s)
	if dt>10:
		for i in 3:
			var x:=clampf((dt-10-i*4)/28.0,0,1)
			var q:=mouth+v(13+27*x+8*i,-40*x-7*i)
			Art.stamp(a,&"Blossom",q,v(11,12)*sin(x*PI),x*4+i,.82*s)

func cinema(layer:int):
	if layer==1:
		at(n+v(10,-7),.05,s)
		poly([v(-18,-13),v(18,-13),v(12,20),v(-12,20)],RED,1.8)
		for i in [-1,0,1]:
			var x:float=i*9
			line(v(x,-12),v(x*.8,19),PALE,4.1)
		for i in 12:ball(v(-14+i%6*6,-12-(i/6)*4+sin(i*7)*2),4.4,SUN if i%3 else PALE,.7,TAN)
		xf()
	if layer!=2:return
	at(h+v(8,-23).rotated(head),head,s)
	for side in [-1,1]:
		var x:float=side*12
		panel(x-11,-8,22,17,fade(RED if side<0 else AQUA,.73),2.8,3,PALE)
		line(v(x-5,4),v(x,-5),fade(PALE,.8),1.4)
	line(v(-2,0),v(2,0),PALE,3)
	line(v(-23,0),v(-31,-4),PALE,2.2)
	xf()
	ball(f+v(-2,-6),s*4*(1-smoothstep(1,6,dt)),SUN,1.1)

func fire(layer:int):
	if layer!=0:return
	var p:=v(108,-46)
	at(p,0,s)
	for i in 2:
		var y:=i*2-1
		line(v(-24,5*y),v(23,-6*y),INK,9)
		line(v(-24,5*y),v(23,-6*y),TAN,6)
	ball(v(0,-16),38,fade(HONEY,.18))
	for j in range(-2,3):
		var x:=6*j
		var peak:=27+7*sin(age*14+j)+4*cos(j*7.2)
		poly([v(x-8,2),v(x+3*wave,-peak),v(x+8,-2)],HONEY)
		poly([v(x-5,0),v(x,-peak*.71),v(x+4,0)],SUN)
	arc(v(0,-37),17,PI,TAU,DARK,3)
	panel(-18,-39,36,20,DARK,1.9,8)
	line(v(-22,-39),v(22,-39),PAPER,4)
	for i in 3:
		var x:=fposmod(age*1.2+.33*i,1)
		ball(v(-4+sin(x*7+i)*4,-57-34*x),2+5*x,fade(PALE,.58*(1-x)))
	xf()
	at(v(-72,-39),0,s)
	ball(v(0,2),35,fade(SUN,.16))
	ring(v(0,-15),11,DARK,2.2)
	panel(-9,-12,18,25,Color("ffdb84"))
	for j in [-1,1]:box(-13,14*j-3,26,6,TAN,1.2)
	glint(v(0,1),7,SUN)
	xf()

func backpack(layer:int):
	if layer!=2:return
	var pos:=h+v(3,-61-7*wave)
	var mid:=pos+v(0,2+4*sin(age*14))
	at(mid,head*.5-.1,s)
	panel(-44,-17,88,38,Color("624467"),2.1,8)
	panel(-41,-15,83,20,Color("995480"),1.6,5)
	line(v(-37,-12),v(37,-12),PINK,1.4)
	for i in [-1,1]:
		box(i*25-4,-5,8,17,DARK,1)
		box(i*25-4,0,8,6,SUN,1)
	star(v(0,-4),9,SUN,5,-PI*.5)
	xf()
	for i in 4:
		var d:=fposmod(age*2.88+i*.25,1)
		var p:=mid+v(-30+i*19,-25-51*(1-d))
		ball(p,7*s,PALETTE[i],1.6,PALE)
		if d>.85:glint(p+v(0,8),6*s,SUN)

func clover(layer:int):
	if layer!=2:return
	var p:=f+v(5,-6)
	var top:=p+v(9+wave*4,-35)
	line(p,top,INK,4)
	line(p,top,MINT,2.1)
	for i in 4:
		var theta:=i*PI*.5+age*.42
		var q:=top+Vector2.from_angle(theta)*10
		at(q,theta-PI*.5,s*smoothstep(-18+i*4,-7+i*4,dt))
		heart(v(0,0),10,MINT if i!=3 else Color("cef05b"))
		xf()
	ball(top,4*s,SUN)
	glint(top+v(8,-16),s*5*hit,SUN)

func sticks(layer:int):
	if layer!=1:return
	for i in 2:
		var p:=n if not i else f
		var tint:=PINK if not i else AQUA
		var side:=1 if i else -1
		var th:=side*(.48+.36*sin(age*8+.46*i))
		at(p,th,s)
		line(v(0,-2),v(0,-43),fade(tint,.25),16)
		line(v(0,6),v(0,-45),INK,8)
		line(v(0,-5),v(0,-44),tint,6)
		line(v(-1,-9),v(-1,-41),PALE,2.2)
		panel(-5,-5,10,5,PAPER,1.2,1)
		xf()

func podium(layer:int):
	if layer==0:
		at(v(0,0),0,s)
		panel(-50,-25,105,26,DARK,1.6)
		box(-52,-25,109,6,SUN,1.2)
		digits(v(1,-10),1,SUN,1.52)
		xf()
		confetti()
	if layer==1:
		at(n,-.18+.08*wave,s)
		for x in [-1,1]:ring(v(x*14,-24),8,HONEY,3)
		panel(-5,-18,10,22,SUN)
		panel(-12,4,24,7,TAN)
		poly([v(-17,-34),v(17,-34),v(12,-15),v(3,-10),v(-3,-10),v(-12,-15)],SUN,1.8)
		star(v(0,-23),8,RED,5,-PI*.5)
		glint(v(14,-32),7,PALE)
		xf()

func confetti():
	for i in 21:
		var theta:=i*2.31
		var point:=v(-109+fposmod(i*31.1+age*17,227),-282+fposmod(i*42+age*138,220))
		line(point,point+Vector2.from_angle(theta+8*age)*7,fade(PALETTE[i%5],s),2.66)

func timer(layer:int):
	if layer!=0:return
	var p:=v(125,-157)
	var q:=1.0-pow(1-u,3)
	at(p,.07*(1-q),s)
	for i in [-1,1]:
		line(v(i*29,-44),v(i*29,44),TAN,5)
		panel(-36,i*43-5,72,10,HONEY)
		poly([v(-24,i*38),v(24,i*38),v(20,i*19),v(4,i*2),v(-4,i*2),v(-20,i*19)],fade(AQUA,.16),2,ICE)
	var fill:=lerpf(29,12,q)
	poly([v(-fill*.57,-fill),v(fill*.57,-fill),v(0,0)],SUN)
	line(v(0,-2),v(0,33),SUN,1.36)
	poly([v(-21,37),v(0,37-19*q),v(21,37)],SUN)
	xf()

func dissolve(layer:int):
	if layer!=2:return
	var wipe:=s*smoothstep(-23,1,dt)*(1-smoothstep(8,28,dt))
	var edge:=-104+173*wipe
	for i in 41:
		var q:=fposmod(age*1.4+i*.293,1)
		var pos:=v(edge+q*59,-251+(i*73)%222)
		pos.x-=.19*(pos.y+120)
		var r:=s*(1.3+5.1*absf(sin(i*4)))*(1-q)
		star(pos,r,fade(SUN if i%3 else PAPER,s*(1-q)),4,q*PI)
	var loc:=v(101+12*wipe,-182)
	var theta:=.14*wave
	at(loc,theta,s)
	a.draw_texture_rect(BADGES[0],Rect2(-23,-23,46,46),false,Color(1,1,1,s))
	xf()
	arc(loc,31,-1.6,-1.6+TAU*maxf(.002,wipe),fade(SUN,s),2.1)
	glint(loc+Vector2.from_angle(-1.6+wipe*TAU)*31,s*6,PAPER)

func drum(layer:int):
	if layer==0:
		at(hip+v(56,24),0,s)
		panel(-35,-15,70,34,RED,2,6)
		for i in 4:
			line(v(-28+i*15,12),v(-21+i*15,-9),PAPER,2)
			line(v(-21+i*15,-9),v(-14+i*15,12),PAPER,2)
		xf(hip+v(56,8),0,v(1,.38)*s)
		ball(v(0,0),36,Color("ffdab9"),3,INK)
		ring(v(0,0),31,TAN,2)
		xf()
	if layer==1:
		var b:=(absf(wave))
		var q:=hip+v(46,4-21*(1-b))
		line(n,q,INK,6)
		line(n,q,SUN,3)
		ball(q,4.2,PINK,1.1)
		if b>.71:pulse(q,-1,13,fade(SUN,s*(b-.71)/.29))

func fan(layer:int):
	if layer!=1:return
	at(n,-.62+.42*sin(age*26),s)
	var spread:=1.08*s
	for j in 8:
		var q:=-PI*.5+spread*(-1+.25*j)
		var p:=Vector2.from_angle(q)
		var e:=Vector2.from_angle(q+spread*.25)
		poly([p*13,p*44,e*44,e*13],PINK if j%2 else PALE,1)
		line(v(0,4),p*42,TAN,1.4)
	xf()
	ball(h+v(23,-12),2.4*s,AQUA)

func alarm(layer:int):
	if layer!=0:return
	at(v(108,-181)+v(3*sin(age*64),-5*absf(sin(age*20))),sin(age*44)*.21,s)
	for i in [-1,1]:
		ball(v(i*20,-25),12,RED,2)
		line(v(i*13,14),v(i*21,33),DARK,5)
	ball(v(0,0),29,PINK,2)
	ball(v(0,0),23,PALE,1.6)
	line(v(0,-17),v(0,0),INK,2.5)
	line(v(0,0),v(14,5),RED,2.5)
	pulse(v(-7,-4),-2.65,36,SUN)
	pulse(v(7,-4),-.46,36,SUN)
	xf()

func sunrise(layer:int):
	if layer!=0:return
	var top:=v(47,-118-86*k)
	for i in 14:
		var axis:=Vector2.from_angle(i*TAU/14+age*.26)
		poly([top+axis.rotated(.08)*35,top+axis*(54+(i%3)*13),top+axis.rotated(-.08)*35],fade(SUN,.65*s))
	ball(top,50*s,fade(HONEY,.23))
	ball(top,28*s,SUN,2,PALE)
	for j in 3:
		var edge:=v(40+wave*5-15*j,-125+j*7)
		line(edge,edge+v(97,0),fade(ICE,s*(1-j*.24)),3)

func chances(layer:int):
	if layer!=2:return
	for i in (1 if light else 2):
		var p:=f+v(8+31*i,-37-6*wave)
		if s>.07:heart(p,(10+2*wave)*s,MINT)

func everyday(layer:int):
	match id:
		&"padoru":present(layer)
		&"break_section":tea(layer)
		&"cinema_mod":cinema(layer)
		&"camp_overtime":fire(layer)
		&"save_me":backpack(layer)
		&"harumachi_clover":clover(layer)
		&"supporter":sticks(layer)
		&"number_one":podium(layer)
		&"half_time_mod":timer(layer)
		&"hidden_mod":dissolve(layer)
		&"hit_sound":drum(layer)
		&"heat_abnormal":fan(layer)
		&"kyu_kurarin":alarm(layer)
		&"new_beginnings":sunrise(layer)
		&"easy_mod":chances(layer)
