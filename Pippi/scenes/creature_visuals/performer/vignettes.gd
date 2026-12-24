extends "res://Pippi/scenes/creature_visuals/performer/decks.gd"

# These small scenes live in Pippi's canvas. Keep their origins independent
# of the enemy count and the local player's camera.
func orchard(layer:int):
	if layer!=0:return
	var slash:=smoothstep(-13,5,dt)
	var trail:=stroke_time(.38)
	var base:=v(104,-150)
	Silk.wash(a,Silk.SOFT,base,129,90,-.31,SURF,s*.45)
	var from:=v(-18,-95)
	var bow:=v(132,-87)
	var dest:=v(208,-192)
	for j in 3:
		var at0:=v(5*j,7*j)
		var end0:=lerpf(.13,1.0,slash)
		var col:=MINT if j==0 else (ICE if j==1 else AQUA)
		cord(from+at0,bow+at0,dest+at0,fade(col,.67*s*(1-trail)),5-j*1.6,maxf(0,end0-.79+.79*trail),end0)
	for j in 3:
		var q:=smoothstep(-5+j*4,17+j*4,dt)
		var start:=v(84+36*j,-146+12*cos(j*4.8))
		var p:=start+v((19+18*j)*q,-60*sin(PI*q)-q*(41 if j==0 else 0))
		var z:=s*(1.0-.56*q)
		var hue:Color=[Color("af223b"),HONEY,SUN][j]
		Silk.wash(a,Silk.SOFT,p,37,29,0,hue,.45*s)
		at(p,-.29+q*(2.3-j*2.2),z)
		if j<2:
			ball(v(0,0),16,hue,1.52,hue.darkened(.52))
			ball(v(-5,-4),10,hue.lightened(.12))
			line(v(0,-12),v(-4,-22),TAN,3.1)
			poly([v(0,-15),v(5,-23),v(18,-25),v(11,-17)],MINT,1.1)
			arc(v(0,0),12,-2.92,-2.02,PALE,2.28)
			if j==1:
				for m in 5:ball(v(-6+4*m,7-2*(m%2)),1,SUN)
		else:
			for m in 3:
				var mid:=v(-21+7*m,-11+m*4)
				arc(mid,27-m,-.17,1.38,TAN,11)
				arc(mid,27-m,-.17,1.38,SUN,8.4)
				arc(mid,29-m,-.13,1.21,IVORY,2)
			line(v(11,-10),v(7,-20),TAN,5)
		xf()
		for m in 5:
			var b:=start+Vector2.from_angle(m*2.4+j)*q*(28+7*m)
			mote(b,2.8,hue,s*sin(q*PI))
		Silk.glimmer(a,start,IVORY,.75,s*sin(q*PI))
	for j in 6:
		var q:=fposmod(age*1.3+j*.171,1)
		var p:=curve3(v(24,-55+j*5),v(170,-121-j*9),v(225,-190-j*10),q)
		Art.stamp(a,&"Leaf",p,v(18,11)*s,2.4*q+j,s*sin(q*PI))

func courier(p:Vector2,ratio:float,tilt:float):
	if ratio<.03:return
	var purple:=Color("593567")
	at(p,tilt,ratio)
	poly([v(-20,2),v(-23,-11),v(-12,-22),v(5,-31),v(25,-22),v(14,-20),v(23,-10),v(20,6),v(5,16),v(-6,18),v(-15,28),v(-13,17)],purple,2,Color("fc9964"))
	ball(v(0,-6),15,Color("21162d"),1.6,HONEY)
	for side in [-1,1]:
		arc(v(7*side,-3),3.76,-PI,-.06,MINT,2.5)
	panel(-15,4,30,22,INK_BLUE,1.65,3,SUN)
	ball(v(-6,12),4.3,HONEY)
	poly([v(-13,23),v(-2,14),v(2,18),v(9,12),v(14,23)],TAN)
	for side in [-1,1]:ball(v(16*side,12),4.9,PALE,1.3)
	xf()
	Silk.streak(a,p+v(-15,-5)*ratio,p+v(14,-6)*ratio,4,MINT,.48*s)

func dispatch_map(layer:int):
	if layer!=0:return
	var p:=v(136,-133)
	var rise:=smoothstep(-21,13,dt)
	Silk.wash(a,Silk.SOFT,p,106,99,0,Color("db5d4f"),.56*s)
	at(p,-.055,s)
	panel(-57,-23,114,62,NIGHT,2.3,5,HONEY)
	panel(-51,-18,102,49,Color("2a203b"),1.1,3,BERRY)
	panel(-43,16,86,6,INK,1.2,2,PALE)
	box(-42,17,84*rise,4,MINT)
	xf()
	for j in range(2,-1,-1):
		var phase:=clampf(rise*1.27-j*.12,0,1)
		var pos:=p+v((j-1)*42*phase+7*sin(age*6+j),10-(67-21*j)*phase)
		var hue:=BERRY if j>0 else HONEY
		Silk.wash(a,Silk.SOFT,pos,56,57,0,hue,s*phase*.44)
		courier(pos,(1.01-j*.19)*s*phase,.09*sin(age*7+j))
		Silk.glimmer(a,pos+v(10,6),SUN,.73,s*hit)
	Silk.streak(a,p+v(-41,21),p+v(-40+84*rise,17),5,MINT,s)

func highway(layer:int):
	if layer!=0:return
	var vp:=v(157,-215)
	var near0:=v(137,-90)
	var run:=age*1.7+progress*.36
	var length0:=v(93,0)
	Silk.wash(a,Silk.SOFT,vp,109,86,.12,ICE,s*.52)
	var left:=near0-length0
	var right:=near0+length0
	poly([vp-v(9,0),vp+v(9,0),right,left],fade(Color("212933"),s*.88))
	for side:float in [-1,1]:
		var top:=vp+v(side*97,-12)
		var low:=near0+length0*side
		poly([vp,low,top],fade(Color("323546"),s*.74))
		line(vp,low,fade(PAPER,.45*s),1.75)
		Silk.streak(a,vp,top+v(0,38),3,IVORY,s*.77)
		for j in 6:
			var phase:=fposmod(j*.1667+run,1)
			var p:=vp.lerp(low,phase**2)
			var marker:=vp.lerp(near0+v(side*33,0),phase**2)
			var next:=vp.lerp(near0+v(side*33,0),(phase*.96)**2)
			line(marker,next,fade(IVORY,s*phase),1.1+2*phase)
			Silk.streak(a,p-v(0,12*phase),p-v(0,39*phase),4*phase,HONEY,s*phase)
	var q:=smoothstep(-19,6,dt)
	var car:=vp.lerp(near0,.18+.56*q)+v(sin(5*run)*9,-12*hit)
	var z:=s*(.42+q*.64)
	Silk.wash(a,Silk.SOFT,car+v(0,13),55*z,19*z,0,INK,s)
	at(car,.048*sin(age*13),z)
	for x:float in [-21,21]:panel(x-6,8,12,14,INK,1.4)
	poly([v(-31,15),v(-30,-3),v(-19,-22),v(19,-22),v(30,-3),v(31,15)],PAPER,1.83)
	poly([v(-24,-6),v(-16,-19),v(16,-19),v(24,-6)],Color("202a38"),1.4)
	box(-31,-2,62,10,Color("281928"))
	box(-8,9,16,5,INK)
	for side:float in [-1,1]:box(side*19-9,0,18,5,RED)
	xf()
	for side:float in [-1,1]:
		var lamp:=car+v(side*19,2)*z
		Silk.streak(a,lamp-v(11,0),lamp+v(11,0),4,Color("ff3421"),s)
		Silk.streak(a,lamp,lamp+v(side*17,25),5,RED,s*.48)

func cloud_pet(layer:int):
	if layer!=0:return
	var open0:=smoothstep(-20,0,dt)
	var pt:=v(141,-139)
	Silk.wash(a,Silk.SOFT,pt-v(0,33),124,132,0,Color("56cfff"),.81*s)
	for j in 9:
		var x:=sin(j*3.9+age*.53)*71
		var y:=-76+30*(j%3)
		Silk.wash(a,Silk.SOFT,pt+v(x,y),37,13,0,IVORY,s*.72)
	var p:=pt+v(0,25-51*open0+wave*4)
	var fur:=Color("ab8167")
	var cream:=Color("ffe6bd")
	Silk.wash(a,Silk.GLASS,p+v(0,29),24*s,35*s,0,fur,s)
	Silk.wash(a,Silk.GLASS,p+v(0,31),16*s,26*s,0,cream,s)
	for side:float in [-1,1]:
		var root:=p+v(17*side,23)*s
		var paw:=p+v(side*(38+8*wave),30-open0*82)*s
		line(root,paw,fade(fur,s),12*s)
		line(root,paw,fade(cream,s),7*s)
		for j in 3:ball(paw+v(5*(j-1),-6+2*absf(j-1))*s,3.24*s,fade(cream,s))
		ball(paw,7*s,fade(fur,s))
		ball(p+v(23*side,-14)*s,9*s,fade(fur,s))
		ball(p+v(23*side,-14)*s,5*s,fade(PINK,s))
	var roll:=.19*sin(age*5.3)
	Silk.wash(a,Silk.GLASS,p,27*s,23*s,roll,cream,s)
	at(p,roll,s)
	for side:float in [-1,1]:
		ball(v(11*side,0),11.2,TAN)
		ball(v(11*side,-1),8,NIGHT)
		ball(v(11*side-2,-4),2.58,IVORY)
	ball(v(0,8),4,INK)
	arc(v(0,10),5,.45,PI-.45,TAN,1.46)
	xf()
	for j in 6:Silk.wash(a,Silk.SOFT,pt+v(-54+j*21,21+sin(j)*5),47,26,0,ICE,.73*s)
	ticket(p+v(1,-27-32*k),AQUA,.19*wave,.82*s*open0,0)

func vignettes(layer:int):
	match id:
		&"cross_screen":orchard(layer)
		&"reupload":dispatch_map(layer)
		&"down":highway(layer)
		&"no_title":cloud_pet(layer)
