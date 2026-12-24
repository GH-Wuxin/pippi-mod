extends "res://Pippi/scenes/creature_visuals/performer/chart_objects.gd"
const ATMOS=[
	&"save_me",&"furioso_melodia",&"the_unforgiving",&"ai_no_sukima",&"composure",
	&"see_you_next_time",&"blue_zenith",&"new_beginnings",&"tear_rain",&"tower_of_heaven",
	&"a_fool_moon_night",&"kyouran_hey_kids",&"mou_ii_kai",&"everything_will_freeze",&"uta"
]

func mote(p:Vector2,r:float,hue:Color,alpha:float):
	Silk.wash(a,Silk.SOFT,p,r*2.3,r*2.3,0,hue,alpha*.63)
	Silk.wash(a,Silk.DISC,p,r*.57,r*.57,0,hue.lightened(.4),alpha)

# Rolling elliptical light bands under a sun. Each has its own phase and width.
func horizon(p:Vector2,hue:Color,shade:Color,weight:float):
	Silk.wash(a,Silk.SOFT,p,140,47,0,shade,.53*weight)
	Silk.streak(a,p-v(91,0),p+v(97,0),3.2,hue,weight)
	for i in 18:
		var d:=fposmod(i*.412+age*.38,1)
		var ripple:=sin(age*4.2+6.92*i)
		var loc:=p+v(ripple*(14+d*24),d*52+1)
		var w:=(8+(1+cos(i*21.7))*14)*(1-.32*d)
		Silk.wash(a,Silk.SOFT,loc,w,1.63+1.2*d,.02*ripple,hue,weight*(1-d)*.91)

func opening_logo(layer:int):
	if layer!=0:return
	var p:=v(127,-182)
	var rise:=smoothstep(-19,-3,dt)
	var deal:=smoothstep(1,21,dt)
	var size:=32*rise*(1-.65*deal)
	Silk.wash(a,Silk.SOFT,p,103,92,0,Color("412354"),.97*s)
	for j in 18:
		var q:=fposmod(.69*j+age*.45,1)
		var loc:=p+v(sin(j*4)*78,67-124*q)
		var r:=(3+j%4*1.73)*s
		poly([loc+v(0,-r),loc+v(-r,r*.77),loc+v(r,r*.77)],fade(PINK,s*sin(PI*q)*.71))
	Silk.wash(a,Silk.DISC,p,size,size,0,PALE,s)
	Silk.wash(a,Silk.GLASS,p,size*.92,size*.92,0,BERRY,s)
	text_at(p,"osu!",18,PALE,s*rise*(1-deal))
	for i in (2 if plus else 1):
		var q:=smoothstep(i*3,17+i*3,dt)
		ticket(curve3(p,p+v(5+29*i,-43),f+v(20*i,-13),q),PINK,(i-.5)*.46,s*q,0)

func sun_track(layer:int):
	var eclipse:=id==&"furioso_melodia"
	var evening:=id==&"mou_ii_kai"
	var q:=smoothstep(-22,1,dt)
	var after:=smoothstep(.0,23,dt)
	var base:=v(132,-128)
	var hue:=Color("ff7a33") if eclipse else (Color("ff9f90") if evening else Color("ffdb7d"))
	var sun:=base-v(0,55*q if not evening else 53-45*q)
	if layer==0:
		Silk.wash(a,Silk.SOFT,sun,121,111,0,Color("161428") if eclipse else Color("965183"),s)
		Silk.wash(a,Silk.SOFT,sun,86,81,0,hue,s*(.72+.15*wave))
		var r:=(30.0 if eclipse else 17.0)*s*(.95+.025*wave)
		if eclipse:
			for i in 21:
				var ang:=i*2.4+age*.36
				var reach:=Vector2.from_angle(ang)
				Silk.streak(a,sun+reach*21,sun+reach*(36+11*sin(i+age*7)),2.9,hue,s*.68)
		Silk.wash(a,Silk.DISC,sun,r+5,r+5,0,hue,.94*s)
		Silk.wash(a,Silk.DISC,sun,r+2,r+2,0,IVORY,s)
		if eclipse:
			var moon:=sun-v(27*(1-q),0)
			Silk.wash(a,Silk.DISC,moon,r,r,0,Color("100b18"),s)
			Silk.sheen(a,sun,v(32,32),age*3.2,.11,2.3,SUN,s,2.24)
			Silk.glimmer(a,sun+Vector2.from_angle(age*4.2)*31,SUN,.91,s)
			Silk.streak(a,sun+v(0,r),base,5,hue,s*q)
		elif evening:
			var limb:=v(94,-42)
			var to:=sun+v(11,-28)
			var edge:=limb.lerp(to,q)
			Silk.streak(a,limb,edge,1.7,IVORY,.96*s)
			Silk.glimmer(a,edge,PALE,.61,s)
		else:
			for i in 8:
				var e:=Vector2.from_angle(PI+i*PI/7)
				Silk.streak(a,sun+e*23,sun+e*(65+7*sin(i+age*3)),3.8,IVORY,.56*s*q)
		horizon(base,hue,NIGHT if eclipse else BLUE,s)
	if layer!=2:return
	var count:=2 if eclipse else (1 if evening or not plus else 2)
	for j in count:
		var flight:=smoothstep(-5+j*4,17+j*4,dt)
		var point0:=curve3(base,v(149+22*j,-74),f+v(19*j,-4),flight)
		if eclipse:point0=base+v((2*j-1)*37*after,-2-37*sin(PI*after))
		ticket(point0,SUN if not evening else PINK,(j-.5)*.42*flight,s*q*.84,0 if not evening else 1)

func forest(layer:int):
	var q:=smoothstep(-23,-2,dt)
	var end:=smoothstep(12,33,dt)
	var centre:=h+v(1,-27)
	if layer==0:
		Silk.wash(a,Silk.SOFT,centre,159,180,0,Color("0b1231"),.94*s)
		Silk.wash(a,Silk.SOFT,centre-v(12,51),90,45,-.7,ICE,s*.59)
		for j in 7:
			var beam:=centre+v(-72+j*15,-61)
			Silk.streak(a,beam,beam+v(47,174),5.5,ICE,.24*s)
	# Curving boughs grow up from the ground. Thin branches split off first;
	# the second plane crosses in front of the hands without crossing the face.
	if layer==1:return
	for side in [-1,1]:
		var root:=v(68*side,-6)
		var bow:=v(side*132,-232)
		var crown:=centre+v(14*side,-58)
		var col:=Color("11172a") if layer==0 else Color("162942")
		var depth:=1.0 if layer==0 else .54
		for i in 11:
			var f0:=i/11.0
			var f1:=minf(f0+.093,q*depth)
			if f1<=f0:continue
			var p:=curve3(root,bow,crown,f0)
			var last:=curve3(root,bow,crown,f1)
			var d:=(last-p).normalized()
			var n0:=d.orthogonal()
			var w:=6.3-4.5*f0
			poly([p-d+n0*w,p-d-n0*w,last+d-n0*(w-.43),last+d+n0*(w-.43)],fade(col,s))
			var tip:=p+v((12 if i%2 else -16)*side,-22-5*cos(i))
			var grow:=smoothstep(f0,minf(1,f0+.14),q)
			cord(p,p+v(4,-9),p.lerp(tip,grow),fade(col,s),2.4-f0)
			Silk.streak(a,p+n0*(w-1),last+n0*(w-1),1.2,ICE,s*.67)
			if i%2==1:
				Art.stamp(a,&"Leaf",tip,v(26,22),-.85*side+.12*wave,s*grow,false,Color("6b8ba2"))
				Art.stamp(a,&"Leaf",tip+v(side*6,-4),v(24,15),1.2*side+.12*wave,s*grow,false,Color("4f5e8d"))
	if layer==0:
		var shelter:=v(0,-106)
		Silk.sheen(a,shelter,v(97,120)*maxf(.03,q),.03,-2.77,.48,ICE,s*(1-end),2.94)
		Guard.impact(a,centre+v(54,-46),dt,ICE,-.82,false)

func under_water(layer:int):
	var q:=smoothstep(-23,5,dt)
	var well:=v(8,-115)
	if layer==0:
		Silk.wash(a,Silk.SOFT,well,163,186,0,Color("112558"),s*.97)
		for j in 6:
			var offset:=v(j*24-58,-235+46*q+6*wave)
			Silk.streak(a,offset,offset+v(-29,154),11,BLUE,s*.24)
		for j in 3:
			Silk.sheen(a,well+v(0,-118+9*j+46*q),v(93+4*j,11),.04,-3.1,-.1,ICE,.69*s,2.1)
	if layer==1:return
	for i in range(layer,31,3):
		var d:=fposmod(age*.48+.618*i,1)
		var p:=v((1 if i%2 else -1)*(53+i%6*7)+11*sin(i+age*4),-18-218*d)
		var scale0:=(2.8+4.1*(sin(i*6.7)+1))*s
		var amt:=sin(PI*d)*s
		Silk.wash(a,Silk.SURFACE,p,scale0,scale0*.98,0,ICE,amt*.86)
		mote(p-v(.4,.5)*scale0,1.6,Color.WHITE,amt)
		var glint0:=v(37*sin(3.77*i),-45)
		mote(glint0+v(0,37*d),1.9,SUN,sin(d*PI)*s)
	if layer==2:Silk.wash(a,Silk.SOFT,well,107,99,0,Color("2288cb"),.35*s)

func pillars(layer:int):
	if layer==1:return
	var lift:=smoothstep(-27,0,dt)
	var fall:=smoothstep(0,22,dt)
	var base:=v(46,-279-38*(1-lift))
	if layer==0:
		Silk.wash(a,Silk.SOFT,base+v(34,32),197,90,0,Color("0a2795"),.83*s)
		for i in 29:
			var w:=9.5+5.4*sin(i*7.3)
			var x:=base.x-133+i*9.5
			var p:=v(x,base.y+9.9*sin(i*39.2+age))
			var height:=(29+24*sin(i*9.1)+21*sin(i*6.96))*smoothstep(-34+i*.44,-5+i*.26,dt)
			var b:=p+v(0,26+height+sin(i+age*3)*6)
			var hue:=Color("1453d5").lerp(Color("1eb8f1"),.48+.43*sin(6.8*i))
			if i%3==1:hue=hue.darkened(.29)
			Silk.wash(a,Silk.SOFT,b,w*1.7,23,0,hue,s)
			Silk.streak(a,p,b,w*.89,hue,s)
			Silk.streak(a,p.lerp(b,.29),b,1.45,ICE,s)
			if i%2:mote(b,2,ICE,s)
	var label0:=v(133,-166+7*wave)
	if layer==2:
		var q:=band(dt,-14,-1,15,28)
		Silk.wash(a,Silk.SOFT,label0,77,32,0,BLUE,s*q)
		text_at(label0,"727",32,ICE,s*q)
		for i in 15:
			var off:=(i-7)*8.2
			var pos:=label0+v(off,-36+fall*(68+17*sin(i)))
			mote(pos,2 if i%3 else 3,ICE,s*fall*(1-fall)*3.6)

func starless(layer:int):
	if layer!=0:return
	var hub:=v(137,-179)
	var open:=smoothstep(-19,-2,dt)
	var turn:=age*.46+progress*.87
	Silk.wash(a,Silk.SOFT,hub,145,128,0,Color.BLACK,s*.91)
	for i in 49:
		var theta:=i*2.3999+turn*.1
		var p:=hub+Vector2.from_angle(theta)*(21+67*fposmod(i*.71,1))
		mote(p,.72+fposmod(i*.43,1),IVORY,s*open*(.75+.18*sin(age*8+i)))
	for j in 3:
		var scale0:float=[25.0,9.0,15.5][j]*s
		var offset:=orbit_pt(Vector2.ZERO,v(78,63),turn+j*1.95,-.27)*open
		var p:=hub+offset
		if j==0:oval_arc(p,v(41,9)*s,-.3,-PI,0,fade(PALE,s),1.5)
		Silk.wash(a,Silk.GLASS,p,scale0,scale0,0,Color("e6dfdf"),s)
		for i in range(-5,6):
			var pos:=p+v(0,scale0*i/6.0).rotated(-.28)
			var w:=sqrt(maxf(0,1-i*i/36.0))*scale0
			var x:=v(w,0).rotated(-.28)
			line(pos-x,pos+x,fade(NIGHT,s*.68),1.24)
		if j==0:oval_arc(p,v(41,9)*s,-.3,0,PI,fade(PALE,s),1.58)
		if j==maxi(beat,0)%3 and beat>=0:
			var q:=stroke_time(.26)
			var to:=p.lerp(v(241,-182+44*sin(beat*5.7)),q)
			Silk.streak(a,p,to,4.4,IVORY,s*(1-q))
			Silk.glimmer(a,to,IVORY,1-q,s)

func red_thread(layer:int):
	if layer!=0:return
	var give:=smoothstep(-19,15,dt)
	var home:=h+v(12,26)
	var goal:=f+v(100,-45) if light else home
	var tip:=curve3(home,f-v(0,93),f+v(77,-9),give)
	for i in 3:
		var p:=v(87,-140)
		var q:=u*TAU+i*2.1
		Silk.sheen(a,p,v(84,52),i*.7,q-3.8,q,Color("ee3949"),s,1.9)
		for j in 3:
			var theta:=q-.53-1.1*j
			var xy:=orbit_pt(p,v(84,52),theta,i*.7)
			Art.stamp(a,&"Blossom",xy,v(15,15)*(1+.27*sin(j+q)),q*.6+j,s,false,[PALE,ICE,SUN][j])
	jewel(RUBY,tip,31*s,0,s)
	var pulse:=smoothstep(0,24,dt)
	var p0:=tip.lerp(goal,pulse)
	Silk.streak(a,tip,p0,4,PINK,s*sin(PI*pulse))
	Silk.glimmer(a,p0,SUN,.88,s*pulse)

func goodbye(layer:int):
	if layer!=0:return
	var p:=v(128,-191)
	var reveal:=smoothstep(-16,0,dt)
	var q:=smoothstep(2,23,dt)
	var size:=38*s*(1+.09*wave-.68*q)
	Silk.wash(a,Silk.SOFT,p,84,84,0,NIGHT,s)
	Silk.wash(a,Silk.DISC,p,size,size,0,Color.WHITE,s)
	Silk.wash(a,Silk.GLASS,p,size*.93,size*.93,0,BERRY,s)
	text_at(p,"osu!",size*.53,Color.WHITE,s*(1-q))
	for i in (1 if light else 3):
		var v0:=smoothstep(i*3,18+i*3,dt)
		var drop:=curve3(p,p+v(22-12*i,-68),h+v(14,24),v0)
		if light:
			jewel(RUBY,drop,33*s*v0,0,s)
			text_at(drop,"1",13,Color.WHITE,s*v0)
		else:
			Silk.wash(a,Silk.SOFT,drop,20,20,0,MINT,s*v0)
			var pwr:=s*sin(PI*v0)
			box(drop.x-6,drop.y-2,12,4,fade(MINT,pwr))
			box(drop.x-2,drop.y-6,4,12,fade(MINT,pwr))

func shatter_field(layer:int):
	var frozen:=id==&"everything_will_freeze"
	var song:=id==&"uta"
	var pos:=v(118,-151)
	if layer!=0:return
	var q:=smoothstep(-18,1,dt)
	var burst0:=smoothstep(10,31,dt) if frozen else stroke_time(.33)
	var tint:=Color("ffd6bb") if song else (ICE if frozen else Color.WHITE)
	Silk.wash(a,Silk.SOFT,pos,113,112,0,Color("0b0a14") if frozen else tint,.84*s)
	for i in 33:
		var polar:=Vector2.from_angle(i*2.399+q*1.3+burst0*(.32 if frozen else .9))
		var around:=polar.rotated(-1.38 if song else -.59)
		var range0:=fposmod(i*.752,1)
		var loc:=pos+polar*((66+32*range0)*(1.38-.58*q)+50*burst0)
		if not frozen and not song:
			var axis:=Vector2.from_angle(-.76+sin(i*8)*.64)
			loc=imprint+axis*(22+51*range0+64*burst0)+v(0,sin(3.6*i)*39)
			around=axis
		if song:
			loc=pos+polar*(19+67*range0+28*burst0)
			Art.stamp(a,&"PinkPetal" if i%3 else &"Blossom",loc,v(18,12),i+q*4+burst0*4,s*q)
			continue
		var tint0:=tint if i%3 else Color("160f23")
		if frozen and i%5==0:
			Art.stamp(a,&"Frost",loc,v(18,17),u*3+i,s)
		else:
			var w:=3.2+range0*5
			var len0:=18+14*range0
			poly([loc-polar*w,loc+around*len0,loc+polar*w*.85,loc-around*9],fade(tint0,s*q*.85))
			Silk.streak(a,loc-polar*w,loc+around*len0,1.3,tint0,s*q)
	if song:
		ticket(pos,BERRY,-.6+burst0*.64,s*q,1)
	elif frozen:
		var count:=clampi(a.play.cards_in_hand,0,6)
		for i in count:
			var th:=.31*(i-(count-1)*.5)
			var loc:=pos+v(0,-57).rotated(th)+v(0,52)
			ticket(loc,Color("c7cfef"),th,.89*s,1)
			if q>.4:Art.stamp(a,&"Frost",loc,v(40,53),th,q*(1-burst0)*s)
	elif a.play.changed_song:
		for j in (1 if light else 2):
			ticket(pos+v((j*2-1)*25*burst0,-49*burst0),ICE,-.31+.56*j,s*burst0,0)

func atmosphere(layer:int):
	match id:
		&"new_beginnings":opening_logo(layer)
		&"furioso_melodia",&"mou_ii_kai":sun_track(layer)
		&"composure":under_water(layer)
		&"save_me":forest(layer)
		&"blue_zenith":pillars(layer)
		&"ai_no_sukima":red_thread(layer)
		&"see_you_next_time":goodbye(layer)
		&"a_fool_moon_night":starless(layer)
		&"kyouran_hey_kids",&"uta",&"everything_will_freeze":shatter_field(layer)
		&"tear_rain":
			umbrella(layer)
			if layer==0:
				for j in 2:
					var p:=v(92,-101)
					var tilt:=age*4+j*PI
					var hue:=IVORY if j==0 else INK_BLUE
					var loc:=p+v(0,-14).rotated(tilt)
					ball(loc,14*s,fade(hue,s))
					Silk.sheen(a,p,v(19,19),tilt,-2.94,-.61,hue,s,6.7)
					ball(loc,3.3*s,fade(INK_BLUE if j==0 else IVORY,s))
				for i in mini(a.play.cards_in_hand,5):
					ticket(v(-46+22*i,-30+2*absf(i-2)),BLUE,(i-2)*.13,.57*s,2)
		&"tower_of_heaven":
			if layer==0:
				var base:=v(121,-67)
				for j in 7:
					var gain:=smoothstep(-24+3*j,-11+3*j,dt)
					var pos:=base-v(0,19*j*gain)
					glow_part(BEZEL,pos,v(92-j*6,32),0,gain*s,LILAC)
					Silk.wash(a,Silk.SOFT,pos,43,21,0,MAUVE,gain*s)
					var off:=v(39*cos(age*5+j),-16)
					sprite_piece(PLUME,pos+off,v(25,28),j+age,gain*s)
				glow_part(ARCH,base-v(0,147),v(66,74),0,s*k,MAUVE.lightened(.49))
				Silk.glimmer(a,base-v(0,143),MAUVE,1.3,s*k)
		&"the_unforgiving":
			if layer==0:
				var p:=h+v(0,24)
				for side in [-1,1]:
					for j in 7:
						var rot:float=1.57+side*(.48+.128*j)
						var root:=p+v(26*side,-11)
						var off:=Vector2.from_angle(rot)*66*s
						sprite_piece(PLUME,root+off,v(132,134)*s,rot+.78,s,OFFSET,Color("257557").lerp(Color("03263a"),j/7.0))
					Silk.sheen(a,p,v(95,133),0,1.57*side,1.57*side+PI,MINT,s,3.6)
			if layer==2:jewel(RUBY,h+v(1,15),23*s,0,s)
