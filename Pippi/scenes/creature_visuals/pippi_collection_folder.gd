extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")

var _kept := 0
var _presence := 0.0
var _open := 0.0


func hold(count: int) -> void:
	_kept = count


func resolve() -> void:
	_open = 0.49


func follow(at: Vector2, tilt: float, delta: float) -> void:
	position = at
	rotation = tilt
	_presence = move_toward(_presence, 1.0 if _kept > 0 else 0.0, delta * 8.3)
	_open = maxf(0.0, _open - delta)
	visible = _presence > 0.005 or _open > 0.0
	if visible:
		queue_redraw()


func _draw() -> void:
	var sweep := 1.0 - _open / 0.49
	var rise := sin(sweep * PI) if _open > 0.0 else 0.0
	var alpha := maxf(_presence, 0.82 * rise)
	var hinge := Vector2(48, 41) * (1.0 + 0.22 * rise)
	Art.stamp(self, &"AddToCollection", Vector2(-4, 1), hinge, -0.16 + 0.30 * rise, alpha)
	if rise > 0.01:
		for i in range(clampi(_kept, 1, 3)):
			var at := Vector2(8.0 * i + 20.0 * sweep, -9.0 - 32.0 * sweep - i * 5.0)
			Art.stamp(self, &"RetrievalCard", at, Vector2(28, 34), i * 0.53 - sweep * 0.8, rise * 0.82)
