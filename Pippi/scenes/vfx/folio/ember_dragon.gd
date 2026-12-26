extends Node2D

# One flight for a whole library. The animator, pile commands and this stage
# share a 60 Hz score. No cosmetic draws from the combat random stream.
const Silk := preload("res://Pippi/scenes/creature_visuals/performer/silk.gd")
const ATLAS := preload("res://Pippi/images/vfx/performance/ember_dragon.png")
const HEAD := Rect2(1002, 0, 508, 524)
const CHEST := Rect2(888, 524, 648, 500)
const COAL := Color("1c101e")
const CRIMSON := Color("d33319")
const FIRE := Color("ff6619")
const GOLD := Color("ffb633")
const LEMON := Color("ffea85")
const WHITE := Color("fffdeb")
const DURATION := 156.0
const CONTACT := 66.0

# Short mixes preserve the growl's register when the whole score is sped up.
enum Cue { GATHER, WINGS, BREATH, FINISH }
const CUE_NAMES := ["EmberGather", "EmberWings", "EmberBreath", "EmberFinish"]
const SOUNDS := [
	preload("res://Pippi/audio/vfx/ember_gather.wav"),
	preload("res://Pippi/audio/vfx/ember_wings.wav"),
	preload("res://Pippi/audio/vfx/ember_breath.wav"),
	preload("res://Pippi/audio/vfx/ember_finish.wav"),
]
const SHORT_SOUNDS := [
	preload("res://Pippi/audio/vfx/ember_gather_fast.wav"),
	preload("res://Pippi/audio/vfx/ember_wings_fast.wav"),
	preload("res://Pippi/audio/vfx/ember_breath_fast.wav"),
	preload("res://Pippi/audio/vfx/ember_finish_fast.wav"),
]
var audio_bus: StringName
var breathing := false
var finished := false
var impact_tick := INF

class Scorch:
	var at: Vector2
	var when: float
	var last: bool
	var primary: bool

class Page:
	var at: Vector2
	var when: float
	var face: Texture2D

var hits: Array[Scorch] = []
var pages: Array[Page] = []
var tick := 0.0
var rate := 1.0
var origin: Vector2
var focus: Vector2
var actor: Node2D
var card: Control
var initial_alpha := 1.0
var destination: Vector2
var aim: Vector2
var wave_id := -1
var mouth: Vector2
var power := 0.0
var wing_uv := PackedVector2Array()
var wing_idx := PackedInt32Array()
var wing_local := PackedVector3Array()
var membrane := PackedVector2Array()
var tint := PackedColorArray()

func start(source: Vector2, center: Vector2, body: Node, speed: float):
	name = "EmberDragon"
	rate = speed
	origin = source
	focus = center
	destination = focus
	aim = focus
	if is_instance_valid(body):
		actor = body.get_node_or_null("Stylus/Pippi")
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_make_wing()

func bind_card(face: Control):
	if is_instance_valid(face) and face.is_inside_tree():
		card = face
		initial_alpha = card.modulate.a
		card.tree_exiting.connect(_restore_card)

func consume(world: Vector2, face: Texture2D) -> bool:
	var page := Page.new()
	page.at = to_local(world)
	page.when = tick
	page.face = face
	pages.append(page)
	return true

# A played card normally hovers in the centre for the whole command.
# Release it before the node pool can hand the view to another model.
func _restore_card():
	if is_instance_valid(card):
		card.tree_exiting.disconnect(_restore_card)
		card.modulate.a = initial_alpha
		card = null

func _exit_tree():
	_restore_card()

func delay_until(frame: float) -> float:
	return maxf(0, frame - tick) / (60.0 * rate)

func _cue(index: Cue, db: float):
	var sound := AudioStreamPlayer.new()
	var quick := rate > 1.3
	sound.name = CUE_NAMES[index]
	sound.stream = SHORT_SOUNDS[index] if quick else SOUNDS[index]
	sound.bus = audio_bus
	sound.volume_db = db
	sound.pitch_scale = clampf(rate / 1.65, .92, 1.14) if quick else rate
	add_child(sound)
	sound.play()

func _play_cues(previous: float):
	if previous < 4 and tick >= 4:
		_cue(Cue.GATHER, -2.0)
	if previous < 23 and tick >= 23:
		_cue(Cue.WINGS, -3.5)
	if tick < CONTACT or wave_id < 0:
		return
	if not breathing:
		breathing = true
		_cue(Cue.BREATH, -3.0)
	if not finished and tick >= impact_tick:
		finished = true
		_cue(Cue.FINISH, -6.0 if wave_id == 0 else -2.0)

func land(world: Vector2, wave: int, last: bool):
	var at := to_local(world)
	var hit: Scorch
	for mark in hits:
		if mark.at.distance_squared_to(at) < 36 * 36:
			hit = mark
			break
	if hit == null:
		hit = Scorch.new()
		hits.append(hit)
	hit.at = at
	hit.primary = wave_id != wave
	if hit.primary:
		destination = at
		wave_id = wave
		# One accent for the entire cast. If the last enemy dies early,
		# the retreating flame closes it after the normal gap between waves.
		impact_tick = maxf(CONTACT, tick) + (0.0 if last else 15.0)
		if last and tick < CONTACT and wave > 0:
			# Instant resolves every target before the breath is on screen.
			impact_tick = 116.0
	hit.when = maxf(CONTACT, tick)
	hit.last = last

func _process(delta: float):
	var step := delta * rate * 60.0
	var previous := tick
	tick += step
	if is_instance_valid(card):
		card.modulate.a = initial_alpha * (1.0-smoothstep(8,26,tick))
	if tick >= DURATION:
		queue_free()
		return
	_play_cues(previous)
	aim = aim.lerp(destination, 1.0 - exp(-step * .28))
	while not pages.is_empty() and tick - pages[0].when > 29.0:
		pages.pop_front()
	power = 0.0
	for i in range(hits.size()-1, -1, -1):
		var age := tick - hits[i].when
		if age > 29.0:
			hits.remove_at(i)
		elif age >= 0:
			power = maxf(power, 1.0 - smoothstep(5, 16, age))
	queue_redraw()

func _glow(p: Vector2, x: float, y: float, color: Color, weight: float, angle := 0.0):
	Silk.wash(self, Silk.SOFT, p, x, y, angle, color, weight)

func _band(a: float, b: float, c: float, d: float) -> float:
	return smoothstep(a,b,tick) * (1.0 - smoothstep(c,d,tick))

# Project an articulated span. The wrist leads the primary fingers, the
# membrane bows under the downstroke, and the outer tips trail in depth.
func _make_wing():
	const COLS := 16
	const ROWS := 16
	for j in ROWS + 1:
		var y := j * 1024.0 / ROWS
		var right := 985.0 if y < 512 else 874.0
		for i in COLS + 1:
			var x := right * i / COLS
			wing_uv.append(Vector2(x/1536, y/1024))
			var local := (Vector2(x, y) - Vector2(74, 861)).rotated(.64)
			var flex := smoothstep(365, 1120, local.x)
			wing_local.append(Vector3(local.x, local.y, flex))
			if i == 0 or j == 0:continue
			var k := j * (COLS + 1) + i
			wing_idx.append_array([k-COLS-2,k-COLS-1,k, k-COLS-2,k,k-1])
	membrane.resize(wing_uv.size())
	tint.resize(wing_uv.size())

func _wing(root: Vector2, side: float, size: float, alpha: float, open: float):
	var phase := (tick - 65.0) * .116 + side*.05
	var down := sin(phase)
	var pitch := .06 + .19 * down - .23 * (1.0 - open)
	var yaw := .99 * (1.0 - open) + .16 + .12 * cos(phase)
	var arm := Basis(Vector3.FORWARD, -pitch) * Basis(Vector3.UP, yaw)
	var wrist := Vector3(409, -236, 0)
	var bend := Basis(Vector3.FORWARD, .29*cos(phase) - .49*(1.0-open))
	var backlight := .75 + .17 * power
	for i in wing_local.size():
		var v := wing_local[i]
		var p := Vector3(v.x, v.y, 0)
		var tension := v.z * (v.y + 310) / 600.0
		p = p.lerp(wrist + bend * (p-wrist), smoothstep(324,535,v.x))
		p.z -= 135.0 * sin(v.z * PI) + 90.0 * tension * cos(phase)
		p.y -= tension * (64 * cos(phase) + 27 * sin(phase*2.0 - 5*v.z))
		p = arm * p
		var projected := size * 1750.0 / (1750.0 - p.z)
		membrane[i] = root + Vector2(side*p.x, p.y) * projected
		tint[i] = Color(backlight+.17, backlight+.06, backlight, alpha*(1.0-.27*v.z))
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(), wing_idx, membrane, tint, wing_uv,
		PackedInt32Array(), PackedFloat32Array(), ATLAS.get_rid())

func _dragon():
	var alpha := _band(18,37,122,151)
	if alpha < .001:return
	var open := _band(25,57,121,150)
	var dive := _band(23,68,119,154)
	var rise := smoothstep(116,153,tick)
	var anticipation := _band(35,54,55,66)
	var roar := _band(55,65,117,133)
	var strike := _band(103,114,115,129)
	var scale0 := .50 + .47*dive + .055*strike
	var dx := clampf((aim.x-focus.x)*.23, -92, 92)
	var center := origin.lerp(focus, .62 + .115*dive)
	# Keep the horns and the wing roots clear of the top bar. Aim the
	# descending head independently, even as the body banks out of frame.
	center.y = clampf(focus.y-354,226,284) - 72*(1.0-dive) - 103*rise
	center += Vector2(-108*(1.0-dive)+dx*.26, 14*sin(.116*(tick-62)) - 23*anticipation)
	var head := center + Vector2(15*dive + dx*.66, 57*scale0 + 32*roar + 22*strike)
	var bank := clampf(-dx*.0024, -.17,.17) + .07*sin(.105*tick)
	var size := 207.0*scale0 + 18*roar + 10*strike
	mouth = head + Vector2(0, size*.154).rotated(bank)
	_glow(center, 560*scale0, 237*scale0, COAL, .95*alpha)
	_glow(center, 407*scale0, 184*scale0, CRIMSON, .63*alpha)
	for side:float in [-1,1]:
		_wing(center + Vector2(side*74, 0)*scale0, side, .458*scale0, alpha, open)
	var shade := Color(1.0,.95,.96,alpha)
	draw_set_transform(center + Vector2(0,33)*scale0,bank*.42,Vector2.ONE * scale0)
	draw_texture_rect_region(ATLAS, Rect2(-162,-125,324,250),CHEST,shade)
	draw_set_transform(head,bank,Vector2.ONE*size)
	draw_texture_rect_region(ATLAS, Rect2(-.5,-.516,1,1.032),HEAD,shade)
	draw_set_transform(Vector2.ZERO)
	var heat := _band(36,62,117,142)
	for side:float in [-1,1]:
		var eye := head + Vector2(side*.128,-.083).rotated(bank)*size
		_glow(eye,34,7,GOLD,heat*.87,-.45*side+bank)
		_glow(eye,11,5,WHITE,heat*.97,-.45*side+bank)
	_glow(mouth,92,81,FIRE,heat+.21*power)
	_glow(mouth,52,48,LEMON,heat)
	_glow(mouth,28,28,WHITE,heat)
	var flash := _band(55,63,64,70) + _band(107,114,115,120)
	_glow(mouth,194,5,LEMON,flash)
	if flash > .02:Silk.glimmer(self,mouth,WHITE,2.7,flash)

# Vary both sides of the plume independently and advect them outwards.
# One triangle strip with a hot core replaces the former per-card hit scenes.
const STOPS := [-1.8,-1.0,-.72,-.45,-.18,0,.18,.45,.72,1.0,1.8]
const PAINT := [Color("ff400000"),Color("ef370525"),Color("fe4f0bde"),
	Color("ffb226fc"),Color("ffed8cff"),Color("fffef0ff")]

func _jet(end: Vector2, strength: float, heat: float, seed0: float):
	if strength < .01:return
	var direction := (end-mouth).normalized()
	var side := direction.orthogonal()
	var phase := tick * .77 - seed0
	var reach := end.distance_to(mouth)
	var breadth := (1.0 + .48*heat) * (.68+.32*strength)
	var points := PackedVector2Array()
	var colors := PackedColorArray()
	var indices := PackedInt32Array()
	const STEPS := 24
	for j in STEPS + 1:
		var q := float(j)/STEPS
		var turbulence := q * 20.0 - phase
		var sway := (5*sin(turbulence*.83)+7*sin(turbulence*.41+seed0)+2*sin(2.4*turbulence))*sin(PI*q)
		var mid := mouth.lerp(end,q) + side*sway
		var radius := (13 + q*38 + 6*sin(turbulence*1.64) + 6*cos(turbulence*.7))*breadth
		for i in STOPS.size():
			var v:float = STOPS[i]
			var curl := sin(turbulence*1.94+v*3.7) + .45*cos(turbulence*2.7+v)
			var variation := 1.0 + .17*curl*smoothstep(.05,.7,absf(v))
			var at := mid + side*(radius*v*variation)
			points.append(at)
			var hue: Color = PAINT[5-absi(i-5)]
			hue.a *= strength
			colors.append(hue)
			if i == 0 or j == 0:continue
			var n := points.size()-1
			var m := n - STOPS.size()
			indices.append_array([m-1,m,n,m-1,n,n-1])
	RenderingServer.canvas_item_add_triangle_array(get_canvas_item(),indices,points,colors)
	# Sparks get faster and drift away from the white core in flight.
	for j in 30:
		var q := fposmod(.053*tick + .317*j+seed0,1.0)
		var sign0 := -1.0 if j%2 == 0 else 1.0
		var offset := sign0*q*(29+30*sin(j*3.93)+32*breadth)
		var at := mouth.lerp(end,q)+side*offset
		var fade := strength*sin(q*PI)
		var tail := at-direction*(.05+.019*cos(j*17))*reach-side*offset*.21
		Silk.streak(self,tail,at,1.4+j%4,LEMON if j%3 else FIRE,fade)
	_glow((mouth+end)*.5,reach*.64,85*breadth,FIRE,strength*.56,direction.angle())
	_glow((mouth+end)*.5,reach*.54,27*breadth,WHITE,strength*.57,direction.angle())

func _impact(mark: Scorch):
	var age := tick - mark.when
	if age < 0 or age > 29:return
	var anchor := mark.at + Vector2(0, 14)
	var strength := (1.0 - smoothstep(4, 12, age))
	var flare := (1.0 - smoothstep(0, 8, age))
	var after := 1.0 - smoothstep(4, 29, age)
	var hot := 1.0 if mark.last else .26
	var radius := 81.0 + 41*hot + 20*flare
	var seed0 := mark.at.x * .041
	if mark.last:
		# The last downstroke sends the heat outwards along the floor.
		var surge := 1.0 - pow(1.0 - age/29.0, 3)
		var span := Vector2(50+168*surge, 7+24*surge)
		var ring := anchor + Vector2(0,22)
		for i in 3:
			var angle := i * TAU/3 + .64*surge
			Silk.sheen(self,ring,span,0,angle,angle+2.04,GOLD,after,6.6-3*surge)
		_glow(ring,238,34,FIRE,flare*.84)
	_glow(anchor, radius*1.95, 84, CRIMSON, .81*after)
	_glow(anchor, radius*1.38, 38, GOLD, .97*after)
	_glow(anchor, radius, 16, LEMON, after)
	_jet(anchor, strength*(1.0 if mark.primary else .74), hot, seed0)
	# Ground-hugging flame rolling away from the column, clear of HP numbers.
	for i in 18:
		var x := (i-8.5)/8.5
		var p := anchor + Vector2(x*radius*(.72+.35*(1.0-flare)), -3+8*cos(4*x))
		var a := fposmod(tick*.072 + 2.44*i + seed0,1.0)
		var h := (28+25*sin(13.7*i)+38*(1-absf(x)))*after
		var tip := p + Vector2(x*a*33+6*cos(i*.3+tick*.33), -h*(.68+.71*a))
		_glow(p.lerp(tip,.48),h*.9,23,FIRE,after*.84,(tip-p).angle())
		Silk.streak(self,p,tip,7.7,GOLD,after*(1-.54*a))
		Silk.streak(self,p,p.lerp(tip,.63),3.9,WHITE,after*.91)
	for i in 28:
		var f := fposmod(.049*tick + .313*i + seed0,1.0)
		var dir := Vector2.from_angle(PI*(1.045+.91*fposmod(i*.3819,1.0)))
		var end := anchor + dir*(23+(94+64*sin(i*2.1)+42*hot)*f) + Vector2(0,54*f*f)
		Silk.streak(self,end-dir*(16+7*cos(i)),end,1.9,LEMON if i%3 else FIRE,after*(1-f))
	_glow(anchor, radius*1.39, 4.8, WHITE, flare)
	Silk.glimmer(self,anchor,WHITE,2.7+hot+flare,after)

func _pen_tip() -> Vector2:
	var nib := origin+Vector2(85,0)
	if is_instance_valid(actor) and actor.play.id == &"through_the_fire_and_flames":
		nib = to_local(actor.to_global(actor.d.nib))
	return nib

func _pages():
	var nib := _pen_tip()
	for page in pages:
		var t := clampf((tick-page.when)/28, 0, 1)
		var u := 1.0 - (1.0-t)*(1.0-t)
		var turn := .22*sin(page.at.x*.3)
		var elbow := page.at.lerp(nib,.43) + Vector2(121+turn*150, -244)
		var p := page.at.lerp(elbow,u).lerp(elbow.lerp(nib,u),u)
		var size := (1.0-smoothstep(.07,.93,t)) * (.86-.46*u)
		if size < .005:continue
		_glow(p,182*size,232*size,FIRE,.87)
		draw_set_transform(p,turn + t*.96,Vector2(size*maxf(.09,absf(cos(t*4))), size))
		draw_rect(Rect2(-82,-113,164,226),Color("501d27"))
		draw_rect(Rect2(-82,-113,164,226),GOLD,false,6,true)
		if page.face != null:
			draw_texture_rect(page.face,Rect2(-74,-99,148,113),false,Color(1,1.0-.41*t,1.0-.65*t))
		else:Silk.note(self,Vector2(0,-38),49,GOLD,0,.95)
		for i in 3:
			draw_line(Vector2(-56,42+16*i), Vector2(56-i*12,42+16*i),GOLD,6,true)
		draw_set_transform(Vector2.ZERO)
		for i in 8:
			var z := fposmod(.061*tick + i*.314,1)
			var at := p + Vector2(148*(i/7.0-.5),-91-113*z)*size
			Silk.streak(self,at,at+Vector2(-24*sin(tick+i),-76*size),8.8*size,LEMON,1.0-z)

func _summon():
	var wake := _band(8,28,42,64)
	if wake < .01:return
	var nib := _pen_tip()
	var above := origin.lerp(focus,.55)
	above.y = clampf(focus.y-353,182,270)
	var elbow := Vector2(nib.x+23, above.y-154)
	for i in 5:
		var prev := nib
		var t0 := clampf((tick-15-i*2.3)/25.0,0,1)
		for j in range(1,19):
			var u := j / 18.0 * t0
			var y := (i-2.0)*31.0*sin(PI*u) + 12*sin(10*u-tick*.44+i)*u
			var pt := nib.lerp(elbow,u).lerp(elbow.lerp(above,u),u) + Vector2(0,y)
			var a := wake*(.22+.57*fposmod(tick*.078-u+i*.11,1.0))
			draw_line(prev,pt,Color(GOLD if i%2 else FIRE,a),2.4,true)
			prev = pt
		Silk.glimmer(self,prev,GOLD,1.1,wake)
	_glow(nib,97,88,FIRE,wake*.77)
	_glow(nib,37,31,LEMON,wake*.84)

func _draw():
	var dusk := _band(1,38,117,154)
	var center := origin.lerp(focus,.60)
	var lift := _band(10,35,116,150)
	# Darken the battlefield in place. The combat UI keeps its own canvas.
	draw_rect(Rect2(center-Vector2(3200,1700),Vector2(6400,3400)),Color(COAL,dusk*.22))
	_glow(center-Vector2(0,247),789,364,COAL,lift*.88)
	_glow(focus,491,222,FIRE,power*.23)
	_glow(origin,224,266,GOLD,lift*.085)
	for j in 26:
		var q := fposmod(tick*.009+j*.382,1)
		var where := center+Vector2(683*sin(j*11.67)+48*sin(q*3.0+j),145-609*q)
		_glow(where,163,107,CRIMSON if j%4==0 else COAL,lift*.31*sin(q*PI),j*.23)
	_summon()
	if not pages.is_empty():_pages()
	_dragon()
	for mark in hits:_impact(mark)
	for j in 75:
		var x := sin(j*5.14)*751.0
		var phase := fposmod(j*.137+tick*(.006+.003*cos(j*23.1)),1.0)
		var pt := center+Vector2(x+sin(j*3+phase*8)*24,176-695*phase)
		var d := Vector2(5*cos(j*3+phase*8),-6-j%7)
		var opacity := dusk*sin(phase*PI)*(.72+.23*cos(tick*.27+j))
		Silk.streak(self,pt-d,pt,1.4+j%3,FIRE if j%4 else GOLD,opacity)
