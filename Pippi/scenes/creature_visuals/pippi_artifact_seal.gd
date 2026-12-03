extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")

const SETTLE := 0.46
const BRASS := Color("#efbf78")
const SILVER := Color("#fff2c8")
const DEEP := Color("#49314a")

var _charges := 0
var _presence := 0.0
var _open := SETTLE
var _chip := SETTLE
var _from_lock := false


func apply(charges: int, added: bool, spent: bool, from_lock := false) -> void:
	_charges = charges
	if added:
		_open = 0.0
		_from_lock = from_lock
	if spent:
		_chip = 0.0


func follow(at: Vector2, tilt: float, delta: float, alive: bool) -> void:
	position = at
	rotation = tilt
	_presence = move_toward(_presence, 1.0 if _charges > 0 else 0.0, delta * 8.0)
	_open = minf(SETTLE, _open + delta)
	_chip = minf(SETTLE, _chip + delta)
	visible = alive and (_presence > 0.003 or _chip < SETTLE)
	if visible:
		queue_redraw()


func _draw() -> void:
	if _presence > 0.003:
		if _from_lock:
			_fastened_sight()
		else:
			var land := smoothstep(0.0, 0.23, _open)
			for i in range(clampi(_charges, 1, 3) - 1, -1, -1):
				var at := Vector2(-5.0 * i, 5.0 * i)
				Art.stamp(self, &"AimLock", at, Vector2(33, 35) * (1.31 - 0.31 * land),
					0.54 * (1.0 - land), _presence * (1.0 - i * 0.16))
	if _chip < SETTLE:
		var t := _chip / SETTLE
		var alpha := 1.0 - smoothstep(0.16, 1.0, t)
		for i in range(5):
			var angle := -0.79 + i * 0.43
			var at := Vector2.from_angle(angle) * (7.0 + (24.0 + 4 * i) * ease(t, 0.45)) + Vector2(0, 10.0 * t * t)
			Art.stamp(self, &"WarmFragment", at, Vector2(13, 10) * (1.0 - 0.56 * t), angle + i * t, alpha)


func _fastened_sight() -> void:
	var t := smoothstep(0.025, 0.36, _open)
	var light := smoothstep(0.15, 0.29, _open) * (1.0 - smoothstep(0.30, 0.46, _open))
	var radius := lerpf(39.0, 11.7, t)
	var center := Vector2(13, -26) * (1.0 - t)
	for i in range(3):
		var angle := float(i) * TAU / 3.0 + (t - 1.0) * 1.76 - PI * 0.84
		var length := lerpf(0.49, TAU / 3.0 - 0.17, t)
		draw_arc(center, radius, angle, angle + length, 18, Color(DEEP, _presence), 5.3, true)
		draw_arc(center, radius, angle, angle + length, 18, Color(BRASS.lerp(SILVER, light), _presence), 2.45, true)
		if light > 0.02:
			var axis := Vector2.from_angle(angle + length * 0.57)
			draw_line(center + axis * (radius + 3.0), center + axis * (radius + 19.0 * light),
				Color(SILVER, light), 1.6, true)
	var lock_alpha := _presence * smoothstep(0.67, 1.0, t)
	if lock_alpha <= 0.002:
		return
	draw_circle(Vector2.ZERO, 4.6, Color(DEEP, lock_alpha), true, -1.0, true)
	draw_circle(Vector2.ZERO, 2.7, Color(SILVER, lock_alpha), true, -1.0, true)
