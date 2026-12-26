extends "res://Pippi/scenes/creature_visuals/performer/songs.gd"

# The finish ribbon follows the chest. The medal feeds the guard or the draw.
func finish_line(layer:int):
	var rest:=smoothstep(0,18,dt)
	var medal:=h+v(11+6*wave,40+4*sin(age*9))
	if layer==0:
		for side in [-1,1]:
			var tip:=hip+v(side*(82+33*k),15-14*wave)
			var bend:=hip+v(side*58,-30+12*wave)
			cord(hip,bend,tip,fade(RED,s),9)
			cord(hip,bend,tip,fade(PINK,s),5)
			for j in 5:
				var mark:=curve3(hip,bend,tip,.34+j*.135)
				line(mark+v(-1,-3),mark+v(1,3),fade(PALE,s),3.8)
		return
	if layer!=2:return
	for side in [-1,1]:
		line(h+v(side*11,3),medal,fade(INK,s),6)
		line(h+v(side*11,3),medal,fade(PINK,s),4)
	ball(medal,11*s,HONEY,1.3)
	ball(medal+v(0,-1),9*s,SUN,1,PALE)
	star(medal,6*s,PALE,5,-PI*.5)
	Silk.glimmer(a,medal+v(-5,-7),SUN,.86,s*sin(PI*rest))
	if light:
		# Two waves leave the medal and settle into a guard over the offering hand.
		for j in 2:
			var rise:=smoothstep(1+7*j,20+7*j,dt)
			if rise<=0:continue
			var pos:=curve3(medal,medal+v(49,-55),f+v(11+6*j,-18),rise)
			var tint:=SUN.lerp(ICE if j==0 else AQUA,rise)
			var size:=v(10+18*rise,10+34*rise)*(1.0+.12*j)
			var strength:=s*rise*(.6 if j==0 else 1.0)
			Silk.wash(a,Silk.SURFACE,pos,size.x,size.y,.24,tint,strength*.78)
			Silk.sheen(a,pos,size,.24,-2.12,1.12,PALE,strength,1.8)
			Silk.glimmer(a,pos+v(size.x*.9,-size.y*.33),SUN,.68,strength)
		return
	var draws:=2+(1 if plus else 0)
	for j in draws:
		var phase:=smoothstep(2+j*3,19+j*3,dt)
		var target:=hip+v(92+18*j,-52+6*j)
		var q:=curve3(medal,medal+v(57,-74),target,phase)
		ticket(q,PINK.lerp(SUN,j*.36),-.45+phase*(.36+.21*j),s*phase,1)
		if phase>0:Silk.glimmer(a,q+v(-9,-12),SUN,.58,s*sin(phase*PI))

# A progressive stream curves out from the tablet, with two alternating colours.
func practice_lane(layer:int):
	if layer!=0:return
	var start:=v(63,-107)
	var bend:=v(151,-99)
	var end:=v(184,-204)
	var travel:=smoothstep(-5,29,dt)
	var grow:=smoothstep(-16,1,dt)
	var length0:=maxf(.015,grow)
	cord(start,bend,end,fade(AQUA,s*.51),22,0,length0)
	cord(start,bend,end,fade(INK,s*.9),18,0,length0)
	var count:=10 if plus else 8
	for j in count:
		var phase:=float(j)/(count-1)
		var arrived:=smoothstep(phase-.15,phase,travel)
		var fade_in:=smoothstep(phase-.1,phase,grow)*s
		var mark:=curve3(start,bend,end,phase)
		var hue:=AQUA if j%2==0 else PINK
		Silk.note(a,mark,8.5+1.7*arrived,hue,0,fade_in*(1-.76*arrived),0)
		var lift:=clampf((travel-phase)*3.6,0,1)
		if lift>0 and lift<1:
			Silk.glimmer(a,mark+v(9,-37)*lift,hue,.77,fade_in*sin(PI*lift))
	var tip:=curve3(start,bend,end,travel)
	Silk.wash(a,Silk.SOFT,tip,46,46,0,ICE,s*.83)
	ring(tip,13,fade(PALE,s),1.6)
	Silk.glimmer(a,tip,PALE,.94,s)

func double_chain(layer:int):
	if layer!=2:return
	var phase:=smoothstep(-5,8,dt)
	var mid:=hip+v(11,-10-4*phase)
	for j in 2:
		var dest:Vector2=(n if j==0 else f)+v(-13 if j==0 else 13,-14)
		var hue:=PINK if j==0 else AQUA
		var pos:=curve3(mid,mid+v(-18 if j==0 else 18,4),dest,phase)
		Silk.note(a,pos,15*s,hue,1+j,s if j==0 else s*phase,.48*(1-phase))
		Silk.glimmer(a,pos+v(10,-9),hue,.7,s*sin(phase*PI))
	text_at(mid,"×2",20,SUN,phase*s)

func draw(node,layer:int):
	if id==&"through_the_fire_and_flames" and light:
		anchor(node)
		burning_pages(layer)
		xf()
		return
	if id==&"marathon" or id==&"long_stream_practice" or (id==&"combo_x2" and light):
		anchor(node)
		if id==&"marathon":finish_line(layer)
		elif id==&"long_stream_practice":practice_lane(layer)
		else:double_chain(layer)
		xf()
		return
	if id in IMPROVISED:
		anchor(node)
		keep_stamp(layer)
		solo_cues(layer)
		xf()
		return
	if id in DESKS:
		anchor(node)
		desks(layer)
		xf()
		return
	if id in SCORES:
		anchor(node)
		scoreboard(layer)
		xf()
		return
	if id in ATMOS:
		anchor(node)
		keep_stamp(layer)
		atmosphere(layer)
		xf()
		return
	if id in CHARTS:
		anchor(node)
		chart_objects(layer)
		xf()
		return
	super.draw(node,layer)
	if s<.012:return
	if id==&"stack" and layer==0:Guard.stack(a,dt)
	halos(layer)
	resonance(layer)
	cadence(layer)
	cardpaths(layer)
	ensemble(layer)
	playfield(layer)
	measures(layer)
	anthem(layer)
	limelight(layer)
	xf()
