extends "res://Pippi/scenes/creature_visuals/performer/stagecraft.gd"

# Collab can start the caster's previous attack before the sixth frame of
# this gesture. The meeting point has its own short clock. It owns no hands,
# card callbacks, hit count or target and never delays a teammate's replay.
var running:=false
var seats:=1
var contact:=0.0
var duration:=0.0

func start(score):
	age=0
	s=0
	seats=1
	contact=score.contact
	duration=score.duration
	running=true

func clear():
	running=false
	s=0
	seats=1

func advance(delta:float):
	if not running:return
	age+=delta
	t=age*60.0
	dt=t-contact
	s=band(t,6.0,minf(15,contact*.60)+1.0,duration-21.0,duration-10.0)
	if t>=duration-10.0:clear()

func draw_cue(node):
	if not running or s<.012:return
	anchor(node)
	xf()
	var count:=mini(seats,6)
	var hub:=v(127,-173)
	var join:=smoothstep(-23,-2,dt)
	var phase:=smoothstep(-20,12,dt)
	var close:=smoothstep(0,21,dt)
	var r:=v(64,43)*s
	var spin:=phase*TAU
	oval_arc(hub,r,-.19,0,TAU,fade(IVORY,s*.73),1.56)
	oval_arc(hub,r,-.19,spin-.91,spin,fade(SUN,s),3.26)
	for j in 4:
		var at0:=orbit_pt(hub,r,spin-.079*j,-.19)
		ball(at0,(5-j)*s,fade(HONEY,s))
	for i in count:
		var theta:=TAU*i/count-PI*.5
		var point:=hub.lerp(orbit_pt(hub,r,theta,-.19),join)
		var tint:Color=PALETTE[i%PALETTE.size()]
		ticket(point.lerp(hub,close),tint,.17*cos(theta+age),s*.62,1)
		glow_line(hub,point,fade(tint,close*(1.0-close)*s*3.2),1.64)
	radiate(hub,close,75,14,SUN)
	jewel(SAPPHIRE,hub,(22+close*27)*s,spin*.31,s)
	if seats>6:
		at(hub+v(0,58),0,s)
		panel(-19,-10,38,20,INK_BLUE,1.41,4,ICE)
		digits(Vector2.ZERO,seats,IVORY,1.13)
		xf()
