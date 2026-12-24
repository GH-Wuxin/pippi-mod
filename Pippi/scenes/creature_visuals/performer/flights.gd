extends RefCounted

# The point here is the geometric centre of a single stylus. The hand
# supplies both ends of the flight so any new stance can still catch it.
# Times = last held, fully clear, start to descend, caught, full turns.
const Tablet=preload("res://Pippi/scenes/vfx/pippi_auto_machine.gd")
const SPINNER := Vector2(130,-219)
const SPANS = {
	"repeat_slider":[11,18,27,38,0],
	"auto_mod":[10,20,44,59,0],
	"backhand_flick":[10,17,35,45,-1],
}

static func slider(at:float)->Vector2:
	# Both directions travel the same cubic. The wavy middle lets the turn
	# be seen even at default combat size.
	return Vector2(191,-103).bezier_interpolate(Vector2(180,-212),Vector2(280,-164),Vector2(253,-254),at)

static func slider_progress(tick:float,beat:int,between:float)->float:
	if beat<0:return smoothstep(14,23,tick)
	var u:=smoothstep(0,1,between)
	return 1.0-u if beat%2==0 else u

static func place(p,id:StringName,tick:float,beat:int,between:float,age:float):
	if not SPANS.has(id):return
	var span:Array=SPANS[id]
	if tick<=span[0] or tick>=span[3]:return
	var lift:=smoothstep(span[0],span[1],tick)
	var drop:=smoothstep(span[2],span[3],tick)
	var altitude:=lift*(1.0-drop)
	var f:=clampf(inverse_lerp(span[1],span[2],tick),0.0,1.0)
	var phase:=TAU*(f-.64*sin(TAU*f)/TAU)
	var pos:=Vector2(119,-215)
	var theta:float=-.56
	var bank:float=-.38
	var cycles:float=span[4]
	match id:
		"repeat_slider":
			var s:=slider_progress(tick,beat,between)
			theta=lerpf(.26,-.72,s)
			bank=-.71+.22*s
			# Follow the slider with the actual nib. The stylus rotates
			# about it, including the change of projected length.
			pos=slider(s)-Vector2.from_angle(theta)*(cos(bank)*p.LENGTH*.5)
		"auto_mod":
			var u:=(age-.33)*4.92
			var nib:=Tablet.pen_path(age)
			theta=1.37-.115*sin(u-.42)+.033*sin(2.6*u)
			bank=-.61-.056*sin(2*u-.3)
			pos=nib-Vector2.from_angle(theta)*(cos(bank)*p.LENGTH*.5)
		"backhand_flick":
			pos=Vector2(136+40*sin(f*PI),-190-28*sin(f*PI))
	var center:Vector2=(p.data.tail+p.data.nib)*.5
	var mark:=center.lerp(pos,altitude)
	mark.y-=sin(altitude*PI)*15.0
	var angle:=lerp_angle(p.pen_angle,theta,altitude)+cycles*phase
	var tilt:=lerpf(p.tilt,bank,altitude)
	# The orbit stays beyond the cheek. Keep the full projected length
	# clear even while the cap swings through horizontal on the way in.
	var radius:=absf(cos(angle))*cos(tilt)*72.0
	var room:float=p.data.neck.x+46.0+radius
	var edge:float=mark.y-p.data.neck.y-absf(sin(angle))*cos(tilt)*69.0
	var arc:=smoothstep(.035,.39,altitude)*(1.0-smoothstep(-9.0,15.0,edge))
	mark.x=lerpf(mark.x,p.ease_minimum(mark.x,room,9),arc)
	var open:=smoothstep(span[0],float(span[0])+3.6,tick)*(1.0-smoothstep(float(span[3])-4.0,span[3],tick))
	p.detach(mark,angle,tilt,open)
	p.spin=cycles*phase
	if id==&"auto_mod":Tablet.spread_arms(p,tick,age)
