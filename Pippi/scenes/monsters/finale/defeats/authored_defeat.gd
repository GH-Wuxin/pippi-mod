extends Node2D

const PATH := "res://Pippi/scenes/monsters/finale/defeats/"

var _clip: Node2D
var _player: AnimationPlayer
var _sprite: AnimatedSprite2D
var _guard: bool
var _animation: StringName
var _length: float
var _idle_clock: float
var _shadow_width := 68.0

static func for_species(species: String, track: GDScript = null) -> Node2D:
	var view := new()
	if view._configure(species, track):
		return view
	view.free()
	return null

func _configure(species: String, track: GDScript) -> bool:
	name = "AuthoredDefeat"
	hide()
	if species in ["guardd", "guardf", "guardj", "guardk"]:
		var guard: Node2D = load(PATH + "guards/DeathRig.gd").new()
		guard.lane = "dfjk".find(species.right(1))
		guard.scale = Vector2.ONE * 0.53
		_clip = guard
		_guard = true
		_length = 2.48
	else:
		match species:
			"mage":
				_use_animation(PATH + "mage/OffsetMageDeath.tscn", &"death", Vector2(202, 413), 0.724)
			"ryuta":
				_use_animation(PATH + "ryuta/RyutaDefeat.tscn", &"Defeat", Vector2(642, 585), 0.92)
			"short", "long":
				_sprite = (load(PATH + "notes/" + species + ".tscn") as PackedScene).instantiate()
				_clip = _sprite
				_length = float(_sprite.sprite_frames.get_frame_count(&"defeat") - 1) / _sprite.sprite_frames.get_animation_speed(&"defeat")
			"taiko":
				if track == null: track = load(PATH + "taiko/draw_track.gd")
				_clip = track.new()
				_length = 5.3
				_shadow_width = 0.0
			_:
				return false
	add_child(_clip)
	return true

func _use_animation(path: String, animation: StringName, ground: Vector2, size: float) -> void:
	_clip = (load(path) as PackedScene).instantiate()
	_clip.scale = Vector2.ONE * size
	_clip.position = -ground * size
	_player = _clip.get_node("AnimationPlayer")
	_player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
	_animation = animation
	_length = _player.get_animation(_animation).length
	_shadow_width = 105.0

func begin(idle_clock: float) -> void:
	_idle_clock = idle_clock
	if _clip.has_method("take_pose"):
		_clip.take_pose(get_parent().get_node_or_null("LiveBattleRig"))
	if _player != null:
		_player.play(_animation)
	show()
	sample(0.0)

func sample(age: float) -> bool:
	var time := minf(age, _length)
	if _player != null:
		_player.seek(time, true)
	elif _sprite != null:
		_sprite.frame = mini(int(time * _sprite.sprite_frames.get_animation_speed(&"defeat") + 0.001),
			_sprite.sprite_frames.get_frame_count(&"defeat") - 1)
	elif _guard:
		_clip.call("sample", time, _idle_clock)
	else:
		_clip.call("sample", time)
	return age >= _length

func _draw() -> void:
	if _shadow_width <= 0.0:
		return
	draw_set_transform(Vector2(0, 1), 0.0, Vector2(_shadow_width, 10))
	draw_circle(Vector2.ZERO, 1.0, Color(0, 0, 0, 0.33))
