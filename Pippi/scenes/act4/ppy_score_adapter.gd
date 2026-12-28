extends "res://Pippi/scenes/act4/ppy_effects.gd"
## Keep the actor's actual key mechanism and original fall.
## Do not duplicate the spell sprites, spin gauge, or any impacts.
const Score = preload("res://Pippi/scenes/act4/ppy_score_fx.gd")
var score := Score.new()

func mount(body: Sprite2D, fingers: Node2D) -> void:
	super.mount(body, fingers)
	add_child(score)
	score.mount(body, fingers)
	if score.has_method("draw_shell_back"):
		rear.draw.connect(Callable(score, "draw_shell_back").bind(rear))

func focus_target(at: Vector2) -> void:
	if score.has_method("focus_target"):
		score.call("focus_target", at)

func start(move: String, phase: int, lead: float) -> void:
	if move in ["stream", "spin", "fall", "rise"]:
		super.start(move, phase, lead)
	else:
		_phase = phase
		_motion = move
		_lead = maxf(lead, .001)
		_since = 0.0
		_active = true
	score.start(move, phase, lead)

func update(delta: float, hand: Vector2) -> void:
	super.update(delta, hand)
	score.update(delta, hand)

func stop() -> void:
	super.stop()
	score.stop()

func impact_land() -> void:
	super.impact_land()
	score.impact_land()

func release(move: String) -> void:
	if move == "rise":
		super.release(move)
	score.release(move)

func armor(remaining: float) -> void:
	score.armor(remaining)

func recoil(blocked: bool) -> void:
	score.recoil(blocked)

func beat(move: String, index: int, total: int, hand: Vector2) -> void:
	if move == "stream" and _phase == 0:
		super.beat(move, index, total, hand)
		# Follow the physical switch travel, not the hand from the last key cel.
		score.beat(move, index, total, _origin)
	else:
		score.beat(move, index, total, hand)

func contact(move: String, at: Vector2, feet: Vector2) -> void:
	score.contact(move, at, feet)

func send(effect: String, target: Vector2, index: int, source: Vector2) -> void:
	if effect == "drain" and _clock - _drain_sound > .15:
		_drain_sound = _clock
		get_parent().emit_signal("sound", "drain")
	score.send(effect, target, index, source)

func cue(which: String, count: int) -> void:
	# The existing stage polls these as well. The score layer alone draws the disc.
	match which:
		"spin_resume":
			_spin = true
			_bank = -1
			_tick = _clock
		"spin_tick":
			_turns = count
			_tick = _clock
		"spin_bank":
			_bank = count
			_tick = _clock
		"spin_end":
			_spin = false
	score.cue(which, count)

func _draw_rear() -> void:
	score.draw_disco_lights(rear)

func _draw() -> void:
	if _pad > .001:
		_draw_pad()
