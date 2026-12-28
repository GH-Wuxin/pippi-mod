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

# Reuse the same chart cards, light blooms and ink as the rest of the cast.
# These effects follow the sockets, so every seat can mirror and scale them.
func clear_charts(layer:int):
	var burst:=id==&"kiai_time"
	var count:=6 if burst else (2 if plus else 1)
	if layer==0 and burst:
		# Two shrinking meter crescents feed the outward downbeat.
		var hub:=hip+v(0,-19)
		var strength:=s*(1.-extra)
		var radius:=s*(42.+86.*k+16.*extra)
		Silk.wash(a,Silk.SOFT,hub,radius*1.38,radius*.99,-.16,MAUVE,strength*.38)
		for j in 2:
			var hue:=PINK if j==0 else AQUA
			var phase:=age*2.4+j*PI
			var axis:=v(radius*1.19,radius*.84)
			var extent:=2.88*(1.-.67*extra)
			Silk.sheen(a,hub,axis,-.16,phase,phase+extent,hue,strength,5.)
			var cursor:=hub+(Vector2.from_angle(phase+extent)*axis).rotated(-.16)
			Silk.glimmer(a,cursor,hue,.8,strength)
			for z in 11:
				var radial:=Vector2.from_angle(phase+extent*(z+.3)/11.)
				var shift:=(radial*axis).rotated(-.16)
				var tip:=hub+shift*1.054
				Silk.streak(a,tip,tip+shift.normalized()*(4.+7.*sin(z*1.54+age*9.)**2),2.,hue,strength)
	if layer!=(0 if burst else 2):return
	for i in count:
		var arc0:=float(i)/maxf(1,count-1)
		var origin:=hip+v(85+27*i,-28+17*sin(arc0*PI))
		if burst:
			var side:=-1. if i<3 else 1.
			origin=hip+v(side*(52.+28.*(i%3)),10.-15.*(i%3))
		var cut:=smoothstep(-10+i*1.7,11+i*1.7,dt)
		var dest:=origin+v((arc0-.5)*62 if burst else 59,-101 if burst else -66)
		var p:=curve3(origin,origin+v(-9,-49),dest,cut)
		var tint:=PINK if i%2==0 else MAUVE
		if cut>0. and cut<1.:
			Silk.streak(a,p.lerp(origin,.55),p,4.,tint,s*sin(PI*cut))
		card(p,tint,(arc0-.5)*.43+cut*.37,s*(1.-cut),false)
		for j in 6:
			var spread:=Vector2.from_angle(1.047*j+i*.77)*(4.+cut*25)
			star(p+spread,4.2*s*sin(PI*cut),SUN if j%2==0 else tint)
		if cut>0 and cut<1:Silk.glimmer(a,p,PALE,1.,s*sin(PI*cut))

func artifact_latch(layer:int):
	if layer!=2:return
	var seal:=f+v(20,-22)
	var radius:=18.+12*(1.-k)
	for i in 3:
		var z:=i*TAU/3.+(1.-k)*1.4
		var hub:=seal+Vector2.from_angle(z)*radius
		arc(seal,radius,z-.82,z+.82,fade(SUN,s),3.)
		ball(hub,4*s,HONEY,1.,PALE)
	var face:=s*(.53+.47*k)
	ball(seal,12*face,DARK,1.8,SUN)
	star(seal,10*face,PALE,6,age*.9)
	Silk.glimmer(a,seal+v(-8,-8),SUN,.93,s*sin(PI*extra))

func silence_meter(layer:int):
	if layer!=2:return
	var base:Vector2=a.d.nib+v(15,0)
	for i in 9:
		var level:=1.-smoothstep(-8.+i,7.+i,dt)
		var height:=1.+(7.+16.*absf(sin(i*2.+age*7.)))*level
		var p:=base+v(6*i,0)
		line(p-v(0,height),p+v(0,height),fade(MAUVE.lerp(AQUA,1.-level),s),3.)
	var at0:=base+v(24,-22.)
	if extra>0:
		ring(at0,10.*extra,fade(ICE,s),1.8)
		line(at0+v(-6,6)*extra,at0+v(6,-6)*extra,fade(AQUA,s),1.3)

func reclaim(layer:int):
	if layer!=2:return
	var choose:=id==&"song_select"
	var origin:=hip+v(125,25)
	var p:=curve3(origin,origin+v(11,-80),f+v(14,-9),k)
	for i in 4:
		var mote:=curve3(origin,origin+v(11,-80),f+v(14,-9),clampf(k-i*.09,0,1))
		ball(mote,(5-i)*s,fade(SUN,.6*s))
	card(p,AQUA if choose else RED,.38*(1-k)-.16*k,1.33*s)
	Silk.glimmer(a,p+v(11,-17),PALE,.84,s*sin(PI*extra))

func draw(node,layer:int):
	if light and id in [&"aim_lock",&"kiai_time",&"genryuu_kaiko",&"sidetracked_day",&"song_select",&"skip_intro"]:
		anchor(node)
		match id:
			&"aim_lock":artifact_latch(layer)
			&"kiai_time",&"sidetracked_day":clear_charts(layer)
			&"genryuu_kaiko":silence_meter(layer)
			_:reclaim(layer)
		xf()
		return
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
