extends TextureRect
## Four movements of the recital. The combat room and the stage have
## independent lifetimes. No gameplay calls, tweens or global subscriptions.
const Atrium := preload("res://Pippi/scenes/act4/recital_atrium.gdshader")
const Instrument := preload("res://Pippi/scenes/act4/recital_organ.gd")
const SOURCE := Vector2(1672.0, 941.0)
const GOLD := [Color("ffd39d"), Color("a8f5ff"), Color("ffe39a"), Color("ffbb91")]
const GLASS := [Color("ff8297"), Color("709cff"), Color("ff9c52"), Color("ff364e")]
const SCORE := [Vector4(1,0,0,0), Vector4(0,1,0,0), Vector4(0,0,1,0), Vector4(0,0,0,1)]
const RATE := [1.42, 1.94, 1.62, 2.14]

var lamp := ShaderMaterial.new()
var pipe := Instrument.new()
var actor: Node
var _poll := 0.0
var _room: Node
var generation := -1
var beats := 0
var contacts := 0
var phase := 0
var motion := ""
var t := 0.0
var phasor := 0.0
var rotor := 0.0
var tempo := 1.42
var spin := 0.0
var blow := 0.0
var tremor := 0.0
var wind := 0.0
var curtain := 0.0
var rose := 0.0
var coda := 0.0
var wave_age := 3.0
var from_right := false
var _silence := false
var _last_tick := -10.0
var weights: Vector4 = SCORE[0]
var key: Color = GOLD[0]
var glass: Color = GLASS[0]

func _ready() -> void:
	# BaseLib's Layer_00 is a zero-size centre marker; its offset includes
	# horizontal parallax. Never compute coverage from that container's size.
	stretch_mode = TextureRect.STRETCH_SCALE
	lamp.shader = Atrium
	material = lamp
	pipe.name = "Organ"
	add_child(pipe)
	reframe()
	get_viewport().size_changed.connect(reframe)
	_room = find_parent("CombatSceneContainer")
	if not _room:
		_room = get_parent()
	_follow(0.0)
	_publish()

func reframe() -> void:
	var v := get_viewport_rect().size
	var k := maxf((v.x + 152.0) / SOURCE.x, (v.y + 80.0) / SOURCE.y)
	size = SOURCE * k
	# Keep 76 px either side for the room's parallax and combat shake.
	position = -size * 0.5 + Vector2(0, 12)
	pipe.scale = Vector2.ONE * k

func _follow(dt: float) -> void:
	if not is_instance_valid(actor):
		_poll -= dt
		if _poll > 0.0 or coda > 0.0 or not is_instance_valid(_room):
			return
		_poll = 0.25
		var found := _room.find_child("PpyPerformance", true, false)
		if not found or not found.has_method("begin_move") or found.get("_phase") == null:
			return
		actor = found
		generation = -1
		beats = int(actor.get("_beats"))
		contacts = int(actor.get("_contacts"))
	phase = clampi(int(actor.get("_phase")), 0, 3)
	var g := int(actor.get("_generation"))
	if g != generation:
		generation = g
		motion = str(actor.get("_move"))
		if motion in ["fall", "escape"]:
			_silence = true
			if motion == "escape":
				coda = 0.001
		elif motion == "rise":
			_silence = false
			rose = 1.0
			phasor = floorf(phasor)
		elif motion in ["timing", "boost", "spin", "spin_bonus", "shell", "transfer", "unban", "clear"]:
			blow = maxf(blow, 0.42)
	var b := int(actor.get("_beats"))
	if b != beats:
		beats = b
		var strong := motion in ["drop", "collapse", "orbit"]
		blow = maxf(blow, 1.0 if strong else (0.38 if motion == "stream" else 0.69))
		# Distribute repeated keystrokes across the ranks, not full screen.
		pipe.strike(beats, strong)
	var n := int(actor.get("_contacts"))
	if n != contacts:
		contacts = n
		if wave_age > 0.24:
			wave_age = 0.0
			from_right = true
		tremor = maxf(tremor, 0.38 if motion == "stream" else 0.92)
	elif str(actor.get("_move")) == "recoil" and float(actor.get("_impulse")) > 2.6 and wave_age > 0.30:
		tremor = maxf(tremor, 0.45)
		wave_age = 0.0
		from_right = false
	var fx: Node = actor.get("_fx")
	var spinning := phase == 2 and is_instance_valid(fx) and bool(fx.get("_spin"))
	if spinning and float(fx.get("_tick")) != _last_tick:
		_last_tick = float(fx.get("_tick"))
		blow = maxf(blow, 0.49)
	var target := 0.0
	if spinning:
		target = minf(1.0, 0.46 + 0.09 * float(fx.get("_turns")) + 0.07 * float(fx.get("_bank")))
	spin = lerpf(spin, target, 1.0 - exp(-4.0 * dt))
	var charging := bool(actor.get("_lead")) and motion in ["drop", "orbit", "collapse"]
	wind = lerpf(wind, 1.0 if charging else 0.0, 1.0 - exp(-dt * (5.0 if charging else 14.0)))

func _process(delta: float) -> void:
	var dt := minf(delta, 0.12)
	t += dt
	_follow(dt)
	if coda > 0.0:
		coda = minf(1.0, coda + dt * 0.54)
	var index := 0 if coda > 0 else phase
	var blend := 1.0 - exp(-dt * (1.55 if coda > 0 else 3.25))
	weights = weights.lerp(SCORE[index], blend)
	key = key.lerp(GOLD[index], blend)
	glass = glass.lerp(GLASS[index], blend)
	tempo = lerpf(tempo, RATE[index], blend)
	curtain = move_toward(curtain, 1.0 if _silence else 0.0, dt * (1.45 if _silence else 1.14))
	phasor += dt * (tempo + 0.28 * spin) * (1.0 - 0.78 * curtain)
	rotor += dt * (0.24 + 0.29 * weights.z + 1.65 * spin + 0.7 * wind + blow * 0.83) * (1.0 - 0.90 * curtain)
	blow *= exp(-dt * 4.1)
	tremor *= exp(-dt * 3.3)
	rose = maxf(0.0, rose - dt * 0.66)
	wave_age += dt
	_publish()
	pipe.tick(dt)

func _publish() -> void:
	lamp.set_shader_parameter("beats", Vector4(t, phasor, rotor, spin))
	lamp.set_shader_parameter("dynamics", Vector4(blow, tremor, wind, rose))
	lamp.set_shader_parameter("finish", Vector4(smoothstep(0.0,1.0,curtain), coda, minf(wave_age, 2.0), 1.0 if from_right else -1.0))
	lamp.set_shader_parameter("movement", weights)
	lamp.set_shader_parameter("ivory", key)
	lamp.set_shader_parameter("enamel", glass)

