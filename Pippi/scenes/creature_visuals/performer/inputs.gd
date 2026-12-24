extends RefCounted

# The pads occupy space on the board. They never chase the performing finger.
const PADS:=[Vector2(55,-123),Vector2(93,-123)]
const TOUCH:=[Vector2(62,-122),Vector2(91,-124)]
const TAPS={
	"hand_speed":[15,22,29,36,43,51],
	"warmup":[45],
	"doubletap":[21,29],
	"key_sequence":[21,34,47],
	"muscle_memory":[23,32,47,53]
}
const ATTACKS=[&"touch_device_mod",&"chord_snap",&"finger_switch",&"mmmmmmm"]
var channel:=-1
var action:=-1
var travel:=0.0
var goal:=Vector2.ZERO
var last_tap:=-1

func clear():
	last_tap=-1
	reset_contact()

func reset_contact():
	channel=-1
	travel=0
	action=-1

func evaluate(play):
	reset_contact()
	var id:StringName=play.id
	var at:float=play.tick
	if TAPS.has(id):
		var taps:Array=TAPS[id]
		for i in taps.size():
			var time:float=taps[i]
			var gap:=absf(at-time)
			# A 30 Hz frame in instant mode can cross an entire tap. Play
			# the contact once on that frame, even past the press window.
			if i>last_tap and at>=time-1.15:
				last_tap=i
				gap=0.0
			if gap>3.5:continue
			action=i%2
			travel=1.0-smoothstep(1.15,3.46,gap)
			break
	elif id in ATTACKS:
		var phase:int=maxi(play.beat+play.step_offset,0)
		if play.beat<0:
			if play.ended or not play.waiting:return
			phase=play.step_offset
			travel=smoothstep(play.track.contact-4,play.track.contact-.5,at)
		elif not play.wave_entry.is_empty():
			# A separately queued tap has already lifted from the last key.
			# Only press the new one, even after a long target selection.
			phase+=1
			travel=smoothstep(.49,.95,play.between)
		elif play.known_next and not play.ended:
			if play.between<.5:
				travel=1.0-smoothstep(.08,.46,play.between)
			else:
				travel=smoothstep(.54,.965,play.between)
				phase+=1
		else:
			travel=1.0-smoothstep(.028,.132,play.since)
		action=phase%2
		if id==&"mmmmmmm":action=1-action
	if action<0:return
	goal=TOUCH[action] if id==&"touch_device_mod" else PADS[action]
	if id==&"chord_snap":goal=Vector2(76,-120)
	if travel>.98:channel=action

func fingertip(p)->Vector2:
	if action<0:return p.data.handF
	return p.data.indexTip if action==0 else p.data.middleTip

func apply(p):
	if action<0 or travel<=0.0 or p.afloat or not p.is_open:return
	# Translate the finger chain as one object and distribute the motion
	# over both arm segments. The last knuckle does not stretch to fit.
	var d:Dictionary=p.data
	var current:=fingertip(p)
	var delta:Vector2=(goal-current)*travel*smoothstep(.5,.97,p.release)
	var shoulder:Vector2=d.shoulderF
	var hand:Vector2=d.handF
	var elbow:Vector2=d.elbowF
	var next:=shoulder+(hand+delta-shoulder).limit_length(75.8)
	delta=next-hand
	elbow+=delta*.46
	# Keep the elbow trailing the finger even on the closest key.
	elbow.x=-p.ease_minimum(-elbow.x,11.4-next.x,4.0)
	for i in 4:
		elbow=shoulder+(elbow-shoulder).limit_length(36.3)
		elbow=next+(elbow-next).limit_length(41.4)
	d.elbowF=elbow
	d.handF=next
	d.wristF+=delta
	p.digits()
