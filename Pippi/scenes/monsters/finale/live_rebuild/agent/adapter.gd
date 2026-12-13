extends Node2D
## The last beat and the live performance share the same cutouts and joint pins.
const Performer = preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/body_rig.gd")
const Microphone = preload("res://Pippi/scenes/monsters/finale/agent_j_defeat/art/microphone.png")
const Strike = preload("res://Pippi/scenes/monsters/strike_motion.gd")

var body := Performer.new()
var mic := Sprite2D.new()
var fingertip := Vector2.ZERO
var eye := Vector2.ZERO
var hip := Vector2.ZERO
var beat := 1
var total := 1
var opening := ""

func setup(_species: String) -> void:
	body.z_index = -17
	add_child(body)
	mic.texture = Microphone
	mic.centered = false
	mic.offset = Vector2(-108, -37)
	mic.scale = Vector2.ONE * .305
	mic.z_index = 13
	body.add_child(mic)

func set_battle_context(index: int, count: int, _intent: String, _data: PackedInt32Array, _masked: bool) -> void:
	beat = index
	total = count

func _ray(angle: float, length: float) -> Vector2:
	return Vector2.from_angle(deg_to_rad(angle)) * length

func _leg(front: bool, toe: Vector2, heel: float) -> void:
	var side := "front" if front else "rear"
	var shoe: Dictionary = body.cfg[side + "_shoe"]
	var sole: Vector2 = (body.v(shoe.tip) - body.v(shoe.pin)) * shoe.width_scale
	var ankle := toe - sole.rotated(deg_to_rad(heel))
	var thigh := hip + (Vector2(-17,-2) if front else Vector2(15,0))
	var knee: Vector2 = body.elbow(thigh, ankle, 69.0 if front else 72.0,
			91.0 if front else 98.0, 1.0 if front else -1.0)
	body.paint(side + "_thigh", side + "_thigh", thigh, knee)
	body.paint(side + "_shin", side + "_shin", knee, ankle)
	body.paint(side + "_shoe", side + "_shoe", ankle, toe)

func _feet(step: float, turn: float, pulse: float, lean: float) -> void:
	# The back foot steps in, takes the weight and stays down while the front
	# shoe crosses it. Only change a shoe's horizontal position during a step.
	var back := smoothstep(.03, .44, step) * (1.0 - smoothstep(2.0, 2.83, step))
	var cross_step := smoothstep(.44, 1.0, step) * (1.0 - smoothstep(1.20, 1.99, step))
	var tuck := sin(PI * back)
	var kick := sin(PI * cross_step)
	var rear := Vector2(150 - 87 * back, -5 - 21 * tuck)
	var front := Vector2(-118 + 161 * cross_step, -3.2 - 48 * kick)
	front += Vector2(42 * turn, -25 * sin(PI * turn))
	_leg(false, rear, 13 * tuck + 7 * lean + 4 * pulse)
	_leg(true, front, -17 * kick - 8 * turn - 4 * pulse)

func sample(clock: float, move: String, u: float, hurt_age: float, _hard: bool) -> void:
	if beat == 1:
		opening = move
	var dancing := opening == "dance"
	var spinning := opening == "spin"
	var finale := opening == "pose"
	var pointing := opening == "point"
	var p := u if total == 1 or (beat == 1 and u < 1.0) or (beat == total and u > 1.0) else 1.0
	var attack := 0.0 if move == "idle" else Strike.strike(p, .61, 1.95, .11, .95)
	var gather := 0.0 if move == "idle" else Strike.wind(p, .53, .65)
	var after := Strike.settle(p)
	var pulse := sin(clock * 4.72)
	var sway := sin(clock * 2.36 - .48)
	var breath := sin(clock * 3.08 - .31)
	var hit := smoothstep(0, .032, hurt_age) * (1.0 - smoothstep(.053, .25, hurt_age))
	var sting := sin(minf(hurt_age, .34) * 31.0) * exp(-hurt_age * 10)
	var turn := smoothstep(.16, .93, p) * (1.0 - smoothstep(1.03, 1.88, p)) if spinning else 0.0
	var step := 0.0
	if dancing:
		if beat == 1 and u < 1.0:
			step = u
		elif beat == total and u >= 1.0:
			step = u + 1.0
		else:
			step = 1.0 + (beat - 2 + minf(1, u)) / maxi(1, total - 1)
	var travel := smoothstep(.02, .6, step) * (1 - smoothstep(1.28, 2.39, step))
	var shift := sin((step - .38) * PI) * sin(PI * step / 3.0)
	# Light, alternating follow-ups ride a single cross-step. A chase starts
	# on the exact pose of the big downbeat, even with only one active target.
	var exchange := 0.0
	var accent := 0.0
	if total > 1:
		exchange = (1.0 if beat % 2 else -1.0)
		if beat > 1 and u < 1.0:
			exchange *= 2.0 * smoothstep(.05, .92, u) - 1.0
			accent = sin(PI * u)
		exchange *= attack
	var emphasis := 1.0 if finale else .4 if pointing else 0.0
	var recoil := 19 * hit + 7 * sting
	hip = Vector2(-6 + 6 * sway + 11 * gather - 14 * attack + 34 * travel + 11 * shift,
			-163 + 3.4 * pulse + 8 * gather + 6 * after + 8 * turn + 6 * travel - 4 * accent)
	hip += Vector2(.39 * recoil, 4 * hit)
	var tilt := deg_to_rad(-1.6 + 1.8 * sway + 8.5 * gather - (12 - 12 * emphasis) * attack
			+ 10 * turn + 5.5 * exchange + 7 * hit - 2 * after)
	var collar := hip + Vector2(2, -105 - 1.8 * breath - 5 * emphasis * attack + 3.8 * after).rotated(tilt)
	eye = collar + Vector2(-26 + 3.0 * turn, -31 + 1.6 * sin(clock * 3.08 - .95) + 3 * after).rotated(tilt)
	var nsho := collar + Vector2(-47 + 10 * turn, 1 - 6 * attack).rotated(tilt)
	var fsho := collar + Vector2(32 - 8 * turn, 6 + 4 * attack).rotated(tilt)
	_feet(step, turn, pulse, attack)
	body.paint("jacket", "jacket", hip + Vector2(3,-3), collar, 1 - .075 * turn)
	body.paint("neck", "neck", collar + Vector2(0,4), eye + Vector2(11,9), .94)
	var face: Dictionary = body.cfg.face_live
	var offset: Vector2 = (body.v(face.tip) - body.v(face.pin)) * face.width_scale
	var head_turn := tilt * .42 + deg_to_rad(2.3 * sin(clock * 2.36 - 1.0) - 5.2 * gather + 5 * after + 8 * sting)
	body.rigid("face", "face_live", eye - offset.rotated(head_turn), offset.angle() + head_turn)
	_free_hand(nsho, clock, p, gather, attack, exchange, accent, after, turn, hit)
	_mic_hand(fsho, clock, p, gather, attack, exchange, turn, hit)

func _free_hand(shoulder: Vector2, time: float, p: float, gather: float, drive: float,
		side: float, accent: float, settle: float, turn: float, hit: float) -> void:
	var pitch := 181.0 if opening == "point" else 203.0 if opening == "pose" else 172.0
	var upper := 121.0 + sin(time * 2.36 - .72) * 4.0
	var fore := 128.0 + sin(time * 2.36 - 1.18) * 5.0
	var finger := 138.0 + sin(time * 2.36 - 1.46) * 5.0
	var shoulder_drive := Strike.strike(p, .46, 1.72, .07, .78)
	var wrist_drive := Strike.strike(p, .71, 1.72, .12, .98)
	upper = lerpf(upper - 19 * gather, pitch - 5, shoulder_drive) + 12 * side - 17 * accent
	fore = lerpf(fore + 111 * gather, pitch + 4, drive) + 21 * side + 13 * accent
	finger = lerpf(finger + 96 * gather, pitch + 5, wrist_drive) + 24 * side + 7 * settle
	upper -= 16 * turn * drive + 12 * hit
	fore += (6 + 39 * drive) * turn + 16 * hit
	finger += (8 + 40 * drive) * turn + 20 * hit
	var elbow := shoulder + _ray(upper, 57.0)
	var wrist := elbow + _ray(fore, 58.0)
	body.paint("near_upper","near_upper",shoulder,elbow)
	body.paint("near_fore","near_fore",elbow,wrist)
	body.rigid("near_hand","near_point",wrist,deg_to_rad(finger),.97)
	body.spread_fingers(opening in ["spin","freeze"] and p>.42 and p<1.52)
	var art: Dictionary = body.cfg.near_point
	fingertip = wrist + _ray(finger, body.v(art.pin).distance_to(body.v(art.tip)) * art.width_scale * .97)

func _mic_hand(shoulder: Vector2, time: float, p: float, gather: float,
		drive: float, side: float, turn: float, hit: float) -> void:
	var sing := smoothstep(.1, .83, p) * (1.0 - smoothstep(1.18, 1.94, p))
	sing *= .9 if opening in ["dance","pose","spin"] else .33
	var upper := 35 + 5 * sin(time * 2.36) + 65 * sing - 14 * gather - 4 * side
	var fore := -74 + 4 * sin(time * 2.36 - .63) - 41 * sing + 8 * turn + 11 * hit
	var elbow := shoulder + _ray(upper,56.5)
	var wrist := elbow + _ray(fore,45.8)
	wrist += Vector2(-4, 10) * sing
	body.paint("far_upper","far_upper",shoulder,elbow)
	body.paint("far_fore","far_fore",elbow,wrist)
	body.sprites.far_fore.z_index = 9
	var fist := deg_to_rad(-102 - 16 * sing - 7 * drive + 6 * hit)
	body.rigid("far_hand","far_fist",wrist,fist,.98)
	mic.position = wrist + Vector2(-3.7,-15.8).rotated(fist + deg_to_rad(102))
	mic.rotation = fist - deg_to_rad(53 - 16 * sing)
