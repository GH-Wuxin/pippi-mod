extends Node2D

const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")

const RELEASE_TIME := 0.39

var _lit := false
var _reserved := false
var _presence := 0.0
var _release := RELEASE_TIME


func hold(enabled: bool) -> void:
	_lit = enabled


func reserve() -> void:
	_reserved = true


func fire() -> void:
	_reserved = false
	_release = 0.0


func finish_series() -> void:
	_reserved = false


func follow(anchor: Vector2, angle: float, delta: float, alive: bool) -> void:
	position = anchor
	rotation = angle
	var show_switch := alive and (_lit or _reserved)
	_presence = move_toward(_presence, 1.0 if show_switch else 0.0, delta * (10.0 if show_switch else 12.0))
	_release = minf(RELEASE_TIME, _release + delta)
	visible = alive and (_presence > 0.003 or _release < RELEASE_TIME)
	if visible:
		queue_redraw()


func _draw() -> void:
	var wake := 1.0 - smoothstep(0.0, RELEASE_TIME, _release)
	var press := sin(PI * minf(_release / 0.14, 1.0)) if wake > 0.0 else 0.0
	Art.stamp(self, &"Doubletap", Vector2(4, -4 + 4.0 * press), Vector2(48, 32),
		-0.22, _presence * (0.82 if _reserved else 0.94))
	if wake > 0.0:
		var motion := 1.0 - wake
		Art.stamp(self, &"Doubletap", Vector2(12, -7) + Vector2(45, -18) * motion,
			Vector2(67, 49) * (0.57 + motion * 0.67), -0.18 - motion * 0.30,
			smoothstep(0.0, 0.06, _release) * wake)
