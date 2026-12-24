extends "res://Pippi/scenes/creature_visuals/performer/atmosphere.gd"
const SCORES=[
	&"farm_pp",&"map_bounty",&"hand_speed",&"warmup",&"miss",
	&"bonus_pp",&"salvage_combo",&"hit_three_hundred",&"double_time_mod",&"relax_mod",
	&"ready",&"burning_heart",&"burst",&"bp_fifty",&"combo_break",
	&"autopilot_mod",&"number_one",&"freedom_dive",&"count_in",&"offset_shift",
	&"score_push",&"muscle_memory"
]

# A result panel is always a staged graphic, never a replacement for the
# player's score HUD. The #1 callout and 50th slot are the card names.
func strip_rank(p:Vector2,label:String,grade:String,hue:Color,alpha:float,wide:=1.0):
	if alpha<.012:return
	var sz:=v(66*wide,18)*(.86+alpha*.14)
	var r:=sz.x
	at(p)
	panel(-r,-sz.y,2*r,2*sz.y,fade(NIGHT,alpha),1.4,6,fade(hue,.71*alpha))
	panel(-r+2,1-sz.y,2*r-4,sz.y-1,fade(hue,.35*alpha),0,5)
	box(-r+4,sz.y-4,(2*r-8)*k,1.85,fade(hue,alpha))
	xf()
	text_at(p+v(15-r,0),grade,19,SUN,alpha)
	text_at(p+v(6,0),label,13,PALE,alpha)
	mote(p+v(r-9,0),4,hue,alpha)
	Silk.streak(a,p+v(4-r,1-sz.y),p+v(r-12,1-sz.y),1.47,hue,alpha)

func results(layer:int):
	if layer!=0:return
	var q:=smoothstep(-20,0,dt)
	var after:=smoothstep(0,25,dt)
	var win:=id==&"number_one"
	var gain:=id==&"score_push"
	var pay:=id==&"farm_pp"
	var place:=v(137,-161)-v(0,(87 if gain or win else 23)*q)
	if win:
		strip_rank(place,"#1  pippi","S",PINK,s)
		for i in 8:
			var w:=fposmod(i*.63+age*.76,1)
			mote(place+v(68*cos(7*i),67*w-36),2.9,SUN,s*sin(PI*w))
		for i in 2:
			Art.stamp(a,&"Leaf",place+v(67*(2*i-1),12),v(17,21),.37*(2*i-1),s,i==1,SUN)
		return
	if gain or id==&"bp_fifty":
		for j in 3:
			var loc:=place+v(14*(j+1),30*(j+1)-43*q)
			if gain:loc=place-v(-8*j,25+j*17)
			at(loc)
			panel(-51,-8,102,15,fade(INK_BLUE,s*.81),1,2,fade(MAUVE,s*.7))
			box(-44,-2,33+9*j,3,fade(PALE,.53*s))
			box(32,-2,13,3,fade(MAUVE,.85*s))
			xf()
		strip_rank(place,("pippi  BPM" if gain else "#50   +pp"),"S" if gain else "A",PINK if gain else SURF,s)
		for j in 7:
			var z:=smoothstep(-19+j,5+j,dt)
			var pos:=curve3(n,place+v(-8+7*j,82),place-v(44-10*j,0),z)
			mote(pos,4,PINK if gain else SUN,s*sin(PI*z))
		Silk.glimmer(a,place+v(51,-15),SUN,1.03,s*(1-after))
		return
	if id==&"bonus_pp":
		for j in 3:
			var center0:=f+v((j-1)*25*q,-24+6*absf(j-1))
			var rot:=(j-1)*.32*q
			at(center0,rot,s)
			panel(-17,-23,36,45,Color("402349"),1.62,3,PALE)
			for z in 4:box(-13,3+z*3,14+7*(z%2),1.28,PALETTE[(j+z)%5])
			xf()
			text_at(center0-v(0,7),["B","A","S"][j],16,[AQUA,MINT,SUN][j],s,rot)
		text_at(f+v(73,-19-15*after),"+pp",17,MINT,s*q)
	elif pay:
		strip_rank(place,"+ pp","S",Color("cb3f96"),s,.76)
		Silk.glimmer(a,place+v(-31,-13),SUN,1,k*s)
	else:
		pay_day(layer)
		var centre:=v(144,-137)
		Silk.wash(a,Silk.RIM,centre,17,17,-.37,RED,s*q)
		text_at(centre,"PP",11,RED,s*q,-.29)

func red_miss(p:Vector2,z:float,alpha:float):
	if z<.02 or alpha<.008:return
	Silk.wash(a,Silk.SOFT,p,72*z,58*z,0,Color("ed2e4f"),alpha*.81)
	for i in [-1,1]:
		var from:=v(-15,15*i)*z
		Silk.streak(a,p+from,p-from,11.4*z,RED,alpha)
		line(p+from,p-from,fade(Color("ff2e49"),alpha),9*z)
		line(p+from,p-from,fade(IVORY,alpha),5.23*z)

func judgement(layer:int):
	if layer!=0:return
	var broken:=id==&"combo_break"
	var clutch:=id==&"salvage_combo"
	var perfect:=id==&"hit_three_hundred"
	var burning:=id==&"burning_heart"
	var q:=smoothstep(-13,0,dt)
	var b:=smoothstep(0,16,dt)
	var spot:=v(161,-181) if id==&"miss" else v(115,-187)
	var fall:=v(0,b*b*49)
	var pop:=1+.43*sin(PI*q)-.23*b
	if clutch or broken:
		var amount:int=a.play.combo_before
		var txt:=str(amount)+"x" if amount>0 else "Combo"
		text_at(spot+v(-8,34+b*8),txt,17,PALE,s*(1-b if broken else 1.0),b*.18 if broken else 0.0)
		if clutch:
			Silk.wash(a,Silk.SOFT,spot-v(18,0),49,29,0,MINT,s*q)
			text_at(spot-v(21,0),"100",21*pop,MINT,s*q)
			text_at(spot+v(36,7),"50",22,SUN,s*smoothstep(-3,6,dt))
		else:
			red_miss(spot,pop*.91,s*q*(1-b*.76))
		for j in (2 if clutch else 1):
			var amt:=smoothstep(-6+9*j,6+9*j,dt)
			var pos:=center+v(11+11*j,3)
			Silk.wash(a,Silk.SURFACE,pos,28*amt,47*amt,-.08,ICE,s*amt)
			Silk.sheen(a,pos,v(28.1,47.1),-.08,-1.54,1.6,ICE,s*amt,2.51)
		return
	if perfect:
		Silk.wash(a,Silk.SOFT,spot,77,41,0,Color("21c9fc"),q*s)
		text_at(spot-v(0,10*b),"300",36*pop,ICE,q*s)
		Silk.glimmer(a,spot+v(42,-16-10*b),Color.WHITE,.86,s*q)
		for i in 5:
			var z:=fposmod(age*.83+.61*i,1)
			mote(spot+v((i-2)*25,31-64*z),2.6,ICE,s*sin(z*PI))
		return
	var pos0:=spot+fall
	if burning:
		var seed:=f+v(12,-24)
		jewel(RUBY,seed,(37+8*wave)*s,0,s)
		ticket(spot.lerp(seed,q),RED,.19,s*(1-q),0)
		for i in 12:
			var t0:=fposmod(.73*i+age,1)
			mote(seed+v(21*sin(i*5.3+2*t0),-43*t0),3,SUN,s*sin(t0*PI))
		red_miss(spot+v(14,5),.58,s*q*(1-b))
		Silk.sheen(a,seed,v(33,41),.14,-1.6,1.6,ICE,s*b,2.72)
	else:
		ticket(spot+fall*1.48,PINK,-b-.2,s*(1-b),0)
		red_miss(pos0,pop,s*q*(1-.79*b))

func machine(layer:int):
	if layer!=0:return
	var warm:=id==&"warmup"
	var easy:=id==&"relax_mod"
	var memory:=id==&"muscle_memory"
	var p:=v(145,-184)
	var hue:=PINK if easy or warm else (AQUA if not memory else SUN)
	var x0:=smoothstep(-15,6,dt)
	at(p,0,s)
	panel(-33,42,67,6,INK_BLUE,1)
	box(-6,23,13,22,INK_BLUE)
	panel(-59,-43,118,77,Color("161728"),1.9,5,INK)
	panel(-55,-39,110,66,hue.darkened(.76),1.24,3,hue)
	for i in 5:
		box(-50,-35+i*12,99,1,fade(hue,.18))
	xf()
	Silk.wash(a,Silk.SOFT,p,74,53,0,hue,s*.42)
	if memory:
		text_at(p-v(0,12),"300",22,ICE,s)
		text_at(p+v(0,9),"727x",11,PALE,s)
		# Cat leaning in from behind the working shoulder.
		var c:=h+v(-64+14*k,-12)
		var fur:=Color("2a253a")
		for side in [-1,1]:
			var q:=c+v(11*side,-8)
			poly([q+v(-5,3),q+v(4*side,-13),q+v(6,4)],fade(fur,s))
			poly([q+v(-3,1),q+v(3*side,-8),q+v(3,1)],fade(PINK,s))
		Silk.wash(a,Silk.DISC,c,17,14,.18,fur,s)
		Silk.wash(a,Silk.GLASS,c+v(3,7),10,6,.18,PAPER,s)
		for side in [-1,1]:arc(c+v(7*side,-1),3,-2.9,-.26,fade(SUN,s),1.36)
		ball(c+v(1,4),1.81,fade(PINK,s))
		press_keys(layer)
		return
	var count:=3 if warm else 2
	for i in count:
		var spot:=p+v(33*(i-(count-1)*.5),7-i*12)
		var gain:=clampf(float(i)+1-x0*count,0,1)
		Silk.note(a,spot,12,hue,i+1,s*(.4+.6*gain),.46*gain)
	var pointer:=p+v((x0-.5)*33*(count-1),7-x0*12*(count-1))
	Silk.glimmer(a,pointer,PALE,.59,s)
	if easy:
		var cup:=n-v(0,9)
		at(cup,-.15,s)
		poly([v(-12,-16),v(12,-16),v(9,15),v(-9,15)],Color("ffaa44"),1.52,IVORY)
		for j in 3:box(-7+j*4,-11+j*4,5,5,Color("ffe4b1"))
		line(v(5,-8),v(11,-28),PALE,2)
		xf()
		ball(cup+v(-8,-17),6*s,SUN,1.26,PALE)
	if warm:
		for j in 4:
			var w:=fposmod(.618*j+.71*age,1)
			Art.stamp(a,&"PinkPetal",p+v(j*29-54,-61+w*58),v(13,9),age*3+j,s*sin(PI*w))
		ticket(p.lerp(f,x0),PINK,-.19,.67*s*x0,0)
	if not warm and not easy:
		Silk.wash(a,Silk.RIM,pointer,11,11,0,ICE,s)
		Art.stamp(a,&"Switches",v(74,-115),v(76,37),-.06,s)

func timing_tools(layer:int):
	if layer!=0:return
	var p:=v(127,-170)
	if id==&"offset_shift":
		var shift:=exp(-maxf(0,dt+18)*.065)*sin((dt+18)*.51)
		Silk.wash(a,Silk.GLASS,p,44,44,.0,Color("ffdeaa"),s)
		glow_part(BEZEL,p,v(101,101)*s,0,s)
		for j in range(-4,5):
			var xy:=Vector2.from_angle(-PI*.5+j*.28)
			line(p+xy*30,p+xy*(36 if j%2 else 39),fade(TAN,s),1.52)
		var end:=p+v(0,-32).rotated(shift*1.42)
		poly([p-v(3,0),end,p+v(3,0)],fade(INK_BLUE,s))
		ball(p,4*s,RED,1.4,INK)
		var emit:=smoothstep(0,21,dt)
		Silk.wash(a,Silk.RIM,p,45+44*emit,45+44*emit,0,ICE,s*(1-emit)*k)
	elif id==&"hand_speed":
		var ticks0:float=a.inputs.travel
		for j in 2:
			var push:=ticks0 if a.inputs.action==j else 0.0
			var pad:Vector2=a.inputs.PADS[j]
			var hue:=PINK if j==0 else LILAC
			Silk.wash(a,Silk.DISC,pad+v(0,6),19,8,0,hue.darkened(.38),s)
			Silk.wash(a,Silk.GLASS,pad+v(0,4*push),18,8,0,hue,s)
			Silk.wash(a,Silk.RIM,pad+v(0,4*push),15,6,0,IVORY,s)
			Silk.wash(a,Silk.SOFT,pad,31,17,0,hue,s*push)
		var anchor0:=v(116,-165)
		var arm:=sin((t-13)*.42)
		at(anchor0,0,s)
		poly([v(-21,5),v(-10,-33),v(10,-33),v(21,5)],INK_BLUE,1.76,LILAC)
		for j in range(1,6):box(-4,j*-5,8,1,ICE)
		var w:=v(0,-36).rotated(.52*arm)
		line(Vector2.ZERO,w,IVORY,2)
		ball(w*.64,4.1,SUN)
		ball(Vector2.ZERO,3.8,IVORY)
		xf()
	else:
		var dt0:=id==&"double_time_mod"
		var count0:=id==&"count_in"
		var phase:=smoothstep(-24,17,dt)
		if dt0 or count0:
			var top:=v(76,-124)
			var hue:=Color("bf6deb")
			at(top,0,s)
			panel(-41,0,82,19,INK,1.78,4,hue)
			for j in 2:
				var key0:=cos(age*17+age*age*18+j*PI)
				var y:=5*key0
				panel(-34+36*j,y-5,31,14,hue.darkened(.41),1.42,3,hue)
				panel(-34+36*j,y-6,31,7,IVORY,1.1,3,hue)
			xf()
		if count0:
			var clock:=clampf((dt+19)*.15,0,2.99)
			var num:=3-int(clock)
			var size:=27+10*sin(PI*fposmod(clock,1.0))
			var give:=smoothstep(1,19,dt)
			Silk.wash(a,Silk.SOFT,p,43,51,0,LILAC,s)
			text_at(p,str(num),size,PALE,s*(1-give))
			ticket(p.lerp(f,give),LILAC,.22*give,s*give,0)
		else:
			var rate:=phase*phase*9
			for i in (8 if dt0 else 5):
				var d:=float(i)-rate*(1.0 if dt0 else .56)
				var pos:=v(90+14*d,-144-9*d-16*sin(.66*d))
				var amount:=smoothstep(-.7,0,d)*(1-smoothstep(6,8,d))
				Silk.note(a,pos,12,MAUVE if dt0 else RED,i+1,amount*s)
			Silk.glimmer(a,v(90,-144),IVORY,.74+.31*wave,s)
			if not dt0:
				text_at(p+v(12,51),"Combo",13,SUN,.78*s)

func ready_slots(layer:int):
	if layer:return
	var count:=clampi(a.play.participants,1,6)
	var hub:=v(138,-174)
	for j in count:
		var q:=smoothstep(-20+3*j,-9+3*j,dt)
		var pos:=hub+v(26*(1-q),(j-(count-1)*.5)*18)
		at(pos,0,s)
		panel(-44,-7,89,16,NIGHT,1.01,2,BLUE)
		box(-42,-6,14,13,BLUE.lerp(MINT,q))
		if j==0:
			star(v(-35,0),6.4,SUN,5,-1.56)
		else:
			arc(v(-35,-1),3.3,PI,TAU,INK,1.16)
			box(-39,-1,8,6,INK)
		box(20,-2,16*q,4,AQUA)
		xf()
		text_at(pos+v(-9,1),"P"+str(j+1),9,PALE,s)
	text_at(hub+v(0,19+count*9),"READY",16,ICE,s*k)
	if a.play.participants>6:text_at(hub+v(51,19+count*9),str(a.play.participants),14,IVORY,s)
	Silk.sheen(a,hub,v(63,38+count*7),0,-1.17,1.17,ICE,extra*s,2.41)

func scoreboard(layer:int):
	match id:
		&"farm_pp",&"map_bounty",&"bp_fifty",&"number_one",&"bonus_pp",&"score_push":
			keep_stamp(layer)
			results(layer)
		&"hit_three_hundred",&"miss",&"combo_break",&"salvage_combo",&"burning_heart":judgement(layer)
		&"warmup",&"relax_mod",&"autopilot_mod",&"muscle_memory":machine(layer)
		&"offset_shift",&"count_in",&"hand_speed",&"double_time_mod",&"burst":timing_tools(layer)
		&"ready":ready_slots(layer)
		&"freedom_dive":
			if layer:return
			for j in 5:
				var start:=hip+v(-11,18+j*5)
				var bow:=hip+v(-76,38+j*7)
				cord(start,bow,hip+v(-116,114+6*j),fade(PALETTE[j],s),5.4,0,s)
			var hub:=v(121,-176)
			Silk.wash(a,Silk.SOFT,hub,98,67,0,HONEY,.58*s)
			text_at(hub,"222",36,IVORY,s)
			text_at(hub+v(0,23),"BPM",12,HONEY,s)
			var face0:=hub+v(47+9*wave,-38)
			ball(face0,17*s,fade(IVORY,s),2,fade(SURF,s))
			for i in [-1,1]:ball(face0+v(7*i,-5),1.6*s,fade(INK,s))
			arc(face0,9,.26,2.88,fade(INK,s),1.62)
			arc(face0,20,-PI,0,fade(HONEY,s),4)
			for side in [-1,1]:ball(face0+v(side*18,0),5*s,fade(HONEY,s))
