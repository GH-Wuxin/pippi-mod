extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")


var _body: Node2D
var _raised := 0.0
var _tap_age := 1.0
var _tap_index := -1
var _total := 0
var _stowing := false
var _pad := Vector2.ZERO


func open(body: Node2D, total: int) -> void:
	_body = body
	_total = total
	_pad = body.call("tablet_pad", 0)


func tap(index: int) -> void:
	_tap_index = index
	_tap_age = 0.0


func stow() -> void:
	_stowing = true


func is_open() -> bool:
	return not _stowing


func _process(delta: float) -> void:
	_tap_age += delta
	if _stowing and _tap_age > 0.18:
		_raised = move_toward(_raised, 0.0, delta * 5.6)
		if _raised <= 0.0:
			queue_free()
			return
	else:
		_raised = move_toward(_raised, 1.0, delta * 8.0)
	var index := maxi(0, _tap_index)
	var home: Vector2 = _body.call("tablet_pad", index)
	var touching: int = _body.call("striking_key")
	var fingertip: Vector2 = _body.call("action_hand_position")
	if touching == index % 2 and _tap_age < 0.18:
		_pad = to_local(fingertip)
	else:
		_pad = _pad.lerp(home, 1.0 - exp(-delta * 28.0))
	queue_redraw()


func _draw() -> void:
	var alpha := smoothstep(0.0, 0.74, _raised)
	var press := smoothstep(0.0, 0.036, _tap_age) * (1.0 - smoothstep(0.09, 0.28, _tap_age))
	var pad := _pad + Vector2(0, 26.0 * (1.0 - _raised))
	var plate := pad + Vector2(24.0, 0.0)
	Art.stamp(self, &"TouchTablet", plate, Vector2(122, 101), -0.12 + 0.20 * (1.0 - _raised), alpha)
	Art.stamp(self, &"TouchDeviceMod", pad, Vector2(40, 29) * (0.68 + press * 0.67),
		-0.22 - press * 0.40, alpha * (0.51 + press * 0.44))
	if _tap_index + 1 < _total:
		Art.stamp(self, &"ApproachSnare", pad + Vector2(30, -11), Vector2(30, 20), 0.18, alpha * 0.59)
	if press > 0.01:
		Art.stamp(self, &"PowerGlint", pad + Vector2(15, -8) * press, Vector2(26, 23), press, alpha * press)
