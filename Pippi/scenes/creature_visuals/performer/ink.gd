extends RefCounted
const Flights=preload("res://Pippi/scenes/creature_visuals/performer/flights.gd")
const ROSE=Color("ff72ab")
const AQUA=Color("5ee5e1")
const GOLD=Color("ffc753")
const BLUE=Color("7cbcff")
const VIOLET=Color("bc93ff")
const PAPER=Color("fff8e9")

# Short, local markings. The card stage still owns distant impacts and
# playfield effects. Keep the hand and the expression clear at combat size.
static func pigment(id:StringName)->Color:
	match id:
		&"flow",&"ascension_to_heaven",&"slider_tick",&"the_big_black",&"blue_zenith",&"down",&"aim_lock",&"tear_rain":return BLUE
		&"repeat_slider",&"double_note",&"finger_switch",&"perfect_mod",&"spun_out_mod",&"ooparts",&"box_select",&"practice_loop",&"everything_will_freeze",&"map_editor":return AQUA
		&"jump",&"full_screen_jump",&"kiai_time",&"hard_rock_mod",&"number_one",&"disco_prince",&"flashlight_mod",&"lionheart",&"bassdrop_freaks",&"through_the_fire_and_flames":return GOLD
		&"galaxy_collapse",&"sound_chimera",&"a_fool_moon_night",&"yomi_yori",&"mod_form",&"host_rotate",&"operation_zenithfall",&"image_material",&"replay":return VIOLET
	return ROSE

static func diamond(a,p:Vector2,size:float,alpha:float,hue:Color):
	if size<.1 or alpha<.008:return
	a.draw_circle(p,size*1.6,Color(hue,alpha*.14))
	a.draw_colored_polygon(PackedVector2Array([
		p+Vector2(0,-1.44)*size,p+Vector2(.27,-.25)*size,p+Vector2(1,0)*size,p+Vector2(.27,.25)*size,
		p+Vector2(0,1.44)*size,p+Vector2(-.27,.25)*size,p+Vector2(-1,0)*size,p+Vector2(-.27,-.25)*size
	]),Color(hue.lightened(.65),alpha))

static func slider(a,frame:float):
	var alpha:=smoothstep(7,16,frame)*(1.0-smoothstep(28,39,frame))
	if alpha<.008:return
	var path:=PackedVector2Array()
	for j in 26:path.append(Flights.slider(j/25.0))
	a.draw_polyline(path,Color(PAPER,alpha*.54),9.5,true)
	a.draw_polyline(path,Color("353356",alpha*.79),6.8,true)
	for j in range(2,25,3):
		a.draw_circle(path[j],1.36,Color(AQUA,alpha*.86),true,-1,true)
	for i in 2:
		var p:=path[0] if i==0 else path[25]
		var hue:=ROSE if i==0 else AQUA
		a.draw_circle(p,9.6,Color("373252",alpha*.95),true,-1,true)
		a.draw_arc(p,9.4,0,TAU,28,Color(hue,alpha*.98),1.66,true)
		var s:=1.0 if i==0 else -1.0
		a.draw_polyline([p+Vector2(-3.1,s*2),p+Vector2(0,-1.6*s),p+Vector2(3.1,s*2)],Color(PAPER,alpha),1.46,true)
	if a.rig.afloat:
		var mark:Vector2=a.d.nib
		var contact:float=1.0-smoothstep(0.0,.14,a.play.impact_age)
		var glow:=AQUA if a.play.beat%2==0 else ROSE
		a.draw_arc(mark,13.4,0,TAU,30,Color(PAPER,alpha*.80),1.31,true)
		if contact>.01:
			a.draw_arc(mark,21.5-7*contact,0,TAU,32,Color(glow,contact*alpha*.85),1.42,true)

static func under(a):
	var state=a.play
	match state.id:
		&"auto_mod":Flights.Tablet.draw(a)
		&"repeat_slider":slider(a,state.tick)
		&"mmmmmmm":
			# Key feedback for gestures without physical key caps.
			var k=a.inputs
			if k.action<0 or k.travel<.20:return
			var f:float=k.travel
			var tint:=AQUA if k.action else ROSE
			a.draw_set_transform(k.goal+Vector2(0,1.1),0,Vector2(1,.41))
			a.draw_circle(Vector2.ZERO,10,Color(tint,.28*f))
			a.draw_arc(Vector2.ZERO,18-6*f,0,TAU,22,Color(tint.lightened(.49),f*.91),1.6,true)
			a.draw_set_transform(Vector2.ZERO)
		&"lionheart",&"guide_ring",&"grip_tape":
			var t:float=state.tick
			var at:float=state.track.contact
			if state.id==&"lionheart":at=46 if state.light else 17
			var power:=smoothstep(at-7,at,t)*(1-smoothstep(at+1,at+13,t))
			if power<.005:return
			var mid:Vector2=a.d.handN.lerp(a.d.handF,.72)
			var normal:Vector2=a.rig.pen_up
			a.draw_line(a.d.handN+normal*8.0,a.d.handF+normal*8.0,Color(AQUA,.55*power),2.2,true)
			diamond(a,mid+normal*8,3.9,power,AQUA)

static func front(a):
	var p=a.play
	if a.rig.afloat or not p.active():return
	var t:float=p.tick
	var offset:float=t-p.track.contact
	match p.id:
		&"miss":
			var slip:=smoothstep(23,29,t)*(1.0-smoothstep(35,49,t))
			if slip<.01:return
			var h:Vector2=a.d.head+Vector2(-39,-23).rotated(a.rig.face_angle)
			for j in 2:
				var dir:=Vector2.from_angle(-2.98+j*.57)
				a.draw_line(h+dir*7,h+dir*(8.5+slip*(6-2*j)),Color("fff3d9",slip),1.85,true)
		&"number_one",&"disco_prince",&"bonus_pp",&"easy_mod",&"new_combo",&"padoru":
			var v:=smoothstep(-4,0,offset)*(1.0-smoothstep(3,11,offset))
			if v<.008:return
			var point:Vector2=a.d.indexTip
			diamond(a,point+Vector2(4,-5),4.2*v,v,GOLD)
			diamond(a,point+Vector2(10,1),1.7*v,v,PAPER)
		&"kyu_kurarin",&"heat_abnormal":
			var effort:=smoothstep(-9,-1,offset)*(1.0-smoothstep(9,22,offset))
			if effort<.001:return
			var at:Vector2=a.d.neck+Vector2(5,-19).rotated(a.rig.face_angle)
			var f:=clampf((offset+8)/31,0,1)
			var drop:=at+Vector2(-19,4.0+f*11.0)
			a.draw_circle(drop,1.72,Color("a4f2ff",effort*.88),true,-1,true)
			a.draw_line(drop,drop+Vector2(.42,-3.1),Color("c2faff",effort*.71),1.28,true)
		&"stream",&"the_big_black",&"down",&"double_note",&"opener",&"kiai_time",&"high_ar",&"ending_spike",&"jump",&"yomi_yori",&"operation_zenithfall",&"combo":
			if p.beat<0 or p.impact_age>.113:return
			var life:float=1.0-p.impact_age/.113
			diamond(a,a.d.nib,4.6*life,life,a.trail_color)
