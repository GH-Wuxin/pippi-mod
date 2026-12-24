extends RefCounted
# Facial action curves use the card clock (anticipation/release) and the
# contact clock (impact). A volley shares one expression, with small pulses.
static func apply(a):
	var p=a.play
	a.focus=0
	a.grit=0
	a.flush=0
	if a.hurt>0:
		a.focus=-smoothstep(0,.14,a.hurt)
		return
	if not p.active():return
	var t:float=p.tick
	var b:float=t-p.track.contact
	var w:=smoothstep(1.0,minf(11,p.track.contact*.61),t)*(1-smoothstep(9,26,b))
	var hit:float=smoothstep(-6,-.4,b)*(1-smoothstep(3,12,b))
	var release:=smoothstep(7,16,b)*(1-smoothstep(18,30,b))
	var teeth:=0.0
	var jaw:=.03
	var smile:=-.68
	var intensity:=.74
	var size:=1.06
	match p.id:
		&"strike_pippi",&"high_ar",&"hard_rock_mod",&"jump",&"cross_screen",&"stream",&"the_big_black":
			match p.track.accent:
				"heavy","bound":
					var inhale:=smoothstep(-20,-11,b)*(1-smoothstep(-7,-3,b))
					intensity=.68+.31*hit
					size=1.05+.43*hit
					jaw=.22*inhale+.89*hit
					teeth=.74*hit
					a.flush=.61*hit
				"sweep":
					teeth=.89*hit
					jaw=.43*hit
					smile=-.31+.96*release
					intensity=.73
					size=1.31
				"snap":
					intensity=.95
					smile=-.74+1.89*release
					size=.91
				"drum":
					intensity=1.0
					jaw=.14+.14*sin(p.age*6.2)
					smile=-.66
					size=1.12
				"burst":
					jaw=.16+.51*hit*float(p.beat>=0 and not p.known_next)
					smile=-.51
					teeth=.5*hit
				_:jaw=.5*hit
		&"yomi_yori",&"ending_spike",&"bassdrop_freaks",&"down",&"first_storm",&"operation_zenithfall":
			var exhale:float=1-smoothstep(.03,.14,p.impact_age)
			intensity=.82+.17*hit
			jaw=.2+.44*hit+.21*exhale
			teeth=.63*hit+.18*exhale
			size=1.22+.14*hit
			smile=-.84+.35*release
			a.flush=.43*w*hit
		&"kiai_time",&"full_screen_jump",&"kyouran_hey_kids",&"gumbarlzo",&"through_the_fire_and_flames":
			intensity=.55+.22*hit
			smile=.19+1.13*release
			size=1.24
			jaw=.14+.71*hit+.21*release
			a.flush=.49*w*hit
		&"uta":
			intensity=.18
			jaw=.2+.36*hit+.09*sin(12*p.age)
			smile=.07+.7*release
			size=.86+.1*cos(7*p.age)
		&"finger_switch",&"touch_device_mod",&"mmmmmmm",&"chord_snap",&"stream_attack":
			var ready:float=1-smoothstep(.0,.18,p.impact_age)
			intensity=.72+.07*ready
			jaw=.08+.14*ready
			smile=-.35+1.12*release
			size=.91
		&"farm_pp",&"map_bounty",&"daidai_genome",&"reupload",&"circles":
			intensity=.43
			jaw=.09+.19*hit
			smile=-.31+1.37*smoothstep(-4,9,b)
			size=.96+.22*release
		&"lionheart",&"pen_pry",&"snap_stop",&"fingerlock":
			intensity=.7+.26*hit
			teeth=.79*hit
			jaw=.47*hit
			smile=-.58
			size=1.17
		&"wait_for_approach",&"off_beat",&"image_material":
			intensity=.58+.28*(1.0-hit)
			size=.82+.13*hit
			jaw=.18*hit
			smile=-.46+.79*release
		&"sound_chimera":
			a.mood.smile=lerpf(a.mood.smile,1.62,w)
			a.look.lids*=1.0-.38*w
			a.mood.jaw=lerpf(a.mood.jaw,.49,hit)
			a.mood.width+=.29*w
			a.focus=.42*w
			return
		&"everything_will_freeze":
			intensity=.67
			smile=-.43
			size=.82
		&"galaxy_collapse":
			smile=-.53
			intensity=.68+.24*hit
			jaw=.14+.41*hit
			a.flush=hit*.5
			size=.81
		&"break_section":
			var sip:=smoothstep(-12,-3,b)*(1-smoothstep(7,18,b))
			a.look.lids*=1.0-smoothstep(-9,0,b)*(1-smoothstep(19,29,b))
			a.laughing=.81*release
			a.flush=.87*(sip+release*.7)
			a.mood.smile=lerpf(a.mood.smile,1.6,release)
			a.mood.width=lerpf(a.mood.width,1.33,release)
			a.mood.jaw=lerpf(a.mood.jaw,.59,release)
			return
		&"mod_form":
			a.mood.smile=lerpf(a.mood.smile,1.35,a.direction.weight)
			return
		&"spun_out_mod":
			var smug:float=a.direction.weight*smoothstep(-14,2,b)
			a.mood.smile+=1.7*smug
			a.mood.width+=.29*smug
			a.flush=smug*.55
			return
		_:
			if not p.attack or a.rig.afloat or (a.direction.active and not p.id in a.direction.ACCENTS) or p.track.gaze!="target":return
			intensity=.48
			jaw=.32*hit
	a.focus=w*intensity
	a.grit=teeth*w
	a.look.lids=lerpf(a.look.lids,.96-.21*intensity,w)
	a.mood.jaw=lerpf(a.mood.jaw,jaw,w)
	a.mood.smile=lerpf(a.mood.smile,smile,w)
	a.mood.width=lerpf(a.mood.width,size,w)
	if release>0 and p.id in [&"the_big_black",&"hard_rock_mod",&"jump"]:
		a.mood.jaw+=release*.29
		a.mood.width*=1-release*.33
		a.look.lids*=1-.26*release
