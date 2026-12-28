extends Node2D

# Local-space osu! playfield for ppy. The Developer's mirror ball uses
# the same cell as Disco Prince. Presentation never advances game RNG.
# Original beat/contact callbacks remain the ONLY clocks for actual impacts.
const ROSE := Color("#ff68ac")
const SKY := Color("#66e7ff")
const GOLD := Color("#ffcb57")
const LIME := Color("#98f9bc")
const LILAC := Color("#ae98ff")
const RED := Color("#ff6b80")
const PAPER := Color("#fffdfc")
const INK := Color("#151329")
const SUN := Color("#ffec67")
const PAL := [ROSE, SKY, GOLD, RED]
const FIELD := Vector2(-275,-229)
const AXIS := Vector2(-267,-224)
const ROOT := Vector2(0,-184)
const CAPS := ["strike","drive","drop","orbit","collapse","accelerate","cash_out"]
const DISCO_ATLAS := preload("res://Pippi/images/vfx/performance/lightpieces.png")
const MIRROR_CELL := Rect2(51,26,530,530)
const SPECTRUM := [Color("ff597e"),Color("ff985c"),SUN,Color("a8ef61"),SKY,Color("638eff"),LILAC]
const DISCO_RADIUS := 209.0

class Mark:
	var tag: String
	var start: float
	var span: float
	var a: Vector2
	var b: Vector2
	var color: Color
	var n: int
	var k: int
	var detail: String
	func _init(id: String,t: float,d: float,p: Vector2,q: Vector2,c: Color,i: int,j: int,s: String) -> void:
		tag = id
		start = t
		span = d
		a = p
		b = q
		color = c
		n = i
		k = j
		detail = s

var _clock := 0.0
var _age := 0.0
var _lead := 0.4
var _last := -1
var _total := 0
var _mode := ""
var _life := 0
var _live := false
var _hand := Vector2(-105,-246)
var _target := Vector2.ZERO
var _hit_time := -10.0
var _hit_step := 0.095
var _stop := -10.0
var _marks: Array[Mark] = []
var _wheel := 0.0
var _spinning := false
var _rewinding := false
var _rewind_at := -30.0
var _track_at := -30.0
var _step_at := -30.0
var _step_from := 0.0
var _fifth_from := 0.0
var _lit_paths: Array[PackedVector2Array] = []
var _track := Curve2D.new()
var _rail := PackedVector2Array()
var _read_at := -30.0
var _read_from := Vector2.ZERO
var _progress := 0
var _stolen: Array[Dictionary] = []
var _wheel_time := 0.0
var _angle := 0.0
var _circles := 0
var _light_spin := false
var _turn_target := -PI/2.0
var _bank := -1
var _tick := -10.0
var _blink := -10.0
var _last_send := -10.0
var _seq := 0
var _glow: GradientTexture2D
var _font: FontVariation
var _bold: FontVariation

func mount(_body: Sprite2D,_fingers: Node2D) -> void:
	_init_ink()

func focus_target(at: Vector2) -> void:
	_target = at

func _ready() -> void:
	_init_ink()

func _init_ink() -> void:
	if _glow != null:
		return
	var ramp := Gradient.new()
	ramp.offsets = PackedFloat32Array([0,.18,.43,.66,.88,1])
	ramp.colors = PackedColorArray([Color.WHITE, Color(1,1,1,.78), Color(1,1,1,.38), Color(1,1,1,.13), Color(1,1,1,.018), Color(1,1,1,0)])
	_glow = GradientTexture2D.new()
	_glow.width = 128
	_glow.height = 128
	_glow.gradient = ramp
	_glow.fill = GradientTexture2D.FILL_RADIAL
	_glow.fill_from = Vector2(.5,.5)
	_glow.fill_to = Vector2(1,.5)
	_font = FontVariation.new()
	_font.base_font = ThemeDB.fallback_font
	_font.variation_embolden = .46
	_bold = FontVariation.new()
	_bold.base_font = ThemeDB.fallback_font
	_bold.variation_embolden = .85
	_bold.variation_transform = Transform2D(Vector2.RIGHT, Vector2(-.14,1), Vector2.ZERO)

func _mark(tag: String, span: float, a: Vector2,b: Vector2,col: Color,n := 0,k := 0,detail := "",delay := 0.0) -> void:
	if _marks.size() >= 68:
		_marks.pop_front()
	_marks.append(Mark.new(tag,_clock+delay,span,a,b,col,n,k,detail))

func start(move: String, phase: int, lead: float) -> void:
	_life = clampi(phase,0,3)
	_mode = move
	_lead = maxf(.01,lead)
	_live = true
	_age = 0.0
	_last = -1
	_total = 0
	_seq = 0
	_hit_time = -20.0
	_hit_step = .095
	if move == "spin":
		_spinning = true
		_angle = -PI/2.0
		_turn_target = _angle
		_circles = 0
		_bank = -1
		_wheel_time = 0.0
	if move == "fall" or move == "rise" or move == "escape":
		_forget_gate()
		_rewinding = false
		_stolen.clear()
		_read_at = -30.0
		_guard_cast = -30.0
		_guard_hit = -30.0
		_spinning = false
		_marks.clear()
	if move == "rise":
		_circles = 0

func set_segments(segments: int) -> void:
	# The preparatory trail uses the real record length. Only beat() scores a hit.
	_total = maxi(0, segments)

func stop() -> void:
	if _live:
		_stop = _clock
	_live = false

func update(delta: float, hand: Vector2) -> void:
	_clock += delta
	_age += delta
	_hand = hand
	for i in range(_marks.size()-1,-1,-1):
		var m := _marks[i]
		if _clock >= m.start+m.span:
			_marks.remove_at(i)
	for i in range(_stolen.size()-1,-1,-1):
		if _clock >= float(_stolen[i].time)+(.70 if _stolen[i].spin else RETURN_END + .16):
			_stolen.remove_at(i)
	_wheel = move_toward(_wheel,1.0 if _spinning else 0.0,delta * (3.4 if _spinning else 2.55))
	if _spinning:
		_wheel_time += delta
		if _light_spin:
			_angle = lerpf(_angle,_turn_target,1.0-exp(-delta*19.0))
		else:
			_angle += delta * (5.35 + .64*_circles + (4.15 if _bank >= 0 else 0.0) + 5.2*_pulse(_tick,.25))
	queue_redraw()

func beat(move: String,index: int,total: int,hand: Vector2) -> void:
	_hand = hand
	if _last >= 0 and _clock > _hit_time+.004:
		_hit_step = clampf(lerpf(_hit_step,_clock-_hit_time,.75),.043,.25)
	_hit_time = _clock
	_last = index
	_total = total
	var col := _tone()
	if move in ["stream","replay"]:
		var at := _note(index)
		if move == "replay":
			col = SKY
		_mark("pop",.28,at,at,col,index,1 if index+1 == total else 0)
		if index+1 == total:
			_mark("judge",.49,at+Vector2(0,-33),at,col,0,0,"300")
	else:
		var p := _hitpoint()
		_mark("pop",.37,p,p,col,index,2,move)
		if move in ["collapse","drop","orbit"]:
			_mark("star",.5,p,p,col,10,2,move)
		if move in ["strike","drive"]:
			_mark("judge",.46,p+Vector2(0,-28),p,col,0,0,"300")

func contact(move: String, at: Vector2, _feet: Vector2) -> void:
	var multi := move in ["stream","replay"]
	var last := _last+1 >= _total
	var big := move in ["drop","orbit","collapse"]
	var point := at + (Vector2(27.0,5.0) if move=="collapse" else Vector2(13.0,-19.0))
	var src := _note(maxi(0,_last)) if multi else _hitpoint()
	var col := SKY if move == "replay" else _tone()
	if not multi or last:
		_mark("route", .48 if big else (.36 if not multi else .29),src,point,col,_last,2 if big else 1,move)
	elif _last%3 == 0:
		_mark("route",.18,src,point,col,_last,0,move)
	var entry := point + Vector2(sin(_last*2.52)*23.0,cos(_last*2.52)*21.0) if multi and not last else point
	_mark("hit",.44 if big else (.29 if last else .16),entry,entry,col,_last,2 if big else (1 if last else 0),move)

func impact_land() -> void:
	_mark("land",.48,Vector2(-26,-17),Vector2.ZERO,_tone())


# Fourth life. Pink = the native HP-loss gate; gold = a separate Block award.
# armor(v) is fed exclusively by WatchShell (DisplayAmount / Amount).
# Nonzero hit results, animation time, and block sparks cannot trip this gate.
const EDGE_ROSE := Color("#ff438c")
const PEARL_ROSE := Color("#ffa5c6")
const GATE_INK := Color("#29172e")
const GATE_ORIGIN := Vector2(3,-202)
const GATE_SCALE := Vector2(143,181)
const GATE_HOME := Vector2(-140,-202)
const MEDAL := Vector2(-299,-210)
const HONEY := Color("#ffbf46")
const IVORY := Color("#fff2be")
const BRASS := Color("#ab562e")
const SLATE := Color("#301f3a")
var _gate_left := -1.0
var _gate_from := 1.0
var _gate_born := -30.0
var _gate_change := -30.0
var _gate_latch := -30.0
var _gate_open := -30.0
var _gate_hit := -30.0
var _guard_cast := -30.0
var _guard_hit := -30.0

func _forget_gate() -> void:
	_gate_left = -1.0
	_gate_from = 1.0
	_gate_born = -30.0
	_gate_change = -30.0
	_gate_latch = -30.0
	_gate_open = -30.0
	_gate_hit = -30.0

func _gate_travel() -> float:
	var interval := .21 if _gate_left<=0.0 else .32
	var t := clampf((_clock-_gate_change)/interval,0,1)
	return lerpf(_gate_from,maxf(_gate_left,0.0),smoothstep(0.0,1.0,t))

func armor(remaining: float) -> void:
	if remaining < 0.0:
		_forget_gate()
		return
	var value := clampf(remaining,0,1)
	if value == _gate_left:
		return
	var prev := _gate_left
	_gate_from = _gate_travel()
	_gate_left = value
	_gate_change = _clock
	if prev<0.0:
		_gate_born = _clock
		_gate_from = value
	if value==0.0:
		_gate_latch = _clock
		_gate_open = -30.0
	elif prev==0.0:
		_gate_open = _clock
		_gate_latch = -30.0
	elif prev>value:
		_gate_hit = _clock

func _gate_path(angle: float,side: float,swell:=0.0) -> Vector2:
	return GATE_ORIGIN+Vector2(cos(angle),side*sin(angle))*(GATE_SCALE+Vector2.ONE*swell)

func _gate_length() -> float:
	# The gap means "HP still exposed". It can close only on an authoritative
	# zero. An animation never rounds a small positive allowance down to zero.
	var available := _gate_travel()
	var opening := .356+.60*available
	if _gate_left==0.0:
		opening *= 1.0-smoothstep(.0,.225,_clock-_gate_latch)
	elif _gate_open>=0.0:
		opening *= smoothstep(.0,.195,_clock-_gate_open)
	return (PI-opening)*_ease((_clock-_gate_born)/.50)

func _gate_line(side: float,first: float,last: float,pad: float) -> PackedVector2Array:
	var path := PackedVector2Array()
	var steps := maxi(4,ceili((last-first)*17.0))
	for j in range(steps+1):
		path.append(_gate_path(lerpf(first,last,j/float(steps)),side,pad))
	return path

func _seal_tint() -> Color:
	return EDGE_ROSE.lerp(PEARL_ROSE,.25+.30*sin(_clock*3.7)) if _gate_left==0.0 else ROSE

func _housing(canvas: Node2D,side: float,lo: float,hi: float,alpha: float) -> void:
	if hi-lo<=.018 or alpha<=.008:
		return
	var pts := _gate_line(side,lo,hi,0)
	var tint := _seal_tint()
	var locked := _gate_left==0.0
	var flare := _pulse(_gate_latch,.57)*.48 + _pulse(_gate_hit,.37)*.36
	var body := GATE_INK.lerp(Color("#8e2557"),.74 if locked else .27)
	canvas.draw_polyline(pts,_ink(INK,alpha*.90),26.0,true)
	canvas.draw_polyline(pts,_ink(PAPER,alpha*.98),21.0,true)
	canvas.draw_polyline(pts,_ink(body,alpha),16.0,true)
	canvas.draw_polyline(pts,_ink(tint,alpha*(.38+flare if locked else .18+flare)),9.0,true)
	var flank := _gate_line(side,lo,hi,13.5)
	canvas.draw_polyline(flank,_ink(tint,alpha*(.94 if locked else .64)),1.8,true)
	for j in range(1,12):
		var theta := PI*j/12.0
		if theta < lo or theta>hi-.11:
			continue
		var v := _gate_path(theta,side)
		canvas.draw_circle(v,4.6,_ink(INK,.93*alpha),true,-1.0,true)
		canvas.draw_circle(v,2.9,_ink(PAPER,alpha),true,-1.0,true)
	if locked:
		var p := fposmod((_clock-_gate_latch)*.59,1.0)*PI
		if p>=lo and p<hi:
			var centre := _gate_path(p,side)
			canvas.draw_texture_rect(_glow,Rect2(centre-Vector2.ONE*27,Vector2.ONE*54),false,_ink(PEARL_ROSE,alpha*.9))
			canvas.draw_circle(centre,4,_ink(PAPER,alpha),true,-1.0,true)

func draw_shell_back(rear: Node2D) -> void:
	if _gate_left<0 or _glow==null:
		return
	var old := _clock-_gate_born
	var a := smoothstep(0,.15,old)
	var end := _gate_length()
	var sealed := _gate_left==0.0
	var flash := _pulse(_gate_latch,.56)
	var color := _seal_tint()
	var size := Vector2(188,237)*(.82+.18*_ease(old/.5))
	rear.draw_texture_rect(_glow,Rect2(GATE_ORIGIN-size,size*2),false,_ink(GATE_INK,a*.65))
	if sealed or flash>.001:
		rear.draw_texture_rect(_glow,Rect2(GATE_ORIGIN-size,size*2),false,_ink(EDGE_ROSE,a*(.30+flash*.38)))
	for sign_y in [-1.0,1.0]:
		_housing(rear,sign_y,0.0,end,a)
		if end>.06:
			var far := _gate_line(sign_y,0,end,21.0)
			rear.draw_polyline(far,_ink(color,a*(.36 if not sealed else .72)),1.15,true)
		# Two approach contours grow over the character, never above the intent.
		if old<.60 and end>.02:
			var gap := (1-_ease(old/.6))*37.0
			var outside := _gate_line(sign_y,0,end,11.0+gap)
			rear.draw_polyline(outside,_ink(PAPER,a*(1-smoothstep(.21,.60,old))),2.0,true)
	var peg := _gate_path(0.0,1.0)
	rear.draw_circle(peg,22,_ink(INK,a),true,-1.0,true)
	rear.draw_circle(peg,18,_ink(color,a),true,-1.0,true)
	rear.draw_circle(peg,15,_ink(GATE_INK,a),true,-1.0,true)
	for k in [-1.0,1.0]:
		var v := peg+Vector2(0,9*k)
		rear.draw_line(v-Vector2(6,4*k),v,_ink(PAPER,a),3.0,true)
		rear.draw_line(v+Vector2(6,-4*k),v,_ink(PAPER,a),3.0,true)
	if end<PI*.58 and old<.65:
		for sign_y in [-1.0,1.0]:
			var pt := _gate_path(end,sign_y)
			rear.draw_circle(pt,14,_ink(PAPER,a),true,-1.0,true)
			rear.draw_circle(pt,11,_ink(color,a),true,-1.0,true)

func _heart(p: Vector2,r: float,col: Color,a: float) -> void:
	var pts := PackedVector2Array()
	for j in range(49):
		var theta := TAU*j/48.0
		var u := sin(theta)
		var x := u*u*u
		var y := -(13*cos(theta)-5*cos(theta*2)-2*cos(theta*3)-cos(theta*4))/16.0
		pts.append(p+Vector2(x,y)*r)
	draw_colored_polygon(pts,_ink(col,a))
	draw_polyline(pts,_ink(PAPER,a*.92),1.75,true)

func _infinity(p: Vector2,w: float,col: Color,a: float) -> void:
	var pts := PackedVector2Array()
	for j in range(57):
		var theta := TAU*j/56.0
		pts.append(p+Vector2(sin(theta)*w,sin(2.0*theta)*w*.46))
	draw_polyline(pts,_ink(INK,.76*a),8.0,true)
	draw_polyline(pts,_ink(col,a),4.8,true)

func _gate_badge(q: Vector2,a: float) -> void:
	var sealed := _gate_left==0.0
	var age := _clock-_gate_latch
	var thaw := _clock-_gate_open
	var bump := sin(clampf((age-.08)/.26,0.0,1.0)*PI)
	var s := 1.0+.14*bump+.07*_pulse(_gate_hit,.22)
	var color := _seal_tint()
	var shut := smoothstep(.0,.18,age) if sealed else (1.0-smoothstep(.0,.18,thaw))
	var r := 34.0*s
	var p := q
	_halo(p,80* s,color,a*(.44+.31*shut))
	_disc(p,r+4.5,INK,a*.97)
	_disc(p,r+1.1,GATE_INK,a)
	_ring(p,r,PAPER,3.1,a)
	_ring(p,r-4.5,color,2.3,a)
	if sealed or thaw<.23:
		# White shackle closes onto the same head that carried the HP heart.
		var lift := 16.0*(1.0-shut)
		var hub := p+Vector2(0,-18.5-lift)
		var ar := 15.0+3.5*shut
		_arc(hub,ar,PI,TAU,PAPER,5.6,a)
		_ln(hub-Vector2(ar,0),p+Vector2(-ar,-5),PAPER,5.6,a)
		_ln(hub+Vector2(ar,0),p+Vector2(ar,-5-lift),PAPER,5.6,a)
	if not sealed:
		_heart(p-Vector2(0,1),16.9*s,EDGE_ROSE,a)
		var x := p+Vector2(0,1)
		var trace := PackedVector2Array([x+Vector2(-19,0),x+Vector2(-7,0),x+Vector2(-3,-6),x+Vector2(2,6),x+Vector2(6,0),x+Vector2(19,0)])
		draw_polyline(trace,_ink(PAPER,a),2.0,true)
	else:
		_infinity(p+Vector2(0,2),20.0*s,PAPER,a)
		_ring(p,42.0+7*bump,color,2.1,a*(.71+.21*sin(_clock*4.0)))
		var gleam := p+Vector2.from_angle(_clock*2.1)*r
		_shine(gleam,8.0,color,.88*a)
		if age<.88:
			var f := clampf((age-.11)/.76,.0,1.0)
			if f>.0:
				_ring(p,44+51*_ease(f),PAPER,2.1,a*(1.0-f))
				_burst(p,f,color,10,108.0,a*(1.0-f))
	if thaw<.36 and not sealed:
		_ring(p,34+38*_ease(thaw/.36),PEARL_ROSE,2.3,a*(1.0-thaw/.36))
	if _clock-_gate_hit<.34:
		var dt := (_clock-_gate_hit)/.34
		_ring(p,39+22*dt,PAPER,2.0,a*(1.0-dt))

func _draw_gate() -> void:
	if _gate_left<0:
		return
	var old := _clock-_gate_born
	var a := smoothstep(.12,.36,old)
	if a<.005:
		return
	var end := _gate_length()
	var tint := _seal_tint()
	var latched := _gate_left==0.0
	var movement := maxf(_pulse(_gate_change,.42),1.0-smoothstep(.30,.61,old))
	# Only paint the front-left part of the rim over the actor. The entire
	# back arc is on the original rear layer; hair, hands and feet stay legible.
	for side in [-1.0,1.0]:
		_housing(self,side,PI*.61,end,a)
		if end<PI*.54:
			continue
		var alpha := a*smoothstep(.015,.284,PI-end)
		var pt := _gate_path(end,side)
		var tangent := Vector2(-sin(end)*GATE_SCALE.x,side*cos(end)*GATE_SCALE.y).angle()
		if alpha>.01:
			_halo(pt,45.0,tint,.55*alpha)
			_disc(pt,19.4,INK,alpha)
			_disc(pt,16.8,GATE_INK,alpha)
			_ring(pt,16.3,PAPER,2.9,alpha)
			_chevron(pt,PEARL_ROSE,alpha,tangent,12.0)
			if movement>.02:
				_ring(pt,21.5+9*movement,tint,2.0,alpha*movement)
				_shine(pt+Vector2.from_angle(tangent)*15,12.0,tint,alpha*movement)
			# Dashed followpoints only occupy the as-yet unclosed gap.
			for j in range(1,5):
				var theta := lerpf(end,PI,j/5.0)
				var pos := _gate_path(theta,side)
				if pos.distance_to(pt)>24 and pos.distance_to(GATE_HOME)>41:
					_disc(pos,2.5,PEARL_ROSE,.76*alpha)
		elif latched:
			for k in range(2):
				var theta := PI-.33-k*.11
				var v := _gate_path(theta,side)
				_chevron(v,PAPER,.86*a,(-side)*PI*.5,8.0)
	if old<.55:
		var v := 1.0-smoothstep(.19,.55,old)
		_ring(GATE_HOME,34.0+45.0*v,ROSE,2.2,a*v)
	_gate_badge(GATE_HOME,a)


func release(move: String) -> void:
	match move:
		"block":
			if _life==3:
				_guard_cast = _clock
			else:
				_mark("guard",.81,Vector2(-130,-202),ROOT,SKY)
		"clear","transfer":
			_mark("erase",.51,FIELD,ROOT,LIME if move=="clear" else ROSE,0,0,move)
		"spin_bonus":
			_mark("judge",.90,AXIS,AXIS,GOLD,0,2,"BONUS")
			_mark("star",.79,AXIS,AXIS,GOLD,15,3)
		"timing":
			_mark("pop",.42,Vector2(-276,-232),FIELD,SKY,0,1)
		"unban":
			_mark("stamp",.76,Vector2(-230,-207),ROOT,RED,0,0,"!unban")
		"rise":
			_mark("pop",.39,Vector2(-145,-219),ROOT,_tone(),0,1)
		"empty":
			_mark("stamp",.55,FIELD,ROOT,LILAC,0,0,"NO REPLAY")

func send(effect: String,target: Vector2,index: int,source: Vector2) -> void:
	if _clock-_last_send > .085:
		_seq = 0
	_last_send = _clock
	var n := _seq
	_seq += 1
	var p := target + Vector2(15,-8)
	match effect:
		"seal_preview":
			_mark("seal",.62,Vector2(-272,-335),ROOT,RED)
		"status","curse","curse_hand","curse_draw","curse_discard":
			var bad := effect.begins_with("curse")
			var hop := float(n%8)
			var offset := Vector2(-54+21*hop,73+sin(hop*.8)*12)
			if effect == "curse_hand":
				offset = Vector2(98,125)
			elif effect == "curse_draw":
				offset = Vector2(-120,81)
			elif effect == "curse_discard":
				offset = Vector2(175,81)
			_mark("card",.60,source,p+offset,LILAC if bad else SKY,n,1 if bad else 0,effect,hop*.038)
		"drain","energy":
			_mark("pull",.53,p,source,GOLD if effect=="drain" else SKY,index,0,effect)
		"penalty":
			_mark("tag",.54,Vector2(-255,-222),p+Vector2(0,58),RED,0,1,effect)
		"fracture":
			_mark("cut",.36,p+Vector2.from_angle(n*2.4)*68,p,RED,n,0,effect,.013*n)
		"chains","chain":
			_mark("links",.70,source,p,LILAC,n,0,effect)
		_:
			# Group simultaneous applications into one clean phrase instead of
			# drawing a wall of twenty duplicate trails in Whitecar.
			if n < 5:
				var a := -.9 + .58*n
				_mark("tag",.45,Vector2(-203,-251)+Vector2(5*n,18*n),p+Vector2(-82*cos(a),70*sin(a)),LILAC if n%2==0 else ROSE,n,0,effect,.035*n)
			elif n < 13:
				_mark("cut",.31,p+Vector2.from_angle(n*2.4)*70,p,ROSE,n,0,effect,.014*n)

func cue(which: String,count: int) -> void:
	match which:
		"deck_read","read":
			_rewinding = false
			_read_at = _clock
			_read_from = _hand
		"deck_rewind":
			if _rail.is_empty(): _make_track()
			_rewinding = true
			_track_at = _clock
			_rewind_at = -30.0
			_step_at = -30.0
			_step_from = count
			_progress = count
		"rewind_step":
			_step_from = _step_value()
			_step_at = _clock
			_progress = count
		"rewind":
			# The next run can have already begun during nested plays.
			_fifth_from = _step_value()/BEATS
			_rewind_at = _clock
			_step_at = -30.0
			_step_from = count
			_progress = count
		"spin_resume":
			_rewinding = false
			_light_spin = true
			_spinning = true
			_angle = -PI/2.0+deg_to_rad(float(count))
			_turn_target = _angle
			_circles = floori(count/360.0)
			_bank = -1
			_wheel_time = 0.0
		"spin_light":
			_light_spin = true
		"spin_step":
			_turn_target = -PI/2.0+deg_to_rad(float(count))
		"spin_tick":
			_circles = maxi(count,0)
			_tick = _clock
			_mark("pop",.34,_spindle()+Vector2(0,-1),_spindle(),GOLD,0,1)
		"spin_bank":
			_bank = count
			_tick = _clock
		"spin_end":
			_spinning = false
		"ban":
			_mark("stamp",.73,Vector2(-250,-212),ROOT,RED,0,1,"!ban")
		"perfect":
			_mark("judge",.55,Vector2(-180,-268),ROOT,SKY,0,1,"300")
		"strength","vigor","artifact":
			_mark("up",.71,Vector2(-75,-135),ROOT,GOLD if which=="artifact" else _tone(),0,0,which)
		"restore":
			_mark("restore",.65,AXIS,ROOT,LIME)
		"miss":
			_mark("miss",.46,FIELD,ROOT,RED)

func recoil(blocked: bool) -> void:
	if _clock-_blink < .07:
		return
	_blink = _clock
	if blocked and _life==3 and _guard_cast>=0 and _gate_left!=0.0:
		_guard_hit = _clock
		return
	_mark("cut" if blocked else "spark",.26,Vector2(-67,-198),ROOT,SKY if blocked else _tone(),1,0)

func _tone() -> Color:
	return PAL[_life]

func _pulse(t: float,d: float) -> float:
	return 1.0-smoothstep(0.0,d,_clock-t)

func _ease(t: float) -> float:
	return 1.0-pow(1.0-clampf(t,0.0,1.0),3.0)

func _ink(col: Color,a: float) -> Color:
	return Color(col,clampf(a,0.0,1.0))

func _halo(p: Vector2,r: float,col: Color,a: float) -> void:
	if a>.003 and r>0.0:
		draw_texture_rect(_glow,Rect2(p-Vector2.ONE*r,Vector2.ONE*2.0*r),false,_ink(col,a))

func _disc(p: Vector2,r: float,col: Color,a: float) -> void:
	if r>.1 and a>.002:
		draw_circle(p,r,_ink(col,a),true,-1.0,true)

func _arc(p: Vector2,r: float,lo: float,hi: float,col: Color,w: float,a: float) -> void:
	if a>.002 and r>.1 and w>0.0 and hi-lo>.001:
		draw_arc(p,r,lo,hi,maxi(8,ceili((hi-lo)*sqrt(r)*1.5)),_ink(col,a),w,true)

func _ring(p: Vector2,r: float,col: Color,w: float,a: float) -> void:
	_arc(p,r,0,TAU,col,w,a)

func _ln(p: Vector2,q: Vector2,c: Color,w: float,a: float) -> void:
	if a>.002 and w>.06:
		draw_line(p,q,_ink(c,a),w,true)

func _txt(s: String,p: Vector2,h: int,c: Color,a: float,fat:=false,border:=0) -> void:
	if a < .01:
		return
	var f := _bold if fat else _font
	var w := f.get_string_size(s,HORIZONTAL_ALIGNMENT_LEFT,-1,h).x
	var o := p+Vector2(-w*.5,(f.get_ascent(h)-f.get_descent(h))*.5)
	if border>0:
		draw_string_outline(f,o,s,HORIZONTAL_ALIGNMENT_LEFT,-1,h,border,_ink(INK,a*.90))
	draw_string(f,o,s,HORIZONTAL_ALIGNMENT_LEFT,-1,h,_ink(c,a))

func _bar(p: Vector2,q: Vector2,w: float,c: Color,a: float) -> void:
	_ln(p,q,c,w,a)
	_disc(p,w*.5,c,a)
	_disc(q,w*.5,c,a)

func _gem(p: Vector2,r: float,c: Color,a: float,spin:=0.0) -> void:
	if r < .1 or a < .005: return
	var pts := PackedVector2Array()
	for j in range(8):
		var v := Vector2.from_angle(j*PI*.25+spin)*r*(1.0 if j%2==0 else .265)
		pts.append(p+v*Vector2(.78,1))
	draw_colored_polygon(pts,_ink(c,a))

func _shine(p: Vector2,r: float,c: Color,a: float) -> void:
	_halo(p,2.1*r,c,.78*a)
	_gem(p,r,PAPER,a,.16)
	_gem(p,r*.63,PAPER,a*.72,.95)

func _disc_note(p: Vector2,r: float,num: int,c: Color,a: float,approach:=0.0) -> void:
	if a<.005:
		return
	if approach>.001:
		var radius := r*(1.0+1.46*approach)
		_ring(p,radius,INK,4.2,a*.52)
		_ring(p,radius,c,2.4,a)
	_halo(p,r*2.1,c,a*.29)
	_disc(p+Vector2(1.1,2.0),r+2.7,INK,a*.62)
	_disc(p,r+1.2,INK,.97*a)
	_disc(p,r-2.4,c.darkened(.45),a*.95)
	_halo(p+Vector2(0,-r*.22),r*1.2,c,a*.85)
	_ring(p,r-1.75,PAPER,3.8 if r>=24 else 2.85,a)
	_arc(p,r-5.0,3.71,5.20,PAPER,1.2,a*.38)
	if num>0:
		_txt(str(num),p+Vector2(0,-.35),maxi(14,roundi(r*(1.18 if num<10 else 1.0))),PAPER,a,false,2)

func _ball(p: Vector2,r: float,c: Color,a: float,rot: float) -> void:
	_disc(p,r*1.54,c,.20*a)
	_ring(p,r*1.55,PAPER,2.6,.8*a)
	_halo(p,r*2.1,c,.58*a)
	_disc(p,r,INK,a*.93)
	_ring(p,r-1.4,PAPER,3.3,a)
	_disc(p,r*.78,c,.85*a)
	for i in range(3):
		_arc(p,r*.63,rot+i*TAU/3,rot+i*TAU/3+1.48,PAPER,2.5,a*.93)

func _cursor(p: Vector2,a: float,sz:=1.0,c:=SUN) -> void:
	_halo(p,35*sz,c,a*.87)
	_disc(p,11.6*sz,INK,a*.88)
	_disc(p,10.4*sz,c,a)
	_disc(p,6.6*sz,PAPER,a)
	_disc(p,3.3*sz,c,a*.78)

func _tail(path: PackedVector2Array,c: Color,a: float,sz:=1.0) -> void:
	var n := path.size()
	if n < 2 or a<.01:
		return
	for i in range(1,n):
		var f := float(i)/(n-1)
		var p := path[i-1]
		var q := path[i]
		var b := f*f*(3-2*f)
		_ln(p,q,c,sz*(5.0+14.0*f),a*b*.19)
		_ln(p,q,c,sz*(1.0+11.0*f),a*b*.71)
		_ln(p,q,PAPER,sz*(.7+4.0*f),a*b*.9)
		_disc(q,sz*5.45*f,c,a*b*.57)

func _chevron(p: Vector2,c: Color,a: float,rot: float,r: float) -> void:
	var v := Vector2.from_angle(rot)*r
	_bar(p-v*.48-v.orthogonal()*.68,p+v*.36,r*.35,c,a)
	_bar(p-v*.48+v.orthogonal()*.68,p+v*.36,r*.35,c,a)

func _guide(p: Vector2,q: Vector2,c: Color,a: float,t: float) -> void:
	var delta := q-p
	var d := delta.length()
	if d<77.0:
		return
	var number := maxi(1,floori((d-48.0)/28.0))
	for j in range(number):
		var frac := (j+fposmod(t*3.4,1.0))/number
		var u := lerpf(32.0/d,1.0-32.0/d,frac)
		var center := p+delta*u
		var f := sin(frac*PI)
		_ln(center,center+delta.normalized()*8,c,3.5,a*f)
		_disc(center+delta.normalized()*8,1.8,c,a*f)

# The characteristic two bends are a fresh pattern. Time remaps do not
# scramble the visible note order, even with interruptible multi-hits.
func _note(i: int) -> Vector2:
	var k := maxi(0,i)
	var x := float(k)
	var width := clampf(-_target.x-234.0,366.0,808.0) if _target.x < 0.0 else 712.0
	if _mode == "replay":
		var every: Array[Vector2] = [Vector2(-202,-210),Vector2(-409,-224),Vector2(-558,-173),Vector2(-632,-282),Vector2(-781,-193),Vector2(-650,-155)]
		return _fit_note(every[k%every.size()],width)
	if _life==3:
		var jumps: Array[Vector2] = [Vector2(-184,-225),Vector2(-291,-282),Vector2(-374,-321),Vector2(-453,-308),Vector2(-519,-256),Vector2(-570,-171),Vector2(-714,-333),Vector2(-840,-168),Vector2(-622,-194),Vector2(-486,-316),Vector2(-349,-141),Vector2(-549,-217)]
		return _fit_note(jumps[k%jumps.size()],width)
	var span := 11.0 if _life==1 else 9.0
	var t := x/span
	var s := (1.0-absf(fposmod(t,2.0)-1.0))
	var y := sin(t*TAU+.28)*91.0+sin(t*TAU*1.5+1.0)*12.0
	if _life==1:
		y = -85.0*sin(t*TAU*1.35+.87)
	return Vector2(-211-width*s,-231+y)

func _fit_note(p: Vector2, width: float) -> Vector2:
	# Pack jumps into the available combat lane on a tight camera or in a party.
	return Vector2(-170.0 + (p.x + 170.0) * minf(1.0,width / 670.0),p.y)

func _hitpoint() -> Vector2:
	match _mode:
		"drive": return Vector2(-430,-176)
		"drop": return Vector2(-569,-313)
		"collapse": return Vector2(-676,-267)
		"orbit": return Vector2(-453,-157)
		"accelerate","cash_out": return AXIS+Vector2(-117,-17)
		_: return Vector2(-252,-240)

func _trace_path(p: Vector2,q: Vector2,t: float,curve: float) -> Vector2:
	return p.lerp(q,t)+Vector2(0,sin(t*PI)*curve)

func _fly(p: Vector2,q: Vector2,t: float,bend: float,col: Color,opacity: float,size: float,len:=.48) -> void:
	var points := PackedVector2Array()
	for j in range(15):
		var u := clampf(t-(1.0-j/14.0)*len,0.0,1.0)
		points.append(_trace_path(p,q,u,bend))
	_tail(points,col,opacity,size)
	_cursor(points[14],opacity,size,col)

func _snap_curve(p: Vector2,q: Vector2,t: float,bow: float) -> Vector2:
	# Two cubic segments sharing a tangent; endpoints are the physical hit sites.
	var d := q-p
	return p.bezier_interpolate(p+d*.28+Vector2(0,-bow),p+d*.72+Vector2(0,bow),q,t)

func _ribbon(path: PackedVector2Array,r: float,c: Color,a: float) -> void:
	if path.size()<2 or path[0].distance_to(path[-1])<.5:
		return
	for layer in range(5):
		var radius: float = r+[3.1,1.0,-2.1,-4.3,-6.4][layer]
		var tone: Color = [INK,PAPER,INK,c.darkened(.68),c.darkened(.54)][layer]
		var alpha: float = [.63,.96,.98,.96,.86][layer]
		draw_polyline(path,_ink(tone,a*alpha),radius*2.0,true)
		for k in [0,path.size()-1]:
			_disc(path[k],radius,tone,a*alpha)
	draw_polyline(path,_ink(c,.13*a),r*.93,true)

func _slider(p: Vector2,q: Vector2,t: float,a: float,c: Color,bow: float,r:=27.0,rev:=true,editor:=false) -> void:
	var snake := _ease(t/.35)
	var pts := PackedVector2Array()
	for j in range(37):
		pts.append(_snap_curve(p,q,j/36.0*snake,bow))
	_ribbon(pts,r,c,a)
	for j in range(1,4):
		var b := _snap_curve(p,q,j*.25,bow)
		if snake>j*.25:
			_disc(b,5.1,INK,a*.73)
			_disc(b,3.3,PAPER,a*.95)
	var head := pts[0]
	var tail := pts[-1]
	_ring(tail,r-2.5,c,2.2,a)
	if rev and snake>.97:
		var turn := (pts[-4]-tail).angle()
		_chevron(tail,PAPER,a,turn,r*.86)
	var hit := smoothstep(.20,.30,t)
	if hit<1.0 or editor:
		_disc_note(head,r,1,c,a*(1.0 if editor else 1.0-hit),.78*(1.0-hit))
	if editor:
		return
	var walk := clampf((t-.25)/.70,0.0,1.0)
	var traces := PackedVector2Array()
	for j in range(15):
		var step := clampf(walk-(1-j/14.0)*.28,0.0,1.0)
		var f := (1.0-absf(2.0*step-1.0)) if rev else step
		traces.append(_snap_curve(p,q,f,bow))
	_tail(traces,SUN,a*.85,.84)
	var ball := traces[-1]
	_ball(ball,r*.94,c,a*hit,walk*TAU*1.6)
	_cursor(ball,a,.87)

func _grid(left: float,right: float,y: float,t: float,alpha: float,c: Color) -> void:
	var p := Vector2(left,y)
	var q := Vector2(right,y)
	_bar(p,q,35,INK,alpha*.84)
	_ln(p,q,PAPER,1.0,alpha*.27)
	for j in range(25):
		var x := lerpf(left+3,right-3,j/24.0)
		var major := j%4==0
		var upper := 14.0 if major else (8.0 if j%2==0 else 5.0)
		var col := PAPER if major else (RED if j%2==0 else SKY)
		_ln(Vector2(x,y-upper),Vector2(x,y+upper*.42),col,2.3 if major else 1.6,(.93 if major else .83)*alpha)
	var cur := Vector2(lerpf(left+4,right-4,t),y)
	_halo(cur,33,c,alpha*.45)
	_ln(cur-Vector2(0,21),cur+Vector2(0,21),PAPER,2.8,alpha)
	draw_colored_polygon(PackedVector2Array([cur+Vector2(-7,-24),cur+Vector2(7,-24),cur+Vector2(0,-16)]),_ink(c,alpha))

func _editor(t: float,a: float) -> void:
	var snap := smoothstep(.18,.74,t)
	var p := Vector2(-173,-248)
	var q := Vector2(-508,-254)
	var d := q-p
	var bow := lerpf(35.0,109.0,snap)
	var c := ROSE
	var pin1 := p+d*.28+Vector2(0,-bow)
	var pin2 := p+d*.72+Vector2(0,bow)
	_grid(-503,-180,-96,.018+snap*.64,a,c)
	_slider(p,q,.17+.24*t,a,c,bow,24,true,true)
	var hull := PackedVector2Array([p.move_toward(pin1,22),pin1,pin2,q.move_toward(pin2,22)])
	draw_polyline(hull,_ink(INK,.72*a),4.0,true)
	draw_polyline(hull,_ink(PAPER,.82*a),1.65,true)
	for pin in [pin1,pin2]:
		_disc(pin,8.0,INK,a)
		_disc(pin,6.7,PAPER,a)
		_disc(pin,4.5,RED,a)
	_ring(pin1,15.5+4.0*(1.0-snap),SUN,2.0,a)
	_fly(_hand,pin1,_ease(t/.32),16,SUN,a,.86,.24)
	if snap>.88:
		_shine(pin1,21.0,c,(1.0-smoothstep(.8,1.0,t))*a)
	for i in range(3):
		var pos := Vector2(-449+53*i,-96)
		var x := pos+Vector2((1.0-snap)*14.0,-19.0*(1.0-snap))
		_disc_note(x,11,0,c,a*.89)

func _stream(a: float,t: float) -> void:
	var replay := _mode=="replay"
	var c := SKY if replay else _tone()
	var base := _last+1
	var count := (0 if replay else 3) if _total<=0 else mini(4,maxi(0,_total-base))
	var d := clampf((_clock-_hit_time)/maxf(_hit_step,.009),0,1) if _last>=0 else t
	var r := 28.0 if replay else (25.5 if _life==1 else 28.0)
	var to := _note(base)
	var now := _note(maxi(0,_last))
	if _last<0:
		now = _hand
	if replay:
		var begin := Vector2(-524,-102)
		var end := Vector2(-185,-102)
		var progress := (float(base)+d)/maxf(1.0,float(_total)+1.0) if _last>=0 else 0.0
		var head := begin.lerp(end,clampf(progress,0,1))
		_bar(begin-Vector2(128,0),end+Vector2(8,0),35.0,INK,a*.90)
		_txt("REPLAY",begin-Vector2(65,0),21,SKY,a,true)
		_bar(begin,end,5.0,PAPER,a*.28)
		_bar(begin,head,5.0,c,a)
		_disc(head,6.5,PAPER,a)
		_disc(head,3.5,SKY,a)
		for j in range(1,mini(10,_total)):
			var tick := begin.lerp(end,float(j)/_total)
			_ln(tick-Vector2(0,4),tick+Vector2(0,4),PAPER,1.0,a*.73)
	if count<1:
		return
	if replay or _life==3:
		for j in range(maxi(0,count-1)):
			_guide(_note(base+j),_note(base+j+1),PAPER,a*.89,_clock)
	for j in range(count-1,-1,-1):
		var opacity := a*(1.0-.115*j)*smoothstep(.02,.40,_age/_lead-.055*j)
		var p := _note(base+j)
		var ap := maxf(0.0,1.0-d+.4*j) if j<2 else 0.0
		if j>0:
			ap *= .64
		_disc_note(p,r,base+j+1,c,opacity,ap)
	var eased := smoothstep(0.0,1.0,d)
	if _last<0:
		eased = smoothstep(.25,.95,t)
	_fly(now,to,eased,(-18.0 if base%2==0 else 16.0) if replay else 0.0,SKY if replay else SUN,a,.98,.67)
	if replay and _last>=0:
		_ring(now,32.0+19.0*eased,c,2.0,a*(1.0-eased)*.64)

func _single(t: float,a: float) -> void:
	var c := _tone()
	var v := _hitpoint()
	if _mode=="drive":
		_slider(Vector2(-159,-283),v,t,a,c,163.0,28.0,false)
		return
	if _mode in ["cash_out","accelerate","orbit"]:
		if _mode=="orbit":
			var path := PackedVector2Array()
			for i in range(21):
				var f := clampf(t-(1-i/20.0)*.44,0.0,1.0)
				var spin := -PI*.5+TAU*f*1.38
				var orbit := AXIS+Vector2.from_angle(spin)*Vector2(151,116)
				path.append(orbit.lerp(v,smoothstep(.73,1.0,f)))
			_tail(path,GOLD,a,1.32)
			_cursor(path[-1],a,1.17)
		elif _wheel<.1:
			_fly(_hand,v,smoothstep(.04,.95,t),-43.0,SUN,a,1.16,.65)
		return
	var heavy := _mode in ["drop","collapse"]
	var size := 43.0 if heavy else 32.0
	if heavy:
		_guide(_hand,v,PAPER,a*.88,_clock)
		_halo(v,138,c,a*t*.45)
		if _mode=="collapse":
			_halo(v,126,Color("#111934"),a*.93)
			_ring(v,size+4.6,Color("#19243f"),8.0,a*.9)
			_ring(v,size+6.4,Color("#d5faff"),1.9,a*.92)
		var icon := v+Vector2(0,-74)
		_ln(v+Vector2(-56,66),v+Vector2(56,66),INK,7,a*.83)
		_ln(v+Vector2(-56,66),v+Vector2(56,66),SKY,3,a*.89)
		_ln(v+Vector2(-23,66),v+Vector2(23,66),LIME,3,a*.97)
		_ln(v+Vector2(-8,66),v+Vector2(8,66),GOLD,3,a*.97)
		var needle := v+Vector2((1.0-smoothstep(.0,.96,t))*(-55),66)
		_ln(needle-Vector2(0,7),needle+Vector2(0,6),PAPER,3.0,a)
		if _mode=="collapse":
			_txt("#1",icon,30,GOLD,a,true,5)
	_disc_note(v,size,1,c,a,1.0-smoothstep(.08,1.0,t))
	_fly(_hand,v,smoothstep(.12,.91,t),-61.0 if heavy else 17.0,SUN,a,1.15 if heavy else 1.0,.62)
	if t>.81:
		_ring(v,size*.75,c,2.0,a*(t-.81)*2.8)

func _spindle() -> Vector2:
	return AXIS-Vector2(42,0) if _light_spin else AXIS

func _wheel_field(a: float) -> void:
	var p := _spindle()
	var shine := _pulse(_tick,.41)
	var size := maxf(.42,_ease(_wheel))*(.86+.14*smoothstep(0.0,.44,_wheel_time))+.035*shine
	var r := 119.0*size
	var col := GOLD if _bank>=0 else SKY
	_halo(p,225.0*size,col,a*(.23+shine*.24))
	_disc(p,r+5.5,INK,.86*a)
	_ring(p,r+3.0,PAPER,2.8,a*.97)
	_ring(p,r-11.0,col,1.3,a*.68)
	for j in range(48):
		var dir := Vector2.from_angle(j*TAU/48+_angle*.18)
		_ln(p+dir*(r-12),p+dir*(r-(22 if j%4==0 else 16)),PAPER,2.2 if j%4==0 else 1.3,a*.48)
	if _light_spin:
		var start := -PI/2.0
		var sweep := fposmod(_angle-start,TAU)
		if sweep > TAU-.005: sweep = 0.0
		_ring(p,r-5.0,col,8.0,.17*a)
		if sweep > .005:
			_arc(p,r-5.0,start,start+sweep,col,8.0,.95*a)
			_arc(p,r-5.0,start,start+sweep,PAPER,2.0,.8*a)
		_disc(p+Vector2.UP*(r-5),5.0,PAPER,a)
		_shine(p+Vector2.from_angle(_angle)*(r-5),9.0,GOLD,a)
	else:
		var segments := 4
		var step := TAU/segments
		for j in range(segments):
			var theta := -PI/2.0+step*j
			var c := SKY if j<2 else (GOLD if j==2 else ROSE)
			var filled := j<_circles
			var bright: float = .96 if filled else .19
			var gap := .065 if j%2==0 else .027
			var gap_out := .065 if j%2==1 else .027
			_arc(p,r-5,theta+gap,theta+step-gap_out,c,9.0,a*bright)
			if filled:
				_arc(p,r-5,theta+gap,theta+step-gap_out,PAPER,2.0,a*.76)
			var mid := p+Vector2.from_angle(theta+step*.5)*(r-5)
			_disc(mid,5.5,PAPER,a*(.96 if filled else .28))
	for j in range(3):
		var phi := _angle+j*TAU/3
		_arc(p,r*.60,phi,phi+1.46,col,8.0,.42*a)
		_arc(p,r*.57,phi+.09,phi+1.29,PAPER,2.0,.75*a)
		var tooth := p+Vector2.from_angle(phi+1.45)*r*.6
		_chevron(tooth,PAPER,.86*a,phi+1.45+PI/2,11)
	var track := PackedVector2Array()
	for i in range(23):
		var phi := _angle-(1-i/22.0)*2.74
		track.append(p+Vector2.from_angle(phi)*r*.763)
	_tail(track,SUN,a,1.09)
	_cursor(track[-1],a,1.1)
	_disc(p,r*.39,INK,a*.83)
	_ring(p,r*.405,col,1.5,a*.8)
	_txt(str(_circles),p-Vector2(0,8),45,PAPER,a,true,3)
	_txt("SPIN",p+Vector2(0,24),17,col,a,true)
	if shine>.01:
		_ring(p,r*(1.0+.30*(1.0-shine)),col,2.5,shine*a)
	if _light_spin: return
	for slot in range(2):
		var marker := p+Vector2.from_angle((slot+2.5)*PI*.5-PI/2.0)*(r-5)
		_disc(marker,12,INK,a)
		_txt("+" if slot==0 else "!",marker,17,GOLD if slot==0 else ROSE,a,true)
		if _circles>=slot+3:
			_ln(marker-Vector2(9,-9),marker+Vector2(9,-9),PAPER,2.3,a)

func _ladder(a: float,t: float) -> void:
	var no := _mode=="unban"
	var c := GOLD if no else _tone()
	var origin := Vector2(-291,-224)
	var reveal := _ease(t/.64)
	for j in [2,1,0]:
		var first: bool = j==0
		var p: Vector2 = origin+Vector2((1.0-reveal)*(36+j*25),j*41.0)
		var w: float = 140.0-float(j)*16
		var f: float = a*(1.0-j*.18)
		_bar(p-Vector2(w,0),p+Vector2(w,0),36.0,INK,f*.91)
		_bar(p-Vector2(w,0),p-Vector2(w-34,0),34.0,c if first else LILAC,f*(.85 if first else .40))
		_txt("#"+str(j+1),p-Vector2(w-16,0),21,INK if first else PAPER,f,true)
		var left := p+Vector2(-w+72,0)
		_disc(left,10.0,c if first else SKY,f*.82)
		_ring(left,10.5,PAPER,1.6,f)
		_bar(left+Vector2(23,0),p+Vector2(w-18,0),6.0,PAPER,f*.16)
		_bar(left+Vector2(23,0),left.lerp(p+Vector2(w,0),(.89-j*.20)*reveal)+Vector2(20.0*(1.0-reveal),0),5.5,c if first else SKY,f*.90)
		if first:
			var hi := p+Vector2(w-9,0)
			_gem(hi,10.0,c,f)
			if no:
				_fly(_hand,hi,smoothstep(.12,.76,t),-53.0,SUN,f,.95)
				_ring(hi,12.0+28.0*(1.0-t),c,2.4,f)

func _erase_phrase(t: float,a: float) -> void:
	var pts := PackedVector2Array([Vector2(-145,-182),Vector2(-220,-249),Vector2(-301,-278),Vector2(-378,-249),Vector2(-445,-176)])
	var start_x := lerpf(-114,-498,smoothstep(.0,.83,t))
	var cursor := Vector2(start_x,lerpf(-225,-197,t))
	var r := Rect2(Vector2(start_x,-313),Vector2(-104-start_x,179))
	draw_rect(r,_ink(SKY,.10*a))
	draw_rect(r,_ink(SKY,.87*a),false,1.7,true)
	for j in range(pts.size()):
		var p := pts[j]
		var selected := p.x>start_x
		_disc_note(p,22.0,j+1,LILAC if not selected else SKY,a)
		if selected:
			_ring(p,26,SKY,2,a*.89)
			_ring(p,30,PAPER,1,a*.47)
	_cursor(cursor,a,.90)
	if _mode=="transfer":
		_chevron(cursor+Vector2(-33,0),PAPER,a,PI,14)

func _timing(t: float,a: float) -> void:
	var p := Vector2(-276,-232)
	if _mode=="drain_energy":
		_grid(-418,-130,-189,1-t,a,SKY)
		_fly(Vector2(-422,-208),_hand,t,-31.0,SKY,a,.9)
		return
	_grid(-442,-131,-136,t,a,SKY)
	var v := Vector2(87,28)
	for j in range(3):
		var pt := p+v*(j-1)
		var focus := j==1
		_disc_note(pt,28.0 if focus else 22.0,j+1,SKY if focus else LILAC,a*(1.0 if focus else .6),1.0-t if focus else 0.0)
	_fly(_hand,p,smoothstep(.03,.91,t),-59.0,SUN,a,.90)

func _poise(t: float,a: float) -> void:
	var p := Vector2(-178,-245)
	match _mode:
		"block":
			if _life==3:
				if _guard_cast<_clock-_age:
					_rank_telegraph(t,a)
				return
			var q := Vector2(-134,-76)
			_slider(Vector2(-155,-322),q,t,a,SKY,65.0,25.0,false)
		"boost":
			_grid(-462,-150,-188,t,a,GOLD)
			var head := Vector2(lerpf(-457,-157,t),-203)
			for i in range(18):
				var x := -453.0+17.0*i
				var h := 12+23*absf(sin(i*1.02+_clock*7.1))+24*exp(-absf(head.x-x)*.023)
				_bar(Vector2(x,-210),Vector2(x,-210-h),7.0,GOLD if x<head.x else ROSE,.75*a)
			_cursor(head,a,.90)
		"cards":
			for j in range(3):
				var q := Vector2(-276+58*j,-233+14*absf(j-1))
				_card(q,SKY,a*.93,(j-1)*.16,false,.84)
			_fly(_hand,Vector2(-279,-232),t,-22.0,SUN,a,.92)
		"empty":
			_bar(Vector2(-408,-186),Vector2(-144,-186),6,INK,a*.86)
			_bar(Vector2(-405,-186),Vector2(-147,-186),2,SKY,a*.5)
			_disc(Vector2(-404,-186),6,PAPER,a)
			_chevron(p+Vector2(-106,35),PAPER,a,PI,15)
			_chevron(p+Vector2(-88,35),PAPER,a,PI,15)
		"rise":
			var f := smoothstep(.13,.86,t)
			p = Vector2(-145,-72).lerp(Vector2(-145,-219),f)
			_ring(p,35+18*(1-f),_tone(),2.5,a)
			_disc_note(p,29,1,_tone(),a)
			_fly(Vector2(-135,-24),p,f,-28.0,SUN,a*.83,.93)
		"fall","escape":
			var f := smoothstep(.02,.67,t) if _mode=="fall" else 1.0-smoothstep(.51,.75,t)
			var v := Vector2(-188,-188).lerp(Vector2(-208,-62),f)
			var color := _tone()
			_ring(v,30,color,3.0,a*.74)
			_arc(v,30,.22+f,5.7+f,PAPER,3.4,a)
			_disc(v,25,INK,a*.77)
			_txt("1",v,32,PAPER,a*.82)
			_cursor(v+Vector2(23,19)*(1.0-f),a,.83)

func _card(p: Vector2,c: Color,a: float,rot: float,bad: bool,sc: float) -> void:
	draw_set_transform(p,rot,Vector2.ONE*sc)
	var corners := PackedVector2Array([Vector2(-24,-29),Vector2(-17,-36),Vector2(18,-36),Vector2(24,-30),Vector2(24,29),Vector2(18,36),Vector2(-18,36),Vector2(-24,30),Vector2(-24,-29)])
	draw_colored_polygon(corners,_ink(INK,.92*a))
	draw_polyline(corners,_ink(c,a),2.6,true)
	_ln(Vector2(-15,21),Vector2(15,21),c,2.8,a*.74)
	_ln(Vector2(-12,27),Vector2(8,27),PAPER,1.7,a*.63)
	_disc_note(Vector2(0,-5),15.0,0,c,a)
	if bad:
		_xmark(Vector2(0,-5),7.3,PAPER,a)
	else:
		_gem(Vector2(0,-5),10.5,PAPER,a)
	draw_set_transform(Vector2.ZERO)

func _xmark(p: Vector2,r: float,c: Color,a: float) -> void:
	var d := Vector2(r,r)
	_bar(p-d,p+d,4.0,c,a)
	_bar(p-d.orthogonal(),p+d.orthogonal(),4.0,c,a)

func _burst(p: Vector2,t: float,c: Color,n: int,amount: float,fade: float) -> void:
	for j in range(n):
		var seed := j*2.39996+.13
		var v := Vector2.from_angle(seed)
		var dist := amount*(.68+.29*sin(j*1.78+2.7))
		var pt := p+v*dist*(.25+.75*_ease(t))+Vector2(0,t*t*14.0)
		var color := PAPER if j%3==0 else c
		if j%3==0:
			_gem(pt,(6.0+amount*.035)*(1.0-t*.75),color,fade,.06+t*.47)
		elif j%3==1:
			_ln(pt,pt-v*(4.0+amount*.15)*(1.0-t),color,2.6,fade)
		else:
			_disc(pt,3.6*(1.0-t*.65),color,.90*fade)
			_halo(pt,12.0,color,.64*fade)

func _impact(m: Mark,t: float,a: float) -> void:
	var p := m.a
	var c := m.color
	var u := _ease(t)
	var r := 33.0+m.k*18.0
	var alpha := a*(1.0-t*.17)
	match m.tag:
		"hit":
			if m.detail=="collapse":
				_halo(p,r*2.28,Color("#132039"),alpha*.78)
				_ring(p,r*(.6+.84*u),Color("#19243f"),11.5,alpha*.85)
				_ring(p,r*(.6+.84*u)+4.3,Color("#e4faff"),2.3,alpha*.96)
			_halo(p,r*1.91,c,alpha*(.54 if m.detail=="collapse" else .82))
			_ring(p,r*(.6+.84*u),INK,4.5,alpha*.28)
			_ring(p,r*(.6+.84*u),c,3.2,alpha)
			_ring(p,r*(.28+.88*u),PAPER,2.3,alpha*.84)
			_burst(p,t,c,6+m.k*4,64.0+31*m.k,alpha)
			_shine(p,r*(1.0-t)*.65,c,alpha)
			if m.k>1:
				_arc(p,84.0+36*u,2.0+t,3.81+t,c,5.0,alpha*.9)
				_arc(p,84.0+36*u,-.56+t,.67+t,PAPER,4.0,alpha*.93)
		"pop":
			var rad := (26.0+5*m.k)*(1.0+.71*u)
			if m.detail=="collapse":
				_halo(p,rad*2.27,Color("#19243f"),alpha*.92)
				_ring(p,rad+1.0,Color("#19243f"),10.0,alpha*.9)
				_ring(p,rad+4.3,Color("#d4f4ff"),1.8,alpha*.90)
			_halo(p,rad*1.9,c,alpha*(.32 if m.detail=="collapse" else .67))
			_disc(p,rad,c,alpha*.24)
			_ring(p,rad,PAPER,3.0,alpha)
			_ring(p,rad+6.0,c,2.1,alpha*.88)
			_burst(p,t,c,3+m.k*3,61.0+21*m.k,alpha)
		"cut","spark":
			_halo(p,39,c,.49*alpha)
			_burst(p,t,c,5,42.0,alpha)
			if m.tag=="cut":
				_arc(p,22.0+18*u,m.n*.86,m.n*.86+3.7,PAPER,2.5,alpha)
			else:
				_shine(p,19.0,c,alpha)
		"star":
			_halo(p,140.0,c,alpha*(.18 if m.detail=="collapse" else .4))
			_burst(p,t,c,m.n,148.0,alpha)
			_ring(p,24.0+112*u,c,3.3,alpha*.69)
		"land":
			for i in range(2):
				draw_set_transform(p,0.0,Vector2(1,.19))
				_ring(Vector2.ZERO,(15+i*39)+93*u,c,4.1,alpha*.78)
				draw_set_transform(Vector2.ZERO)
		"miss":
			_xmark(p,21.0+7*t,RED,a)
		"judge":
			var pos := p-Vector2(0,21*u)
			var h := roundi((32+11*m.k)*(1.0+.21*sin(clampf(t/.38,0,1)*PI)))
			_halo(pos,73+m.k*22,c,.58*a)
			_txt(m.detail,pos+Vector2(0,3),h,c,a,true,6)
			_txt(m.detail,pos,h,PAPER.lerp(c,.32),a,true)
			for side in [-1,1]:
				_gem(pos+Vector2(side*(46+20*m.k+10*t),0),8.0*(1-t*.67),c,a,.2)

func _flight(m: Mark,t: float,a: float) -> void:
	var q := m.b
	var p := m.a
	var c := m.color
	var u := smoothstep(0.0,.71,t)
	var bend := -49.0-21.0*(m.n%4)
	var path := PackedVector2Array()
	var white := PAPER
	match m.tag:
		"route":
			var heavy := m.k==2
			var sign_y := (-1.0 if m.n%2==0 else 1.0)
			bend = (57.0 if heavy else 34.0)*sign_y
			# The stroke is already on the victim on the native damage frame.
			# Only its tail catches up; a visual never creates a second impact.
			for i in range(22):
				var f := lerpf(_ease(t),1.0,i/21.0)
				path.append(_trace_path(p,q,f,bend))
			if heavy and t<.74:
				_ribbon(path,19.0,c,a*.61*(1.0-smoothstep(.14,.69,t)))
			elif m.k>0:
				_guide(p,q,white,a*.86,t)
			_tail(path,SUN if m.detail!="replay" else SKY,a*(.82 if m.k>0 else .49),1.2 if m.k>0 else .64)
			if t<.42 and m.k>0:
				_cursor(q,a*(1.0-smoothstep(.1,.42,t)),1.09)
		"card":
			var pt := _trace_path(p,q,u,bend-27)
			for j in range(9):
				path.append(_trace_path(p,q,clampf(u-(1.0-j/8.0)*.21,0,1),bend-27))
			_tail(path,c,a*.62,.73)
			_card(pt,c,a,.4*sin(u*PI)+.1*(m.n%3-1),m.k==1,.69+.31*sin(u*PI))
			if u>.95:
				_burst(q,smoothstep(.59,1,t),c,5,46,a)
		"pull","restore":
			for j in range(3):
				var v := smoothstep(.06*j,.7+.07*j,t)
				var start := p+Vector2(-16+j*16,0)
				_fly(start,q,v,bend-29*j,c,a,.63,.18)
			if t>.53:
				_ring(q,21.0+26.0*_ease((t-.53)*2.0),c,2.0,a)
		"tag":
			var v := _trace_path(p,q,u,bend)
			_fly(p,q,u,bend,c,a*.89,.68,.19)
			if m.k==1:
				_bar(v-Vector2(25,0),v+Vector2(25,0),36.0,INK,.95*a)
				_txt("#1",v,26,GOLD,a,true)
			else:
				_disc_note(v,15.0,0,c,a)
				_chevron(v,PAPER,a,PI*.5,11)
			if t>.68:
				_ring(q,15+30*(t-.68)*3.0,c,2.2,a)
		"links":
			for j in range(7):
				var v := float(j)/6.0
				var pt := _trace_path(p,q,u*v,-42.0)
				if j>0:
					_ln(_trace_path(p,q,u*(j-1)/6.0,-42.0),pt,c,4.7,.78*a)
				_ring(pt,13,c,4.4,a)
				_ring(pt,10,PAPER,1.5,a)

func _accent(m: Mark,t: float,a: float) -> void:
	var p := m.a
	var c := m.color
	var u := _ease(t)
	match m.tag:
		"erase":
			for i in range(5):
				var q := Vector2(-145-i*75,-180-sin(i*PI*.25)*91)
				var f := smoothstep(i*.052,.74+i*.05,t)
				var pos := q+Vector2(-71,-48)*f
				_xmark(pos,9.0+5*f,RED,a*(1-f))
				_burst(pos,f,c,4,40,a*(1-f))
		"stamp":
			var pos := p-Vector2(0,33*u)
			var width := 9.0*m.detail.length()
			if m.detail=="!unban":
				pos.y -= 12
			_bar(pos-Vector2(width,0),pos+Vector2(width,0),46.0,INK,a*.93)
			_ln(pos+Vector2(-width,19),pos+Vector2(width,19),c,2.7,a)
			_txt(m.detail,pos,28,c,a,true)
			_gem(pos+Vector2(-width-7,0),7.5,PAPER,a)
			if m.k==1:
				_ring(pos,45+57*u,c,2.5,a*(1.0-t)*.67)
		"seal":
			var pos := Vector2(-300,-356)
			_arc(pos,104.0+23.0*(1.0-u),-.65,1.06,c,3.5,a)
			_arc(pos,104.0+23.0*(1.0-u),2.48,4.2,c,3.5,a)
			_chevron(pos+Vector2(101,0),PAPER,a,PI,12.0)
		"up":
			var hot := m.detail=="artifact"
			for j in range(3):
				var f := smoothstep(j*.085,.68+j*.08,t)
				var pt := p+Vector2(-18+48*j,32-171*f)
				if hot:
					_ring(pt,17.0,c,2.8,a)
					_gem(pt,10.0,PAPER,a)
				else:
					_chevron(pt,c,a,-PI*.5,17.0)
				_halo(pt,41.0,c,a*.43)
			if m.detail=="vigor":
				_arc(ROOT,111.0+13*u,2.7,4.15,GOLD,4.0,a*.78)
		"guard":
			var left := Vector2(-93,-311)
			var right := Vector2(-106,-74)
			var pts := PackedVector2Array()
			for j in range(29):
				var f := j/28.0
				pts.append(left.lerp(right,f)+Vector2(-62.0*sin(f*PI),0))
			_ribbon(pts,20.0,c,a*.96)
			for j in range(5):
				_disc(pts[j*7],4.4,PAPER,a)
			var pos := pts[clampi(roundi(28*u),0,28)]
			_ball(pos,18.0,c,a,t*TAU*1.37)
			_shine(pos,18.0,c,a)


# A separate flash of ordinary block, in the visual language of an osu!
# results medal. No long-lived plate here: only the HP gate persists.
func _rank_telegraph(t: float,a: float) -> void:
	var c := MEDAL
	var f := smoothstep(.14,.98,t)
	var nodes := PackedVector2Array([c+Vector2(91,-63),c+Vector2(-80,-48),c+Vector2(-7,79)])
	_halo(c,151,HONEY,a*.32)
	for j in range(3):
		var aim := nodes[j].lerp(c,f*.84)
		var prev := nodes[(j+2)%3].lerp(c,f*.84)
		_guide(prev,aim,IVORY,a*.78,t)
		var strength := (.87+.13*sin(5.0*t+j*1.41))*a
		_disc_note(aim,24.0,j+1,HONEY,strength,clampf(.78+.1*j-1.2*t,.0,1.0))
	var u := clampf(t*3.0,0.0,2.9999)
	var j := floori(u)
	var prev := _hand if j==0 else nodes[j-1].lerp(c,f*.84)
	_fly(prev,nodes[j].lerp(c,f*.84),smoothstep(.02,.9,u-j),-13.0,SUN,a,.93,.57)
	if f>.17:
		_ring(c,41+64*(1.0-f),IVORY,2.3,a*f)
		_shine(c,11.0+18.0*f,IVORY,a*f)

func _shield_contour(s: float) -> PackedVector2Array:
	var nodes := PackedVector2Array()
	nodes.append(Vector2(0,-83)*s)
	nodes.append(Vector2(29,-67)*s)
	nodes.append(Vector2(66,-61)*s)
	nodes.append(Vector2(65,-16)*s)
	for j in range(1,14):
		var v := Vector2(65,-16).bezier_interpolate(Vector2(64,35),Vector2(34,66),Vector2(0,85),j/13.0)
		nodes.append(v*s)
	for j in range(15,-1,-1):
		var pt := nodes[j]
		nodes.append(Vector2(-pt.x,pt.y))
	return nodes

func _wing(c: Vector2,side: float,t: float,a: float) -> void:
	for j in range(3):
		var f := _ease((t-j*.042)/.26)
		if f<.015:
			continue
		var y := -41+j*25
		var root := c+Vector2(side*(43-j*2),y)
		var advance := 78.0-j*13.5
		var rise := 31.0-j*6.0
		var dir := Vector2(side*f,1)
		var verts := PackedVector2Array([
			root,root+Vector2(advance*.49,-8)*dir,
			root+Vector2(advance,-rise)*dir,
			root+Vector2(advance*.85,3)*dir,
			root+Vector2(advance*.56,14)*dir,
			root+Vector2(0,21),root])
		draw_colored_polygon(verts,_ink(BRASS,a*f))
		draw_polyline(verts,_ink(INK,a*f),5.3,true)
		draw_polyline(verts,_ink(IVORY,a*f),2.2,true)
		draw_colored_polygon(PackedVector2Array([verts[0],verts[1],verts[2],verts[4],verts[5]]),_ink(HONEY,.92*a*f))
		_ln(verts[0]+Vector2(0,6),verts[1]+Vector2(0,8),IVORY,2.0,a*f)
		if j==0:
			_shine(verts[2],9.0+9.0*(1-f),IVORY,a*f)

func _medal(p: Vector2,scale_by: float,turn: float,alpha: float,shine: float) -> void:
	if alpha<.005 or scale_by<.035:
		return
	draw_set_transform(p,turn,Vector2.ONE*scale_by)
	var rings := _shield_contour(1.0)
	draw_colored_polygon(rings,_ink(SLATE,alpha))
	draw_polyline(rings,_ink(INK,alpha),12.5,true)
	draw_polyline(rings,_ink(IVORY,alpha),8.0,true)
	draw_polyline(rings,_ink(HONEY,alpha),4.1,true)
	var faceted := _shield_contour(.89)
	draw_colored_polygon(faceted,_ink(BRASS,alpha))
	draw_polyline(faceted,_ink(IVORY,alpha*.85),2.0,true)
	var centre := _shield_contour(.82)
	draw_colored_polygon(centre,_ink(SLATE,alpha))
	# The alternating wedges are facets of the same embossed gold trim.
	for j in range(8):
		_arc(Vector2.ZERO,47,j*PI*.25+.055,(j+1)*PI*.25-.055,IVORY,1.35,alpha*.69)
	_halo(Vector2.ZERO,74,HONEY,.32*alpha)
	_arc(Vector2.ZERO,44.0,-PI*.85,PI*.15,HONEY,2.0,.88*alpha)
	_arc(Vector2.ZERO,44.0,PI*.15,PI*1.15,BRASS,2.0,alpha)
	_txt("S",Vector2(0,5),81,BRASS,alpha,true,6)
	_txt("S",Vector2(0,1),81,IVORY,alpha,true)
	_txt("S",Vector2(1,0),76,HONEY,alpha,true)
	_gem(Vector2(0,-61),10.0,IVORY,alpha)
	_gem(Vector2(0,59),7.0,HONEY,alpha)
	if shine>.0:
		_shine(Vector2(27,-24),15.0+10.0*shine,IVORY,alpha*shine)
	draw_set_transform(Vector2.ZERO)

func _gold_guard() -> void:
	var time := _clock-_guard_cast
	var hit := _clock-_guard_hit
	if time>=1.25 and hit>=.42:
		return
	var active := time<1.25
	var pulse := _pulse(_guard_hit,.42)
	var a := (1.0-smoothstep(.72,1.25,time)) if active else pulse
	var birth := _ease(time/.21) if active else _ease(hit/.065)
	var centre := MEDAL+Vector2(49*(1-birth)+5*pulse, 11*(1-birth)-6*sin(time*4.1)) if active else Vector2(-226,-212)
	var scale_by := birth*(.97+.13*sin(clampf(time/.33,0,1)*PI)) if active else .71*birth
	_halo(centre,156*scale_by,HONEY,.53*a)
	if active:
		_wing(centre,-1.0,time,a)
		_wing(centre,1.0,time,a)
		if time<.6:
			var f := clampf(time/.6,0,1)
			_ring(centre,57+87*_ease(f),IVORY,2.6,(1-f)*.77)
			_burst(centre,f,HONEY,13,152.0,1.0-f)
		var theta := time*4.8-2.9
		_arc(centre,95,theta,theta+1.26,IVORY,2.1,.78*a)
		_arc(centre,95,theta+PI,theta+PI+1.26,HONEY,2.1,.83*a)
		var ball := centre+Vector2.from_angle(theta+1.26)*95
		_cursor(ball,a,.78)
	_medal(centre,scale_by,(-.28*(1-birth)) if active else -.09,a,maxf(pulse,1.0-smoothstep(.27,.91,time)))
	if pulse>.01:
		_ring(centre,43+42*(1-pulse),IVORY,2.3,pulse)
		_burst(centre,1-pulse,HONEY,8,83.0,pulse)

const DECK := Vector2(-225,-230)
# Right rim touches throw5's fingertip at the bottom of the stroke.
const REVERSE := Vector2(-178,-224)
const PRESS := .51
const RETURN_END := .91
const BEATS := 5
const ICE := Color("#a4f6ff")
const AZURE := Color("#4f98fc")

func lift_effect(icon: Texture2D, origin: Vector2, spin: bool) -> void:
	if not spin and _rail.is_empty(): _make_track()
	_stolen.append({"time":_clock, "icon":icon, "p":origin, "spin":spin})

func lock_attack(target: Vector2) -> void:
	_mark("lock_attack",.84,target,target,RED)

func _lock_seal(p: Vector2,t: float,a: float) -> void:
	var entry := _ease(t*4.4)
	p += Vector2(0, -68.0-50.0*t)
	var r := (44.0+46.0*(1.0-entry))
	_halo(p,r*2,RED,a*.47)
	_disc(p,r,INK,a*.85)
	_ring(p,r,RED,4.0,a)
	for side in [-1,1]:
		var dir := Vector2(side,-1).normalized()
		var off := dir.orthogonal()
		_bar(p-29*dir,p+24*dir,6.0,PAPER,a*entry)
		_bar(p-14*dir-9*off,p-14*dir+9*off,5.0,GOLD,a*entry)
		_bar(p+19*dir-5*off,p+30*dir,3.0,PAPER,a*entry)
		_bar(p+19*dir+5*off,p+30*dir,3.0,PAPER,a*entry)
	var stop := _ease((t-.18)*6.0)
	if stop>0:
		var tip := p+Vector2(-31,-31).lerp(Vector2(31,31),stop)
		_bar(p-Vector2(31,31),tip,15,INK,a)
		_bar(p-Vector2(31,31),tip,8,RED,a)
		_shine(tip,14.0*stop,RED,a)

# Bake once. Each card advances an equal distance along the two bends.
func _make_track() -> void:
	_track.bake_interval = 4.0
	_track.add_point(Vector2(-338,-78),Vector2.ZERO,Vector2(68,31))
	_track.add_point(Vector2(-247,-158),Vector2(31,50),Vector2(-31,-50))
	_track.add_point(REVERSE,Vector2(-79,-32))
	_rail = _track.get_baked_points()
	for i in BEATS+1:
		_lit_paths.append(_sweep(0.0,float(i)/BEATS))

func _on_track(u: float) -> Vector2:
	return _track.sample_baked(_track.get_baked_length()*clampf(u,0,1))

func _step_value() -> float:
	return lerpf(_step_from,float(_progress),smoothstep(.0,.124,_clock-_step_at))

func _sweep(u: float,v: float) -> PackedVector2Array:
	var path := PackedVector2Array()
	var n := maxi(2,ceili(absf(u-v)*42))
	for i in n+1:
		path.append(_on_track(lerpf(u,v,float(i)/n)))
	return path

func _lit_track(start: float,u: float,a: float) -> void:
	if u<start+.008: return
	var index := roundi(u*BEATS)
	var settled := start==0.0 and is_equal_approx(u*BEATS,index)
	var path := _lit_paths[index] if settled else _sweep(start,u)
	var tint := Color("#36e1ff")
	draw_polyline(path,_ink(tint,.28*a),26.0,true)
	draw_polyline(path,_ink(tint,.52*a),12.5,true)
	draw_polyline(path,_ink(ICE,.83*a),6.2,true)
	draw_polyline(path,_ink(PAPER,.87*a),2.5,true)
	var origin := path[0]
	_disc(origin,13.0,tint,.25*a)
	_disc(origin,9.0,Color("#194177"),a)
	_ring(origin,8.0,ICE,2.4,a)
	_disc(origin,4.0,PAPER,a)

func _reverse_key(a: float,charge: float,press: float) -> void:
	var r := 29.5+2.0*charge-2.8*press
	_halo(REVERSE,66+24*charge,SKY,(.34+.44*charge)*a)
	_disc(REVERSE,r+2.3,INK,a)
	_disc(REVERSE,r,Color("#172044"),a)
	_halo(REVERSE+Vector2(0,-10),r,AZURE,a)
	_ring(REVERSE,r-1.4,ICE.lerp(GOLD,charge),3.3,a)
	_arc(REVERSE,r-5.5,3.92,5.38,PAPER,1.9,.64*a)
	_arc(REVERSE,r-5.5,.87,2.33,AZURE,2.1,.88*a)
	# Solid rewind mark shares its silhouette with the power icon.
	var shift := Vector2(-1.0-2.3*press,0)
	for i in 2:
		var tip := REVERSE+shift+Vector2(-16.0+14.0*i,0)
		var shape := PackedVector2Array([tip,tip+Vector2(16,-11),tip+Vector2(16,11)])
		var color := _ink(PAPER.lerp(SUN,charge),a)
		draw_colored_polygon(shape,color)
		shape.append(tip)
		draw_polyline(shape,color,1.6,true)

func _reverse_slider() -> void:
	var elapsed := _clock-_rewind_at
	var entry := _ease((_clock-_track_at)/.34)
	var tap := _pulse(_step_at,.32)
	var impact := exp(-pow((elapsed-PRESS)/.075,2))
	var back := smoothstep(PRESS,RETURN_END,elapsed)
	var travel := sin(PI*back)
	var landing := _pulse(_rewind_at+RETURN_END,.19) if back>=1.0 else 0.0
	var u := _step_value()/BEATS
	# Never overwrite the real counter with an animation timer. An immediate
	# sixth play takes over the lights, even while the old trail is fading.
	if elapsed<RETURN_END and _step_at<_rewind_at:
		var fifth := lerpf(_fifth_from,1.0,smoothstep(0,.12,elapsed))
		u = maxf(u,fifth*(1.0-back))
	var a := .84+.16*maxf(tap,_pulse(_rewind_at,1.05))
	if _live: a *= .12
	if entry<.999:
		var line := _sweep(1.0,1.0-entry)
		_ribbon(line,21,AZURE,a)
		_shine(line[-1],11.0*sin(PI*entry),ICE,a)
	else:
		_ribbon(_rail,21,AZURE,a)
	var start := 1.0-entry
	_lit_track(start,u,a)
	for i in range(1,BEATS):
		var slot := float(i)/BEATS
		if slot<start: continue
		var pos := _on_track(slot)
		var filled := smoothstep(slot-.037,slot,u)
		var wave := exp(-pow((slot-u)*18,2))*maxf(tap,travel)
		_disc(pos,8+3*wave,INK,.91*a)
		_disc(pos,6+3*wave,PAPER,a)
		_disc(pos,3.7+3*wave,Color("#325b9a").lerp(GOLD,filled),a)
		if wave>.03:
			_halo(pos,41,ICE,.74*a*wave)
			_ring(pos,9+11*(1.0-wave),PAPER,1.6,a*wave)
	var ready := _progress==BEATS-1 and elapsed>RETURN_END
	var shrink := fposmod(_clock-maxf(_track_at,_step_at),1.09)
	var charge := smoothstep(.8,1.0,u)
	if ready:
		var hint := smoothstep(.02,.18,shrink)*(1.0-smoothstep(.82,1.04,shrink))
		_ring(REVERSE,51.0-20.0*shrink,ICE,2.1,a*hint)
		charge = .38+.3*shrink
	_reverse_key(a*minf(1.0,entry*3),charge,impact)
	if entry<.99: return
	if impact>.01:
		var touch := REVERSE+Vector2(16,-26)
		if _hand.distance_to(touch)<28: touch = _hand
		_shine(touch,23*impact,SKY,a)
		_ring(REVERSE,32+19.0*smoothstep(.47,.61,elapsed),PAPER,2.2,impact*a)
	if travel>.01:
		var head := 1.0-back
		_tail(_sweep(minf(1.0,head+.32*travel),head),SKY,a*travel,1.14)
	if landing>.01:
		_ring(_rail[0],18.0+29.0*(1.0-landing),ICE,2.2,landing*a)
		_shine(_rail[0],15.0*landing,SKY,a)
	var cursor := _on_track(u)
	var visibility := 1.0-smoothstep(.87,.99,u)
	if visibility>.01:
		_ring(cursor,16.6+tap*2.0,PAPER,2.7,a*visibility)
		_cursor(cursor,a*visibility,1.04+.14*tap)

# Only draw the texture supplied by the actual status removal. It reaches
# the hit object on contact, then rides back on the very same curve.
func _rewind_effect(item: Dictionary) -> void:
	var age := _clock-float(item.time)
	var lift := smoothstep(0.0,PRESS-.022,age)
	var back := smoothstep(PRESS,RETURN_END,age)
	var a := 1.0-smoothstep(RETURN_END-.035,RETURN_END+.155,age)
	var src: Vector2 = item.p
	var pos := _on_track(1.0-back)
	if lift<1:
		# Pass below the enlarged card in the centre of the play area.
		var low := src.lerp(REVERSE,.46)+Vector2(0,108)
		var high := REVERSE+Vector2(69,235)
		var trail := PackedVector2Array()
		for i in 13:
			var u := maxf(0.0,lift-.014*(12-i))
			trail.append(src.bezier_interpolate(low,high,REVERSE,u))
		pos = trail[-1]
		_tail(trail,SKY,sin(PI*lift),.93)
	var r := (17.0+10.0*smoothstep(0.0,.19,age)+3.5*sin(PI*back))*a
	if r<.15: return
	_halo(pos,r*2.3,SKY,a*.8)
	_disc(pos,r+3.4,INK,a)
	var icon: Texture2D = item.icon
	var rect := Rect2(0,0,1,1)
	if icon is AtlasTexture and icon.atlas:
		var size: Vector2 = icon.atlas.get_size()
		rect = Rect2(icon.region.position/size,icon.region.size/size)
		icon = icon.atlas
	var pts := PackedVector2Array()
	var uv := PackedVector2Array()
	for i in 28:
		var unit := Vector2.from_angle(TAU*i/28.0)
		pts.append(pos+unit*r)
		uv.append(rect.get_center()+unit*.495*rect.size)
	draw_polygon(pts,PackedColorArray([_ink(PAPER,a)]),uv,icon)
	_ring(pos,r,PAPER,2.8,a)
	_arc(pos,r+2.6,3.5,5.58,SKY,2.2,a)

func _transport() -> void:
	var age := _clock - _read_at
	if age < .61:
		var f := clampf(age/.61,0,1)
		var fade := 1.0-smoothstep(.53,1,f)
		var start := _read_from.lerp(DECK,_ease(3.2*f))
		var end := start+Vector2(-182,24)
		var cursor := start.lerp(end,smoothstep(.05,.82,f))
		_bar(start,end,28,INK,fade*.71)
		_bar(start,end,2.5,GOLD,fade*.82)
		for i in 5:
			var p := start.lerp(end,i*.25)
			var pulse := exp(-pow(p.distance_to(cursor)/25.0,2.0))
			_disc(p,6+5*pulse,PAPER,fade)
			_ring(p,13+5*pulse,GOLD,2,fade)
		_halo(cursor,58,GOLD,.64*fade)
		_ring(cursor,20,PAPER,4,fade)
		_txt("+1",cursor+Vector2(0,-38),32,GOLD,fade,true,6)
	if _rewinding:
		_reverse_slider()
	for item in _stolen:
		if not item.spin:
			_rewind_effect(item)
			continue
		var f := clampf((_clock-float(item.time))/.70,0,1)
		var fade := 1.0-smoothstep(.79,1.0,f)
		var to := _spindle()
		var color := GOLD
		var src: Vector2 = item.p
		var pos := src
		for j in range(6,-1,-1):
			var u := smoothstep(0.0,.94,f-j*.026)
			pos = src.lerp(to,u)+Vector2(0,-160*sin(PI*u))
			pos += Vector2.from_angle(TAU*u)*sin(PI*u)*65
			_disc(pos,(7-j)*1.6,color,fade*(7-j)*.1)
		var r := (23.0+12*sin(PI*f))*fade
		_halo(pos,r*2.6,color,fade*.71)
		_disc(pos,r,INK,fade*.88)
		_ring(pos,r,color,2.0,fade)
		draw_texture_rect(item.icon,Rect2(pos-Vector2.ONE*r,Vector2.ONE*2.0*r),false,Color(PAPER,fade))
		_shine(to,27.0*sin(PI*smoothstep(.63,1.0,f)),color,.96)

# The ball writes a seven-band arc. At the downbeat, its reflected lights
# travel from the dance floor to the health bar. The ordinary heal uses "restore".
func grow_max_hp(gain: int, bar: Vector2) -> void:
	_mark("max_hp",1.48,Vector2(0,-208),bar,ROSE,gain)

func _disco_ball(center: Vector2,t: float) -> Vector2:
	return center+Vector2.from_angle(PI+PI*smoothstep(.035,.49,t))*DISCO_RADIUS

func _disco_tile(i: int) -> Vector2:
	var x := (i-3)*54.0
	return Vector2(x,-6.0-0.00055*x*x)

func draw_disco_lights(canvas: Node2D) -> void:
	for m in _marks:
		if m.tag != "max_hp": continue
		var t := (_clock-m.start)/m.span
		var a := smoothstep(0,.09,t)*(1.0-smoothstep(.45,.69,t))
		if a < .005: continue
		var ball := _disco_ball(m.a,t)
		for i in 7:
			var hue: Color = SPECTRUM[i]
			var tile := _disco_tile(i)
			var foot := tile+Vector2(sin(13*t+i*1.17)*28,0)
			var l := Vector2(26,0)
			var beam := PackedVector2Array([ball-Vector2(4,0),ball+Vector2(4,0),foot+l,foot-l])
			canvas.draw_polygon(beam,PackedColorArray([_ink(hue,a*.48),_ink(hue,a*.48),
				_ink(hue,a*.03),_ink(hue,a*.03)]))
			var shift := Vector2(-tile.x*.09,-12)
			var quad := PackedVector2Array([tile-l,tile+l,tile+l+shift,tile-l+shift])
			var flash := pow(maxf(0.0,cos(t*18.0-i*.86)),3.0)
			canvas.draw_colored_polygon(quad,_ink(hue,a*(.36+flash*.55)))
			canvas.draw_line(tile-l,tile+l,_ink(hue.lightened(.35),a),2.2,true)

func _disco_growth(m: Mark,t: float) -> void:
	var ball := _disco_ball(m.a,t)
	var a := smoothstep(0,.075,t)*(1.0-smoothstep(.48,.61,t))
	var end := PI+PI*smoothstep(.035,.49,t)
	var start := PI+PI*smoothstep(.29,.62,t)
	if a>.004:
		_arc(m.a,DISCO_RADIUS,start,end,PAPER,33,a*.42)
		for i in 7:
			_arc(m.a,DISCO_RADIUS+(3-i)*4.4,start,end,SPECTRUM[i],4.6,a)
		var r := 39.0*a*(1.0+.09*sin(9.0*PI*t))
		_halo(ball,94,SKY,a*.84)
		draw_set_transform(ball,TAU*t*1.35)
		draw_texture_rect_region(DISCO_ATLAS,Rect2(-Vector2.ONE*r,Vector2.ONE*r*2.0),MIRROR_CELL,_ink(PAPER,a))
		draw_set_transform(Vector2.ZERO)
		for j in 5:
			var phase := fposmod(t*2.1+.21*j,1.0)
			_shine(ball+Vector2((phase-.5)*1.25,(j-2)*.26)*r,10.5*sin(PI*phase),SUN,a)
	# Each track converges just above the bar. Avoid covering current HP or the intent.
	var anchor := m.b+Vector2(0,-15)
	for i in 7:
		var u := clampf((t-.335-.023*i)/.255,0,1)
		if u<=0.0 or u>=1.0: continue
		var p := _disco_tile(i)
		var elbow := p+Vector2((i-3)*19,-131+9*abs(i-3))
		var q := p.bezier_interpolate(elbow,anchor+Vector2((i-3)*13,-38),anchor,u)
		var tail := p.bezier_interpolate(elbow,anchor+Vector2((i-3)*13,-38),anchor,maxf(0,u-.052))
		var glow := sin(PI*u)
		_ln(tail,q,SPECTRUM[i],4.5,glow)
		_shine(q,13*glow,SPECTRUM[i],glow)
	var open := smoothstep(.54,.655,t)
	var alpha := open*(1.0-smoothstep(.85,1,t))
	if alpha<.005: return
	var lift := _ease((t-.54)/.46)
	var hit := sin(PI*smoothstep(.55,.78,t))
	var pos := anchor+Vector2(0,-12-38*lift)
	var label := "MAX +%d" % m.n
	var half := _bold.get_string_size(label,HORIZONTAL_ALIGNMENT_LEFT,-1,25).x*.5
	var emblem := pos-Vector2(half+6,0)
	_halo(emblem,66,ROSE,alpha*.8)
	_heart(emblem,14.0*open+5.0*hit,ROSE,alpha)
	_shine(emblem+Vector2(-7,-6),8.0*hit,SUN,alpha)
	_txt(label,pos+Vector2(21,0),25,PAPER,alpha,true,7)
	for side: float in [-1.0,1.0]:
		var q := pos+Vector2(6+side*(half+38),4-18*lift)
		_shine(q,14*hit,SKY if side>0 else GOLD,alpha)

func _draw() -> void:
	if _glow == null:
		return
	var t := clampf(_age/_lead,0.0,1.0)
	var a := (1.0 if _live else _pulse(_stop,.16))*smoothstep(.0,.068,_age)
	if _wheel>.035:
		_wheel_field(_wheel)
	_transport()
	_draw_gate()
	_gold_guard()
	if a>.01:
		if _mode in ["stream","replay"]:
			_stream(a,t)
		elif _mode in CAPS:
			if _last<0:
				_single(t,a)
		else:
			match _mode:
				"buff":
					_editor(t,a)
				"shell","unban":
					_ladder(a,t)
				"timing","drain_energy":
					_timing(t,a)
				"clear","transfer":
					_erase_phrase(t,a)
				_:
					_poise(t,a)
	for m in _marks:
		var f := (_clock-m.start)/m.span
		if f<0.0 or f>=1.0:
			continue
		var alpha := 1.0-smoothstep(.32,1.0,f)
		match m.tag:
			"max_hp":
				_disco_growth(m,f)
			"lock_attack":
				_lock_seal(m.a,f,alpha)
			"hit","pop","cut","spark","star","land","miss","judge":
				_impact(m,f,alpha)
			"route","card","pull","restore","tag","links":
				_flight(m,f,alpha)
			_:
				_accent(m,f,alpha)
