extends RefCounted

# One continuous face clock, in 60 Hz ticks. Switching the body clip never
# restarts breathing, blinking or the current line of sight.
var gaze:=Vector2.ZERO
var lid:=1.0
var smile:=1.0
var jaw:=0.0
var width:=1.0
var breath:=0.0

static func pulse(t:float,start:float,peak:float,hold:float,end:float)->float:
	return smoothstep(start,peak,t)*(1.0-smoothstep(hold,end,t))

func evaluate(t:float,body):
	# Space blinks unevenly. A short closing phase and slower reopening
	# keep the eyes fully closed for only a couple of frames.
	var cycle:=floorf((t+27.0)/228.0)
	var blink_at:=76.0+228.0*cycle+31.0*sin(cycle*3.91)
	var blink:=pulse(t-blink_at,-4.5,-.5,1.6,8.5)

	# Small shifts of attention with long holds. No per-frame random noise.
	var glance_cycle:=floorf(t/137.0)
	var local:=fposmod(t,137.0)-10.0*sin(2.15*glance_cycle)
	var look:=pulse(local,22,30,64,78)
	var offset:=Vector2(-5.8*cos(glance_cycle*2.37),3.8*cos(glance_cycle*1.7+.58))
	gaze=offset*look+Vector2(.62*sin(t*.037),.56*sin(t*.029))
	gaze.y-=clampf(body.face_angle*10.0,-3.1,3.1)
	# Follow a hovering object with a small glance towards its centre.
	gaze=gaze.lerp(Vector2(3.2,-5.4),body.rise*.93)

	# Relax the lips on an exhale, leaving the same slight smile throughout.
	# A soft response to exertion is shared across all movements.
	var phase:=TAU*t/203.0+.28*sin(t*.018)-.52
	breath=.5+.5*sin(phase)
	var exhale:=.5+.5*sin(phase-1.32)
	var effort:float=clampf(body.strength,0,1)
	var part:=smoothstep(.53,.98,exhale)*(.68+.29*cos(t*.020))
	jaw=clampf(part*.29+effort*.083,0.0,.31)
	width=1.0+.042*(1-breath)-.115*part-.044*effort
	smile=.90+.18*breath-.12*effort
	lid=(1.0-.056*exhale-.046*effort)*(1.0-blink)
