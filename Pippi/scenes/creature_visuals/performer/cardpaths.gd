extends "res://Pippi/scenes/creature_visuals/performer/cadence.gd"
const Silk=preload("res://Pippi/scenes/creature_visuals/performer/silk.gd")

func stack_top(p:Vector2,hue:Color,num:int,scale0:float):
	for i in range(num-1,-1,-1):
		var loc:=p+v(-2*i,i*4)
		ticket(loc,hue.darkened(.11*i),-.15-i*.018,scale0,0,-1)

func second_turn(layer:int):
	var p:=v(126,-177)
	var wind:=smoothstep(-25,1,dt)
	var gear:=age*1.48+TAU*wind
	var advance:=smoothstep(0,17,dt)
	var num:=mini(10,a.play.cards_in_hand)
	if layer==0:
		bloom(p,91,BLUE,.84*s)
		cogs(p+v(-37,21),50*s,gear,s)
		cogs(p+v(33,-26),38*s,-gear*1.31,s)
		# Independent energy dial, two hands and a mechanical next-turn flag.
		part(CLOCK,p,v(111,111)*s,-.09-.14*sin(wind*PI),OFFSET,s)
		seal(p,51*s,s,SUN,24,-.4)
		for j in 2:
			var theta:=(-.2 if j else -1.57)+wind*(TAU if j else 2.41)+advance*1.35
			var axis:=Vector2.from_angle(theta)
			var tip:=p+axis*(35-j*9)*s
			line(p-axis*5,tip,NIGHT,4.5)
			line(p-axis*5,tip,SUN if j else PALE,2.6)
			star(tip,5*s,IVORY)
		ball(p,5*s,HONEY,1.0)
		var sweep:=(advance*TAU-.7)
		arc(p,57*s,sweep-1.42,sweep,fade(AQUA,s),3.4)
		radiate(p,smoothstep(-1,21,dt),90,16,SUN)
		flash_ring(p,smoothstep(-2,23,dt),87,ICE)
	if layer==1:
		for i in num:
			var d:=smoothstep(-24+i*.99,1+i*.32,dt)
			var w:=float(i)-(num-1)*.5
			var origin:=v(63+w*17,-70+absf(w)*2)
			var at0:=curve3(origin,p+v(-51+w*13,-80),p,d)
			ticket(at0,PALETTE[i%5],.15*w+d*2.36,.71*s*(1.0-pow(d,3)),0)
			if d>.74:glint(at0,(1-d)*32*s,IVORY)
		var q:=smoothstep(1,11,dt)
		var page:=p+v(0,31-2*advance)
		if q>.018:
			at(page,0,s*q)
			panel(-22,-13,44,28,NIGHT,2,4,SUN)
			for j in 2:
				var tip:=v(-6+j*12,0)
				poly([tip+v(-4,-6),tip+v(6,0),tip+v(-4,6)],IVORY)
			xf()

func choose_pile(layer:int):
	if layer!=0:return
	var guest:=id==&"community_rhythm_game"
	var shift0:=smoothstep(-19,-2,dt)
	var pick:=smoothstep(-3,8,dt)
	var send:=smoothstep(7,25,dt)
	var pos:=v(125,-173)
	for j in 3:
		var slot:=j-1
		var loc:=pos+v(slot*41*shift0,abs(slot)*9.0-25*pick*int(j==1))
		var color:Color=[AQUA,HONEY,LILAC][j]
		if guest:
			var glow0:=s*(1.0 if j==1 else 1-pick*.8)
			bloom(loc,31,color,glow0)
			star(loc+v(0,-34),6*glow0,SUN,5,-1.57)
		else:
			stack_top(loc+v(0,6),color,3,.79*s)
		var chosen:=j==1
		var to:=loc.lerp(f,send) if chosen else loc+v(0,29*send)
		var factor:float=1.0+.37*pick if chosen else 1.0-.34*pick
		ticket(to,color,slot*.14,s*factor*(1-send*.46),j+1 if guest else 0,cos(PI*(1-shift0)))
		if chosen:
			flash_ring(to,smoothstep(-2,12,dt),42,color)
			glint(to+v(-11,-22),s*pick*6,IVORY)

func loop_deck(layer:int):
	if layer!=0:return
	var p:=v(124,-165)
	var q:=smoothstep(-22,14,dt)
	for row in 2:
		var col:=PINK if row==0 else MINT
		var phase:=row*PI+q*PI
		oval_arc(p,v(63,39)*s,-.18,phase,phase+PI*.82,fade(col,s),2.36)
		var end:=orbit_pt(p,v(63,39)*s,phase+PI*.82,-.18)
		star(end,7*s,col,4,phase)
		for i in 3:
			var z:=clampf((q-.09*i)*1.26,0.0,1.0)
			var pos:=orbit_pt(p,v(59,41),row*PI+i*.29+z*PI,-.18)
			ticket(pos,col,.2*(i-1),s*.72*(1-z if row==0 else z),0)
	ticket(p,HONEY,-.05,.9*s,2)
	glint(p+v(9,-15),6*s,IVORY)

func split_cut(layer:int):
	if layer!=0:return
	var p:=v(124,-168)
	var q:=smoothstep(-8,4,dt)
	var pull:=smoothstep(1,20,dt)
	if q<.15:
		ticket(p,MAUVE,.0,1.48*s,2)
	else:
		for side:float in [-1.0,1.0]:
			var loc:=p+v(side*(27*q+12*pull),-side*24*q+18*pull)
			at(loc,.1*side+pull*side*1.24,s*(1-pull))
			var pts:=[v(-22,-28),v(22,-28),v(22,-18),v(-22,18)] if side<0 else [v(-22,18),v(22,-18),v(22,28),v(-22,28)]
			poly(pts,INK_BLUE,2.0,MAUVE)
			line(v(-21,17),v(21,-17),IVORY,1.96)
			xf()
	var hit0:=sin(q*PI)
	glow_line(p+v(-48,39),p+v(48,-39),fade(IVORY,hit0*s),3.9)
	radiate(p,smoothstep(-2,21,dt),62,11,PINK)
	ticket(p+v(67*pull,-23*pull),RED,.16,pull*s,1)

func retrieve_card(layer:int):
	if layer!=0:return
	var buried:=id==&"genryuu_kaiko"
	var back:=id==&"backhand_flick"
	var base:=v(119,-146)
	var card0:=PINK if not buried else AQUA
	var q:=smoothstep(-22,4,dt)
	var to:=f if buried else v(205,-200)
	var arc0:=v(59,-66) if buried else v(122,-264)
	var from:=base+v(-6,17) if buried else base
	if buried:
		for j in mini(a.play.recoverable,5 if plus else 3):
			var phase:=smoothstep(-22+4*j,5+4*j,dt)
			var at0:=curve3(from,arc0+v(12*j,-7*j),to,phase)
			ticket(at0,PALETTE[j],phase*1.7-.42,.9*s*(1.0-smoothstep(.86,1,phase)),0)
			cord(from,arc0+v(6*j,-5*j),to,fade(AQUA,.42*s),1.25,maxf(0,phase-.21),phase)
	if not buried or a.play.recoverable>0:
		stack_top(base+v(0,-11*sin(PI*q)),MAUVE,4,s)
	if not buried:
		var loc:=curve3(from,arc0,to,q)
		cord(from,arc0,to,fade(card0,.6*s),2.3,maxf(0,q-.44),q)
		ticket(loc,card0,.69*q,.92*s,1)
		if back:
			glint(a.d.nib,s*7,AQUA)
		else:
			for j in 3:
				var rise:=fposmod(age*1.7+j*.333,1.0)
				arc(h+v(32,-31),12+28*rise,-.82,.42,fade(ICE,s*(1-rise)),1.65)

func conduct(layer:int):
	if layer!=0:return
	var twin:=id==&"capriccio_in_blue"
	var p:=v(131,-177)
	var q:=smoothstep(-18,0,dt)
	var downbeat:=smoothstep(-2,21,dt)
	# Two independent crossing arcs, each with its own delayed leading edge.
	for side:float in [-1,1]:
		var from:=p+v(-69,-34*side)
		var to:=p+v(79,-29*side)
		var bow:=p+v(0,side*74)
		var tint:Color=BLUE if side<0 else (ICE if twin else RED)
		var advance:=clampf(q+downbeat-.41 if side>0 else q,0.0,1.0)
		if twin and light:
			var start:=-13.0 if side<0 else -4.0
			advance=smoothstep(start,start+23,dt)
		for j in 3:
			var offset:=v(0,j*4-4)
			cord(from+offset,bow+offset,to+offset,fade(tint,s*(.43 if j!=1 else .93)),.87 if j!=1 else 1.85,0,advance)
		for i in 4:
			var drift:=maxf(.0,advance-i*.058)
			glint(curve3(from,bow,to,drift),s*(5-i),tint)
		if twin and light:
			# Four beats alternate between the two conducting arcs.
			for j in 2:
				var index:=2*j+(0 if side<0 else 1)
				var time:=dt+10-index*9
				var approach:=smoothstep(-10,0,time)
				var pulse:=band(time,-2,0,2,9)
				var alpha:=s*band(time,-12,-6,4,13)
				var spot:=curve3(from,bow,to,.04+.92*j)
				Silk.note(a,spot,13+2*pulse,tint.lerp(INK_BLUE,.54),index+1,alpha,1-approach)
				Silk.glimmer(a,spot+v(8,-9),PALE,.74,pulse*s)
		elif twin:
			var loc:=curve3(from,bow,to,.69*advance)
			var replay:=band(dt,-2,6,14,31)
			ticket(loc+v(11,-7)*replay,MAUVE,.21*side,s*replay*.83,0)
			ticket(loc,tint,.22*side,.9*s,2 if side<0 else 1)
		else:
			var q1:=clampf(downbeat*1.48-.38*(1-side),0.0,1)
			ticket(p+v(47*q1,33*side*q1),tint,.25*side*q1,.94*s*q,0)
	if not twin:
		radiate(p,smoothstep(0,23,dt),86,18,HONEY)
		glint(a.d.nib,8*s,PALE)

func couch(layer:int):
	# Relax hands off the cards; Auto keeps its separate flying pen and tablet.
	if layer!=0:return
	var p:=v(126,-156)
	var handoff:=smoothstep(-17,2,dt)
	oval_arc(p,v(80,31)*s,-.18,.0,TAU,fade(MAUVE,s*.42),1.62)
	for j in 4:
		var q:=clampf((dt+19-j*5)/23.0,.0,1)
		var pos:=p+v((j-1.5)*29,-12+sin(j*1.35)*8)
		var wave0:=sin(q*PI)
		ticket(pos+v(0,-31*wave0),PALETTE[j],.12*(j-1.5),s*(.74+.26*wave0),0)
		var bar0:=pos+v(0,44)
		var col:=MINT if q>=.5 else MAUVE
		ring(bar0,7*s,fade(col,s),1.51)
		if q>.5:strip([bar0-v(4,0),bar0+v(-1,3),bar0+v(5,-4)],fade(col,s),1.55)
	var pointer:=p+v(-59+116*handoff,-43)
	poly([pointer-v(6,9),pointer+v(5,0),pointer+v(0,1),pointer+v(-2,6)],fade(PALE,s),1.21)

func cardpaths(layer:int):
	match id:
		&"score_v2_mod":second_turn(layer)
		&"ez_power",&"community_rhythm_game":choose_pile(layer)
		&"practice_loop":loop_deck(layer)
		&"rule_cut":split_cut(layer)
		&"backhand_flick",&"mou_ii_kai",&"genryuu_kaiko":retrieve_card(layer)
		&"furioso_melodia",&"capriccio_in_blue":conduct(layer)
		&"relax_mod":couch(layer)
