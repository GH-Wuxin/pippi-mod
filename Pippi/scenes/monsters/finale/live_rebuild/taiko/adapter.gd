extends "res://Pippi/scenes/monsters/finale/live_rebuild/taiko/rig.gd"

const Battle = preload("res://Pippi/scenes/monsters/finale/actor.gd")

# Seconds before contact, extension, compression and return. Alternating
# gloves overlap: the next hand is loaded while the other one recoils.
const STROKES := {
	"pair": Vector4(.44,.133,.024,.21),
	"roll": Vector4(.41,.106,.012,.063),
	"crush": Vector4(.67,.132,.038,.28),
	"bass": Vector4(.58,.116,.045,.36),
	"jab": Vector4(.28,.085,.020,.16)
}
const FOLLOW_UP := {
	"pair": Vector4(.225,.104,.024,.20),
	"roll": Vector4(.087,.063,.010,.059),
	"crush": Vector4(.32,.116,.035,.28)
}
const LOAD_WEIGHT := {"pair":0.48,"roll":0.25,"crush":0.76,"bass":1.0,"jab":0.32}

var _clock := 0.0
var _motion := "idle"
var _u := 0.0
var _hurt := 0.0
var _beat := 1
var _total := 1
var _values := PackedInt32Array()
var _masked := false
var _lean := 0.0
var _compress := 0.0
var _tilt := 0.0
var _nod := 0.0
var _pistons := [Vector4.ZERO, Vector4.ZERO]

func setup(_species: String) -> void:
	sample(0.0,"idle",0.0,9.0,false)

func set_battle_context(beat_no: int,beat_count: int,_intent: String,values: PackedInt32Array,masked: bool) -> void:
	_total = maxi(1,beat_count)
	_beat = clampi(beat_no,1,_total)
	_values = values
	_masked = masked

func _val(index: int) -> int:
	return _values[index] if index<_values.size() else 0

func _stroke(dt: float, k: Vector4) -> Vector4:
	var load_arm := smoothstep(-k.x, -k.y, dt) * (1.0 - smoothstep(-k.y, 0.0, dt))
	var x := clampf(1.0 + dt / k.y, 0.0, 1.0)
	# Maintain velocity through the last part of the extension.
	var reach := x*x*(1.6-.6*x) * (1.0 - smoothstep(k.z, k.z+k.w, dt))
	var j := maxf(dt - k.z, 0.0)
	var recoil := sin(j * 24.0) * exp(-10.0*j) * (1.0 - smoothstep(.18,.34,j))
	var pressure := smoothstep(0.0,k.z,dt) * (1.0 - smoothstep(k.z,k.z + k.w*.44,dt))
	return Vector4(reach,load_arm,recoil,pressure)

func _punches() -> void:
	var wind: Vector2 = Battle.TIMES[_motion]
	var gap: float = get_parent().spacing
	var elapsed := 0.0
	if _u < 1:
		elapsed = (_u-1.0) * (wind.x if _beat==1 else gap)
	elif _beat == _total:
		elapsed = (_u-1.0) * wind.y
	var weight: float = LOAD_WEIGHT[_motion]
	for i in range(maxi(1,_beat-6),mini(_total,_beat+2)+1):
		var dt := elapsed + (_beat - i) * gap
		var stroke: Vector4 = STROKES[_motion] if i == 1 else FOLLOW_UP.get(_motion,STROKES[_motion])
		if dt < -stroke.x or dt > stroke.z+.34: continue
		var c := _stroke(dt, stroke)
		var side := (i - 1) % 2
		if _motion == "bass":
			_pistons[0] = c
			_pistons[1] = c
		else:
			var arm: Vector4 = _pistons[side]
			_pistons[side] = Vector4(maxf(arm.x,c.x),maxf(arm.y,c.y),arm.z+c.z,maxf(arm.w,c.w))
		var thrust := c.x - .48*c.z
		_lean += weight * (22.0*c.y - 29.0*thrust)
		_compress += weight * (13.0*c.y - 4.5*c.x + 8*c.w + 6*c.z)
		_tilt += weight * (3.1*c.y - (4.0 if side==0 else 2.3)*thrust)
		_nod += weight * (6.3*c.y - 7.2*c.x + 4.0*c.z)

func sample(clock: float, motion: String, progress: float, hurt_age: float, _hard: bool) -> void:
	_clock = clock
	_motion = motion
	_u = clampf(progress,0.0,2.0)
	_hurt = smoothstep(0.0,0.024,hurt_age)*(1.0-smoothstep(0.054,0.217,hurt_age))
	_pistons.fill(Vector4.ZERO)
	var motor := clock * 3.4
	_lean = 2.5*sin(clock*2.2)
	_compress = 3.6*sin(motor) + 1.2*sin(motor*2.0-.4)
	_tilt = .7*sin(motor-.62)
	_nod = 2.5*sin(motor-1.17) + 2.1*sin(clock*1.7)
	if STROKES.has(motion):
		_punches()
	elif motion=="vent":
		var exhale := sin(PI*0.5*_u)
		_lean += 12.0*exhale
		_compress += 16.0*exhale
		_nod -= 6.0*exhale
	elif motion=="balloon":
		var pressure := sin(PI*0.5*_u)
		_lean += 6.5*pressure
		_compress += 8.0*pressure
		_nod += 5.0*pressure
	_lean += 19.0*_hurt
	_tilt += 4.5*_hurt
	_compress += 7.0*_hurt
	_nod += 5.0*sin(minf(hurt_age,.3)*31.4)*exp(-7*hurt_age)
	_tint = Color(1.0+0.20*_hurt,1.0-0.16*_hurt,1.0-0.23*_hurt,1.0)
	_gear = -1 if _masked else clampi(_val(2),0,2)
	_move_shell(Vector2(_lean,_compress), deg_to_rad(_tilt))
	var glance := sin(clock * 1.63 - .55)
	var tuck := 9.0 * _hurt + 3.0 * _nod / 5.0
	head_center = _shell * (HEAD_REST + Vector2(tuck, 2.8*glance + .67*_nod))
	_face_angle = deg_to_rad(_tilt + _nod)
	var blink := fposmod(clock + .73,4.81)
	_eyes = Eyes.BLINK if blink < .11 or (blink > .24 and blink < .32) else Eyes.OPEN
	if _hurt > .18 or (motion == "bass" and absf(_u-1.0) < .16):
		_eyes = Eyes.SQUEEZE
	# The rear fist occupies the high lane, the front fist clears the jaw.
	# On release only the front arm loses tension.
	for side in 2: _pose_arm(side)
	var arm := _arm[(_beat-1)%2]
	strike_origin = arm.fist + Vector2(-192.0 * arm.scale.x,0).rotated(arm.angle)
	queue_redraw()

func _pose_arm(side: int) -> void:
	var near := side == 1
	var piston: Vector4 = _pistons[side]
	var reach := piston.x
	var load := piston.y
	var whip := piston.z
	var pressure := piston.w
	var time := _clock * 3.4 + side * 2.1
	var guard: Vector2 = GUARD[side]
	guard += Vector2(3.2*sin(time),6.4*sin(time-.84))
	if not _masked and _val(0)>0 and _val(1)>=_val(0):
		var release := smoothstep(0.0,.23,get_parent().cue_age)
		if _motion == "crush": release *= 1.0-smoothstep(1.05,1.9,_u)
		guard += (Vector2(53,16) if near else Vector2(-3,-11)) * release
	guard += Vector2(56,-12)*load if near else Vector2(20,-27)*load
	var size: Vector2 = Vector2(1.0 + .055*reach - .11*pressure,1.0 - .035*reach + .115*pressure)*SCALE[side]
	var target := Vector2(-399.0 + 192.0 * size.x, -95 if near else -172)
	match _motion:
		"roll": target.y += -7.0 if near else 4.0
		"crush": target.y -= 14
		"bass": target.y += 11.0 if near else -11.0
		"jab": target += Vector2(57,12)
	var fist := (_shell * guard).lerp(target,reach)
	fist += Vector2(11,9)*whip*(1.0-reach)
	fist.y += (7.0 if near else -28.0) * 4.0 * reach * (1.0-reach)
	var angle := (8.0 if near else 21.0) + 3.6*sin(time+.25)
	angle += (-17.0 if near else 8.0)*load + 7.0*whip
	_pose_glove(side,fist,deg_to_rad(lerpf(angle,-3.0,reach)),size,reach)

func _draw() -> void:
	super()
	# Faint puffs start at the brass elbow. Only visible gears drive steam.
	var opacity := .096 * maxi(_gear,0)
	if _motion=="vent": opacity += .34*sin(PI*.5*_u)
	if _motion=="bass" and _u>1.0: opacity += .30*sin(PI*(_u-1.0))
	if opacity <= 0: return
	for j in 5:
		var t := fposmod(_clock*1.6+.2*j,1.0)
		var p := valve + Vector2(11+38*t+6*sin(t*4+j),-3-49*t*t)
		draw_circle(p,2.5+8*t,Color(.83,.94,1,opacity*(1.0-t)),true,-1,true)
