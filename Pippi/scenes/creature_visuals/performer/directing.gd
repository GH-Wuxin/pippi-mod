extends RefCounted

const Guard=preload("res://Pippi/scenes/creature_visuals/performer/guard.gd")
var guard_layers:=4
const Track=preload("res://Pippi/scenes/creature_visuals/performer/track.gd")
const Fingers=Track.Fingers
const Props=preload("res://Pippi/scenes/creature_visuals/performer/encore.gd")
# Only the four genuine throws go through Flights. In these pieces Pippi
# pockets the pen for a while, keeping both hands available for the action.
const FREE:=[
	&"marathon",
	&"defend_pippi",
	&"replay",&"map_editor",&"song_select",&"box_select",&"delete_beatmap",&"pp_rework",
	&"sight_read",&"add_to_collection",&"bookmark",&"score_v2_mod",&"no_title",&"true_dj_mag",
	&"spun_out_mod",&"mod_form",&"host_rotate",&"cycle_hit",&"flashlight_mod",&"tear_rain",
	&"everything_will_freeze",&"a_fool_moon_night",&"ooparts",&"ascension_to_heaven",&"galaxy_collapse",&"sound_chimera",
	&"padoru",&"break_section",&"cinema_mod",&"camp_overtime",&"save_me",&"disco_prince",
	&"my_love",&"harumachi_clover",&"supporter",&"number_one",&"yuuaku_no_inori",&"half_time_mod",
	&"hidden_mod",&"hit_sound",&"heat_abnormal",&"kyu_kurarin",&"new_beginnings",&"easy_mod",
	&"bonus_pp",&"ez_power",&"salvage_combo",&"double_time_mod",&"relax_mod",
	&"community_rhythm_game",&"no_fail_mod",&"sidetracked_day",&"tsukinami",&"the_unforgiving",
	&"spectate",&"mutual",&"tag_co_op",&"ready",&"collab",
	&"burning_heart",&"burst",&"bp_fifty",&"combo_break",&"ai_no_sukima",
	&"autopilot_mod",&"composure",&"nightcore_mod",&"perfect_mod",&"see_you_next_time",
	&"sudden_death_mod",&"blue_zenith",&"hit_window",&"new_combo",&"practice_loop",
	&"score_push",&"ange_du_blanc_pur",&"mou_ii_kai",&"genryuu_kaiko",&"rule_cut",
	&"capriccio_in_blue"
]
const HELD:=[
	&"long_stream_practice",&"combo_x2",
	&"hand_speed",&"doubletap",&"vibro",&"grip_tape",&"stack",&"the_big_black",&"aim_lock",
	&"freedom_dive",&"rest_slider",&"through_the_fire_and_flames",&"tower_of_heaven",&"opener",&"miss",&"hit_three_hundred",
	&"warmup",&"speed_change",&"pen_defense",&"flow",
	&"skip_intro",&"furioso_melodia",&"slash_alt",&"key_sequence",&"pen_lift",
	&"count_in",&"tempo_brake",&"muscle_memory",&"quaver"
]
# Keep world-space impacts for attacks and objects attached to a receiver.
const ACCENTS:=[
	&"cross_screen",&"hard_rock_mod",
	&"strike_pippi",&"jump",&"high_ar",&"stream",
	&"low_ar",&"backhand_flick",&"guide_ring",&"offset_shift",&"combo",
	&"full_screen_jump",&"ending_spike",&"farm_pp",&"finger_switch",&"pen_pry",
	&"side_to_side",&"map_bounty",&"fingerlock",&"wait_for_approach",
	&"touch_device_mod",&"daidai_genome",&"yomi_yori",&"stream_attack",&"multiplayer",
	&"snap_stop",&"accelerando",&"off_beat",&"follow_points",&"double_note",
	&"kiai_time",&"slider_tick",&"reupload",&"chord_snap",&"slider_tail",
	&"circles",&"down",&"cant_defeat_airman",&"lionheart",&"first_storm",
	&"kyouran_hey_kids",&"uta",&"bassdrop_freaks",&"gumbarlzo",&"mmmmmmm",
	&"image_material",&"operation_zenithfall"
]
var props:=Props.new()
var id:StringName
var active:=false
var free:=false
var weight:=0.0
var stow:=0.0
var age:=0.0
var t:=0.0
var beat:=0.0
var strike:=0.0
var u:=0.0
var look_at:=Vector2.INF
var palm:=0.0
var plus:=false
var light:=false
var number:=0
var impacts:=0
var length:=0.0
var action:=0.0
var swing:=0.0
var contacts:=0.0
var key:=PackedFloat32Array()

func prepare(play):
	active=false
	weight=0
	look_at=Vector2.INF
	palm=0
	stow=0
	if not play.active():return
	id=play.id
	free=(id in FREE and not (play.light and id==&"genryuu_kaiko")) or (play.light and id in [&"combo_x2",&"kiai_time"])
	if not free and id not in HELD and id not in ACCENTS and id!=&"genryuu_kaiko":return
	t=play.tick
	length=play.track.duration
	var contact:float=play.track.contact
	var into:=minf(15,contact*.6)
	weight=smoothstep(6,into+1,t)*(1.0-smoothstep(length-21,length-10,t))
	if free:
		stow=smoothstep(2,into-2,t)*(1.0-smoothstep(length-14,length-4,t))
	active=weight>.0001 or stow>.0001
	if not active:return
	age=play.age
	beat=t-contact
	strike=1.0-smoothstep(.025,.16,play.impact_age)
	u=clampf((t-6.0)/(length-16.0),0,1)
	action=smoothstep(-14,2,beat)
	swing=sin(PI*action)
	plus=play.plus
	light=play.light
	impacts=maxi(0,play.beat+1)
	contacts=impacts+play.between if play.beat>=0 and play.known_next else float(impacts)
	number=play.beat
	if id==&"stack":guard_layers=Guard.layers(play)
	props.read(self,play)

# Coordinates follow the moving pelvis. Retarget the original channels before
# the arm solver so shoulder reach, wrist pitch and finger curls still apply.
func mix_to(channel:int,value:float):
	key[channel]=lerpf(key[channel],value,weight)

func near(x:float,y:float,angle:float=0.0,open:=0.0):
	mix_to(Track.GRIP_X,x)
	mix_to(Track.GRIP_Y,y)
	mix_to(Track.ANGLE,angle)
	mix_to(Track.NEAR_X,clampf(x*.57-21,-62,22))
	mix_to(Track.NEAR_Y,minf(-6,y*.41-5))
	mix_to(Track.TILT,0)
	palm=open*weight

func far(style:String,x:float=INF,y:float=INF,angle:float=INF):
	var h:Array=Track.Poses.HAND[style]
	for pair in [[Track.RELEASE,1],[Track.FREE_X,x if is_finite(x) else h[0]],[Track.FREE_Y,y if is_finite(y) else h[1]],
			[Track.FAR_X,h[2]],[Track.FAR_Y,h[3]],[Track.PALM,angle if is_finite(angle) else h[4]],
			[Track.SPREAD,h[5]],[Track.INDEX,h[6]],[Track.MIDDLE,h[7]],[Track.FOREGROUND,h[8]]]:
		mix_to(pair[0],pair[1])
	for i in Fingers.COUNT:mix_to(Track.HAND+i,1.0 if Fingers.SHAPES.get(style,-1)==i else 0.0)

func facing(lean:float,head:float):
	mix_to(Track.LEAN,lean)
	mix_to(Track.HEAD,head)

func pose(k:PackedFloat32Array):
	if not active or weight<=0:return
	key=k
	var q:=sin(age*8)
	var l:=cos(age*6)
	var give:=smoothstep(4,23,beat)
	var reach:=smoothstep(-23,-2,beat)
	var lift:=smoothstep(-17,-3,beat)*(1.0-smoothstep(9,28,beat))
	var z:=smoothstep(-2,8,beat)
	if free:
		mix_to(Track.RELEASE,1)
		mix_to(Track.TURN,0)
		if id in [&"sudden_death_mod",&"the_unforgiving",&"no_fail_mod",&"blue_zenith",&"perfect_mod",&"tsukinami",&"ange_du_blanc_pur",&"nightcore_mod",&"new_combo",&"autopilot_mod"]:
			mix_to(Track.X,0)
			mix_to(Track.DROP,0)
	if light:
		match id:
			&"aim_lock":
				far("pinch",55+9*swing,-34-12*swing)
				facing(4-7*lift,6*reach)
				look_at=Vector2(91,-190)
			&"kiai_time":
				facing(9-14*action+6*give,7-15*lift)
				near(-5-28*action,-6-25*lift,-28,.8)
				far("spread",38+34*action,-12-39*lift,-20)
				look_at=Vector2(115,-182-35*lift)
			&"genryuu_kaiko":
				facing(6+7*lift,1-6*lift)
			&"skip_intro":
				far("take",41+22*lift,7-43*action,-15)
				look_at=Vector2(105,-103-79*action)
		if id in [&"aim_lock",&"kiai_time",&"genryuu_kaiko",&"skip_intro"]:
			key=PackedFloat32Array()
			return
	match id:
		&"marathon":
			var recovery:=smoothstep(3,23,beat)
			var tired:=reach*(1-recovery)
			facing(5+18*tired,4+11*tired-9*recovery)
			mix_to(Track.X,0)
			mix_to(Track.DROP,12*tired)
			near(-19+17*tired,-4-8*tired,-22,.6)
			far("chest" if recovery<.36 else "offer_up",38+27*recovery,-32+10*tired-5*recovery)
			look_at=Vector2(67+39*recovery,-119-67*recovery)
		&"long_stream_practice":
			var trail:=smoothstep(-3,28,beat)
			var tap:=sin(PI*clampf(beat+5,0,30)/5)
			facing(10+3*tap,6-11*trail)
			mix_to(Track.X,0)
			mix_to(Track.GRIP_X,-18+38*trail)
			mix_to(Track.GRIP_Y,-3-22*trail+3*tap)
			mix_to(Track.ANGLE,14-28*trail+2*tap)
			far("point",47+9*trail,-40+4*tap,-17)
			look_at=Vector2(79+96*trail,-106-85*trail)
		&"combo_x2":
			if light:
				var split:=smoothstep(-4,7,beat)
				facing(8-11*split,7-8*split)
				near(1-51*split,-16-10*swing,5,.82)
				far("two" if split>.8 else "wide",43+30*split,-17-12*split)
				look_at=Vector2(39+54*split,-153)
		&"defend_pippi",&"pen_defense",&"stack":Guard.pose(self)
		&"replay",&"map_editor",&"song_select",&"box_select":
			var drag:=smoothstep(-14,6,beat)
			facing(15+5*swing,1+6*q)
			near(14+14*drag,-13+3*strike,4)
			far("press",59+12*drag,-15+4*q,10)
			look_at=Vector2(130,-184+15*q)
			if id==&"replay":
				near(27-30*drag,-13+3*strike,3)
				look_at.x=175-75*drag
			if id==&"song_select":far("pinch",55+18*lift,-12-27*lift)
			if id==&"box_select":far("point",46+28*drag,-54+38*drag)
			if id==&"map_editor":far("tick",43+34*drag,-22-24*swing)
		&"delete_beatmap":
			facing(7+9*lift,7)
			near(-12+25*give,-3-14*give,-12,.41)
			far("pick",67,lerpf(-65,-17,action),44)
			look_at=Vector2(102,-133)
		&"pp_rework":
			var deal:=smoothstep(-26,-16,beat)
			var pass_card:=smoothstep(-16,0,beat)
			var arc:=sin(PI*pass_card)
			var nod:=smoothstep(0,5,beat)*(1.0-smoothstep(5,13,beat))
			near(17-31*deal+22*arc,-12-13*arc,-23,.86)
			far("offer",39+18*deal+9*arc,-8+8*deal-10*arc,-10-14*arc)
			facing(4+2*arc+2*nod,9-6*pass_card-4*arc+5*nod-5*give)
			mix_to(Track.WIND,4*arc-2*nod)
		&"sight_read",&"bookmark",&"add_to_collection",&"score_v2_mod":
			near(-14,-13-13*give,4)
			far("pinch",49+7*swing,-13-11*give-15*swing)
			facing(5+4*swing,14-9*give)
			if id==&"sight_read":
				far("point",24+19*q,-12+3*l,19)
				look_at=Vector2(19+22*q,-135+5*l)
			elif id==&"bookmark":far("pick",38,-49+31*action,64)
			elif id==&"score_v2_mod":
				var rewind:=smoothstep(-21,0,beat)*TAU
				far("point",54-18*cos(rewind),-18-21*sin(rewind),-41*cos(rewind))
				near(-25+29*reach,3-24*action,-40,.77)
				facing(9-9*action,12-14*action)
				mix_to(Track.DROP,0)
				look_at=Vector2(126,-176)
			else:
				far("clasp",52-22*give,-11-10*give)
				near(-10,-8-20*give,0)
		&"no_title":
			near(0,-14-3*swing)
			far("pinch",35+39*action,-18-24*action)
			look_at=Vector2(68,-163)
		&"true_dj_mag":
			var scratch:=sin(age*22)*(1-give)
			near(11+10*scratch,-6+3*cos(age*22),5,.22)
			far("ear",41,-66)
			facing(10+4*q,-6+6*sin(age*12))
			mix_to(Track.DROP,7+4*q)
			look_at=Vector2(129,-158)
		&"spun_out_mod":
			near(25,-27,0)
			far("heart",-1,-17,-160)
			facing(-6,3*q)
			mix_to(Track.DROP,3+q)
			look_at=Vector2(136,-173)+Vector2.from_angle(age*9)*25
		&"mod_form":
			facing(0,9+1.5*q)
			mix_to(Track.X,0)
			mix_to(Track.DROP,0.0)
			near(-59,2,-23,.47)
			far("offer",64,1,-18)
		&"host_rotate":
			var toss:=smoothstep(-12,2,beat)
			near(14,-35,-12,.64)
			far("offer_up",50+26*toss,-82+43*toss)
			facing(14*toss,-12+8*toss)
		&"cycle_hit":
			var snap:=smoothstep(-10,1,beat)
			var angle:=lerpf(-1.92,.14,snap)+give*.3
			var grip:=Vector2(-23+54*snap,-23+9*swing)
			var other:=grip+Vector2.from_angle(angle)*15
			near(grip.x,grip.y,rad_to_deg(angle))
			far("closed",other.x,other.y,-10)
			mix_to(Track.FOREGROUND,1.0)
			facing(-15+38*snap,4-8*snap)
			mix_to(Track.X,-11+34*snap-10*give)
			mix_to(Track.WIND,19-41*snap)
		&"flashlight_mod":
			near(21,-21,-5)
			far("hold",45,-17)
			facing(6+9*action,-6+11*swing)
		&"tear_rain":
			var umbrella:=smoothstep(-19,-4,beat)
			near(31+7*umbrella,-6-25*umbrella,-78)
			far("offer",73,-33+7*q)
			facing(-5,-17+19*z)
			look_at=Vector2(95,-280+130*z)
		&"everything_will_freeze":
			near(-14-55*action,-25-4*action,6,.95)
			far("show",48+35*action,-13-18*action,-14)
			mix_to(Track.FAR_X,37+8*action)
			mix_to(Track.FAR_Y,0-12*action)
			facing(12-17*action,5-12*action)
			look_at=Vector2(131,-186)
		&"a_fool_moon_night":
			near(-24,-5-13*strike,-23,.45)
			far("offer",69,-13-27*reach-11*strike)
			facing(11-10*reach,-5+3*q)
		&"ooparts":
			var open:=action+.15*strike
			near(19-24*open,-7-20*open,-4,.65)
			far("offer_up",38+33*open,-10-24*open)
			facing(12-15*reach,10-16*reach)
		&"ascension_to_heaven":
			near(-26-34*reach,-6-16*reach,-12,.94)
			far("sky",57,-44-50*reach)
			facing(6-12*reach,-12+5*strike)
		&"galaxy_collapse":
			var close:=smoothstep(-13,1,beat)
			var open:=smoothstep(11,26,t)*(1.0-close)
			var kick:=smoothstep(0,6,beat)*(1.0-smoothstep(9,26,beat))
			near(27-63*open-28*kick,-21-14*open-9*kick,1,.93)
			far("clasp" if close>.63 else "show",43+38*open+19*kick,-22-6*open-3*kick)
			facing(6-15*open+12*close-27*kick,4-11*open+9*close-23*kick)
			mix_to(Track.WIND,-11*open+16*close-34*kick)
			look_at=Props.Galaxy.origin(t)
		&"sound_chimera":
			near(-12-51*action,-4-27*action,0,.9)
			far("show",33+39*action,-1-32*action)
			facing(19-26*action,19-28*action)
			mix_to(Track.X,0)
			look_at=Vector2(211,-197)
		&"padoru":
			near(-19,-7+7*q,22)
			facing(4+5*q,5*l)
			far("offer_up",34+37*action,-8-56*action+21*give)
			mix_to(Track.WIND,14*q)
		&"break_section":
			near(9,-9-34*lift,-5)
			far("clasp",36,-10-30*lift)
			facing(4,12-16*lift)
			look_at=Vector2(42,-162)
		&"cinema_mod":
			near(3,1,0)
			far("pinch",27,-6-43*lift)
			facing(-5,-10+12*give)
			look_at=Vector2(180,-234)
		&"camp_overtime":
			near(-19,3,0,.42)
			far("cheek",40,-51)
			facing(4,6+16*lift)
		&"save_me":
			near(-23,-29-31*reach,-3,.8)
			far("temple",45,-23-42*reach)
			facing(9,11)
			mix_to(Track.DROP,16+27*reach)
		&"disco_prince":
			near(-40+15*q,4-12*q,-30,.34)
			mix_to(Track.LEAN,5+14*q)
		&"my_love",&"yuuaku_no_inori":
			var pray:=id==&"yuuaku_no_inori"
			near(4+17*give,-22-12*lift,-47,.33)
			far("clasp",22+(17 if pray else 42)*give,-24-11*lift)
			facing(7+5*lift,8+8*lift)
		&"harumachi_clover":
			near(-33,7,-24,.28)
			far("pinch",56,-5-28*action-9*give)
		&"supporter":
			near(-9,-13-6*lift,-12,.19)
			far("pinch",42,-14-7*lift)
			facing(3,8-7*lift)
		&"number_one":
			near(-47,-5-56*lift,-75)
			far("signal")
		&"half_time_mod":
			near(9,-44+1.8*l,-46,.19)
			far("rest",49,-6)
			facing(13,9+7*lift)
			mix_to(Track.DROP,18)
			look_at=Vector2(124,-132)
		&"hidden_mod":
			near(-9,-32,-15,.51)
			far("eyes",38+14*q,-61)
		&"hit_sound":
			near(4+8*q,-28+13*absf(q),38+27*q)
			far("ear")
			facing(7,-6+6*q)
		&"heat_abnormal":
			var drink:=smoothstep(-18,-1,beat)*(1-smoothstep(6,20,beat))
			near(23,-23-22*drink,-104-34*drink)
			far("rest",56,-6)
			facing(2-7*drink,3-15*drink)
			look_at=Vector2(63,-190)
		&"tempo_brake":
			near(-32+6*lift,-16,72)
			far("press",50+20*lift,-42+20*action,16)
			facing(11+6*lift,7-5*give)
			look_at=Vector2(113,-144)
		&"slash_alt":
			var tap:=cos(beat*PI/8.0)
			near(-26,-18-8*tap,64)
			far("show",50,-38+9*tap,-25)
			facing(3+6*tap,7-3*tap)
			look_at=Vector2(88,-69)
		&"kyu_kurarin":
			near(-36+9*q,4,-23,.68)
			far("temple")
		&"new_beginnings":
			near(-16-37*lift,-23+7*q,-5,.59)
			far("show",41+33*lift,-42)
		&"easy_mod":
			near(-21,-13,-20)
			far("one" if light else "two")
			facing(-8,-8+4*l)
		&"perfect_mod":
			var draw:=smoothstep(-22,1,beat)
			var turn:=-1.4+TAU*draw
			var at0:=Vector2(54,-30)+Vector2.from_angle(turn)*19
			near(-21,-6,-14,.42)
			far("point" if beat<3 else "fist",at0.x+7*give,at0.y,-8+32*sin(turn))
			facing(9-11*action,5-8*action+4*give)
			look_at=Vector2(118,-183)+Vector2.from_angle(turn)*34
		&"nightcore_mod":
			near(-22-3*q,-68-2*l,-91,.33)
			far("ear",28+2*l,-69,-120)
			facing(1+5*q,4*sin(age*14)+q*4)
			mix_to(Track.DROP,3+3*cos(age*14))
			mix_to(Track.WIND,6*l)
			look_at=Vector2(147,-171)
		&"double_time_mod":
			var run:=smoothstep(-12,2,beat)
			near(19+18*run,-4-8*swing,14,.82)
			far("press",64+5*run,-2-4*sin(age*29),17)
			facing(4+13*swing,7-13*action)
			mix_to(Track.WIND,-18*run)
			look_at=Vector2(130,-172)
		&"burning_heart",&"ai_no_sukima",&"see_you_next_time":
			var wave_out:=id==&"see_you_next_time"
			near(8-17*give,-25-12*reach,-34,.88)
			if wave_out:
				far("wave",61+7*sin(age*18),-48+6*l,-65-26*q)
				facing(7+11*lift,3+13*lift)
				look_at=Vector2(115,-194)
			else:
				far("offer",35+37*action,-8-22*lift,-9)
				facing(5-11*reach,10-17*action)
				look_at=Vector2(20+97*action,-172-16*lift)
		&"sudden_death_mod",&"no_fail_mod",&"the_unforgiving":
			var protect:=id!=&"sudden_death_mod"
			var cross:=smoothstep(-21,-6,beat)*(1.0-.87*action)
			near(14+16*cross-55*action,-9-21*cross-13*action,-27,.65)
			far("show" if protect else "one",50-34*cross+22*action,-26-9*lift,-14-38*cross)
			facing(10*cross-7*action,7*cross-6*action)
			mix_to(Track.WIND,-14*action)
			look_at=Vector2(118,-174)
		&"tsukinami" when light:
			# Keep both hands near the grip while the pen is being put away.
			near(-12,-4,-31)
			far("closed",38,-34,-72)
			facing(8-13*reach,15-29*reach+7*give)
			mix_to(Track.WIND,9*sin(reach*PI))
			look_at=Vector2(82,-166-106*reach+36*give)
		&"blue_zenith",&"tsukinami",&"ange_du_blanc_pur":
			var rise:=smoothstep(-26,1,beat)
			var wings:=id==&"ange_du_blanc_pur"
			near(9-66*rise,-30+11*rise+8*give,-9,.95)
			far("show" if wings else "sky",27+42*rise,-28-(3 if wings else 45)*rise)
			facing(8-13*rise,15-29*rise+7*give)
			mix_to(Track.WIND,9*sin(rise*PI))
			look_at=Vector2(82,-166-106*rise+36*give)
		&"composure":
			near(-25,-10-15*lift,12,.86)
			far("offer",53,-11-14*lift)
			facing(-3,11*reach-7*give)
			mix_to(Track.DROP,8*reach-6*give)
		&"autopilot_mod":
			near(-15,-17,-40,.47)
			far("pinch" if beat<-5 else "point",35+41*action,-54+21*action)
			facing(3+8*action,-1-5*lift)
			look_at=Vector2(171,-190+15*(1-action))
		&"combo_break",&"burst",&"salvage_combo",&"hit_window",&"new_combo":
			var width:=smoothstep(-14,1,beat)
			var pull:=width if id!=&"salvage_combo" else 1.0-width
			near(9-58*pull,-15-10*swing,18-33*pull,.36 if id==&"combo_break" else .85)
			far("closed" if id==&"combo_break" else "wide",40+35*pull,-14-11*swing)
			facing(7-10*width,9-10*width)
			look_at=Vector2(75,-158)
		&"bonus_pp",&"bp_fifty",&"score_push":
			near(-16-11*action,1-22*lift,-45,.54)
			far("offer_up" if id!=&"bp_fifty" else "wide",47+18*reach,-8-31*action)
			facing(4-6*action,11-23*action)
			look_at=Vector2(94,-142-85*action)
		&"mutual",&"tag_co_op",&"spectate",&"ready",&"collab":
			var watch:=id==&"spectate"
			var tag:=id==&"tag_co_op"
			near(-11-34*action if tag else 0,-12-23*reach,-65,.72)
			far("salute" if watch else ("signal" if id==&"ready" else "invite"),41+28*action,-55 if watch else -19-29*lift)
			facing(4+9*lift,3-12*reach+6*give)
			look_at=Vector2(177,-183)
		&"capriccio_in_blue":
			var conduct:=sin(beat*.21)
			near(-27+14*conduct,-25-26*conduct,-33,.81)
			far("offer_up",51+16*lift,-27+27*conduct,-10+17*conduct)
			facing(3+8*conduct,-3-7*conduct)
			look_at=Vector2(128,-173+24*conduct)
		&"community_rhythm_game":
			near(-10-44*reach,-7-21*reach,0,.97)
			far("invite",42+31*reach,-13-22*reach,-31)
			facing(6-12*reach,11-18*reach+6*give)
			mix_to(Track.X,0)
			mix_to(Track.DROP,2)
			look_at=Vector2(117,-186-18*action)
		&"ez_power":
			var sort0:=sin(PI*reach)
			near(1,-14-21*reach,-31,.28)
			far("point" if beat<3 else "pick",51+26*lift,-18-19*sort0+16*give,-14)
			facing(13+3*lift-10*give,10-9*lift)
			mix_to(Track.X,3)
			look_at=Vector2(92+52*sort0,-160-26*action)
		&"relax_mod":
			near(-35,-9-11*lift,-26,.08)
			far("hush" if light else "relax",49-14*give,-21-24*lift,-13)
			facing(-12*reach,2-12*lift)
			look_at=Vector2(91+91*action,-146)
		&"practice_loop":
			var loop0:=u*TAU*1.21
			near(-32,-4,-33,.31)
			far("point",55+22*cos(loop0),-18+23*sin(loop0),19*sin(loop0))
			facing(9+3*cos(loop0),7*sin(loop0))
			look_at=Vector2(115+44*cos(loop0),-169+32*sin(loop0))
		&"mou_ii_kai":
			near(6,-19,-48,.53)
			far("listen")
			facing(11+4*lift,-9*lift)
			look_at=Vector2(166,-169)
		&"genryuu_kaiko":
			near(-9,-7-14*give,-18,.64)
			far("pick",51+16*lift,21-50*action,31-46*action)
			facing(16-14*action,16-13*action)
			mix_to(Track.DROP,13*(1-action))
			look_at=Vector2(113-38*action,-112-52*action)
		&"rule_cut":
			near(-29,-3,0,.56)
			far("two",44+32*reach,7-54*action,-14)
			facing(9-8*action,10-17*action)
			look_at=Vector2(128,-146-36*action)
		&"sidetracked_day":
			near(-21,-10,-23,.68)
			far("side",41+26*lift,-8-32*lift,-22)
			facing(4-8*lift,9-19*lift)
			look_at=Vector2(146,-130-51*action)
		&"offset_shift":
			look_at=Vector2(127,-176)
	key=PackedFloat32Array()

func apply(rig):
	rig.stowed=stow
	if not active:return
	rig.open_near=palm
	if weight<=0:return
	var d:Dictionary=rig.data
	if id==&"tsukinami" and light:
		wrath_arms(rig)
	elif free and weight>0:
		var shoulder:Vector2=d.shoulderN
		var hand:Vector2=d.handN
		var bend:=clampf((hand.y-shoulder.y)*.62+13,14,32)
		var elbow:=shoulder+Vector2(clampf((hand.x-shoulder.x)*.46-15,-29,15),bend)
		for i in 3:
			elbow=shoulder+(elbow-shoulder).limit_length(36.3)
			elbow=hand+(elbow-hand).limit_length(41.5)
		d.elbowN=Vector2(d.elbowN).lerp(elbow,weight)
		var fore:Vector2=hand-d.elbowN
		var axis:=fore.normalized()
		if id in [&"sound_chimera",&"everything_will_freeze",&"mod_form",&"ascension_to_heaven",&"new_beginnings"]:
			axis=Vector2.from_angle(lerp_angle(axis.angle(),-2.73,.63))
		d.wristN=Vector2(d.wristN).lerp(hand-axis*minf(8.9,fore.length()*.52),weight)
	if id==&"heat_abnormal":
		var drink:=smoothstep(-18,-1,beat)*(1-smoothstep(6,20,beat))
		var target:Vector2=d.neck+Vector2(13.5,-11.2).rotated(rig.face_angle)+Vector2(-6,22).rotated(-1.33)
		var delta:Vector2=(target-d.handN)*weight*drink
		d.handN+=delta
		d.wristN+=delta
		d.elbowN+=delta*.48
		rig.set_barrel(d.handN)
		rig.digits()
	if id==&"defend_pippi":
		var fold:=Vector2.from_angle(-.96)
		d.wristN=Vector2(d.wristN).lerp(d.handN-fold*7.6,weight*.84)
	if id==&"pp_rework":
		look_at=props.cost_marker(0,(d.handN+d.handF)*.5)
	elif id==&"mod_form":
		hover(rig)
	elif id in [&"ascension_to_heaven",&"number_one"]:
		var shift:=Vector2(0,-(36.0 if id==&"ascension_to_heaven" else 23.0)*weight)
		for pt in d:
			if d[pt] is Vector2:d[pt]+=shift
		rig.set_barrel(d.handN)
		rig.digits()

# The elbows lead the sweep. The wrists follow the forearms instead of
# aiming the fingers straight up while the forearms point sideways.
func wrath_arms(rig):
	var lift:=smoothstep(12,32,t)*(1.0-smoothstep(55,73,t))
	var sweep:=smoothstep(14,35,t)*(1.0-smoothstep(53,73,t))
	var release:=smoothstep(17,33,t)*(1.0-smoothstep(54,69,t))
	var settle:=smoothstep(35,54,t)*sweep
	# Let the pen sockets own both hands until the grip actually opens.
	var blend:=smoothstep(.18,.70,rig.release)*smoothstep(.45,.94,stow)
	rig.free_arm("N",119+29*lift,10+171*sweep-10*settle,8*sweep,20+9*sweep,blend)
	rig.free_arm("F",60-67*lift+7*settle,-76+37*sweep+4*settle,-10*sweep,22+7*sweep,blend)
	rig.palms=release
	rig.open_near=release
	rig.set_barrel(rig.data.handN)
	rig.digits()

# Let the legs trail behind the lift. Preserve each segment length and
# hinge the shoes from their own ankle instead of turning the far shoe over.
func hover(rig):
	var d:Dictionary=rig.data
	var rise:=smoothstep(7,30,t)*(1-smoothstep(length-35,length-11,t))
	if rise<=0.0:return
	var shift:=Vector2(0,(-40.0+4.0*cos(age*6.0))*rise)
	for pt in d:
		if d[pt] is Vector2:d[pt]+=shift
	for side in ["N","F"]:
		var front:bool=side=="N"
		var hip:Vector2=d["hip"+side]
		var thigh:Vector2=d["knee"+side]-hip
		var shin:Vector2=d["ankle"+side]-d["knee"+side]
		var shoe:Vector2=d["toe"+side]-d["ankle"+side]
		var delay:=1.0 if front else 4.0
		var fold:=smoothstep(7+delay,29+delay,t)*(1-smoothstep(length-36+delay,length-16+delay,t))
		var drift:=sin(age*6.0-delay*.29)
		var thigh_angle:=deg_to_rad((76.0 if front else 80.5)+drift*1.5)
		var shin_angle:=deg_to_rad((132.0 if front else 101.0)+drift*3.4)
		var pitch:=deg_to_rad((40.0 if front else 25.0)+drift*2.8)
		var knee:=hip+thigh.rotated(wrapf(thigh_angle-thigh.angle(),-PI,PI)*fold)
		var ankle:=knee+shin.rotated(wrapf(shin_angle-shin.angle(),-PI,PI)*fold)
		d["knee"+side]=knee
		d["ankle"+side]=ankle
		d["toe"+side]=ankle+shoe.rotated(wrapf(Vector2(20,18).angle()+pitch-shoe.angle(),-PI,PI)*fold)
	rig.set_barrel(d.handN)
	rig.digits()

func expression(a):
	if not active or weight<=0 or a.hurt>0:return
	var joy:=0.0
	match id:
		&"marathon":
			var tired:=weight*smoothstep(-14,-1,beat)*(1.0-smoothstep(1,14,beat))
			a.look.lids*=1.0-.94*tired
			a.mood.jaw=lerpf(a.mood.jaw,.19,tired)
			a.mood.smile=lerpf(a.mood.smile,-.22+.75*smoothstep(7,19,beat),weight)
		&"defend_pippi",&"pen_defense",&"stack":
			var brace:=smoothstep(-3,1,beat)*(1.0-smoothstep(2,8,beat))
			a.look.lids*=1.0-.31*brace
			a.mood.jaw=lerpf(a.mood.jaw,.02,weight)
			a.mood.smile=lerpf(a.mood.smile,-.22-.32*brace,weight)
		&"mod_form",&"camp_overtime":
			a.look.lids*=1.0-smoothstep(.12,.94,weight)
			a.mood.jaw=.1
		&"composure",&"ange_du_blanc_pur",&"tsukinami":
			var calm:=weight*smoothstep(-20,-6,beat)*(1-smoothstep(4,15,beat))
			a.look.lids*=1.0-calm
			a.mood.smile+=.25*calm
		&"nightcore_mod",&"see_you_next_time",&"perfect_mod":
			var grin:=weight*smoothstep(-5,3,beat)*(1-smoothstep(11,22,beat))
			a.look.lids*=1.0-grin
			a.laughing=grin
			a.mood.smile+=.74*grin
			a.mood.jaw=lerpf(a.mood.jaw,.38 if id==&"nightcore_mod" else .12,grin)
		&"sudden_death_mod",&"the_unforgiving",&"autopilot_mod":
			a.look.lids*=1.0-.22*weight
			a.mood.smile=lerpf(a.mood.smile,-.38,weight)
			a.mood.jaw=lerpf(a.mood.jaw,.02,weight)
		&"pp_rework":
			var follow:=weight*smoothstep(-24,-16,beat)*(1.0-smoothstep(13,22,beat))
			a.look.lids=lerpf(a.look.lids,.96,follow)
			a.mood.smile=lerpf(a.mood.smile,.24+.85*smoothstep(-1,8,beat),weight)
			a.mood.jaw=lerpf(a.mood.jaw,.02,weight)
		&"spun_out_mod",&"half_time_mod":
			a.look.lids*=1.0-.56*weight
			a.mood.smile=lerpf(a.mood.smile,.08,weight)
		&"break_section":
			a.mood.width*=1.0-weight*.56
			a.mood.jaw=lerpf(a.mood.jaw,.16,weight)
		&"padoru",&"supporter",&"easy_mod",&"number_one":
			joy=weight*smoothstep(-8,1,beat)*(1.0-smoothstep(9,21,beat))
			a.laughing=joy
			a.look.lids*=1.0-joy
			a.mood.jaw=lerpf(a.mood.jaw,.77,joy)
			a.mood.smile=lerpf(a.mood.smile,1,joy)
		&"flashlight_mod",&"aim_lock":
			a.look.lids*=1.0-.28*weight
			a.mood.smile-=.5*weight

func draw_back(a):
	if active and weight>.01:props.draw(a,0)

func draw_middle(a):
	if active and weight>.01:props.draw(a,1)

func draw_front(a):
	if active and weight>.01:props.draw(a,2)
