extends Node2D

const NET := preload("res://Pippi/images/vfx/deck/no_fail_net.png")
const Art := preload("res://Pippi/scenes/vfx/pippi_deck_textures.gd")
const PANELS := 24

var _back := Node2D.new()
var _enabled := false
var _open := 0.0
var _caught := 1.0
var _clock := 0.0
var _center := Vector2.ZERO
var _lean := 0.0


func _ready() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_back.z_index = -2
	_back.draw.connect(_draw_back)
	add_child(_back)


func set_protection(enabled: bool) -> void:
	_enabled = enabled


func pull_taut() -> void:
	_caught = 0.0


func track(head: Vector2, floor_point: Vector2, delta: float) -> void:
	if not _enabled and _open <= 0.0:
		return
	_clock += delta
	_open = move_toward(_open, 1.0 if _enabled else 0.0, delta * (4.1 if _enabled else 3.6))
	_caught = minf(1.0, _caught + delta)
	# The two hooks follow her weight shift. Only the net yields under load.
	var weight := clampf(head.x - floor_point.x, -80.0, 80.0)
	_lean = lerpf(_lean, weight, 1.0 - exp(-12.0 * delta))
	_center = floor_point + Vector2(_lean * 0.42, -26.0)
	queue_redraw()
	_back.queue_redraw()


func _draw_back() -> void:
	_weave(_back, true)


func _draw() -> void:
	_weave(self, false)


func _weave(canvas: Node2D, back: bool) -> void:
	if _open <= 0.001:
		return
	var opening := smoothstep(0.0, 1.0, _open)
	var lift := smoothstep(0.0, 0.085, _caught) * (1.0 - smoothstep(0.20, 0.72, _caught))
	var spring := sin(18.0 * _caught) * exp(-4.9 * _caught) if _caught < 1.0 else 0.0
	var width := (155.0 + lift * 70.0 - spring * 12.0) * (0.26 + opening * 0.74)
	var height := 99.0 + lift * 62.0
	var center := _center + Vector2(0.0, 7.0 * (1.0 - opening) - lift * 30.0)
	var opacity := opening * (0.91 + 0.09 * lift) * (0.93 if back else 1.0)
	var color := Color(1.0 + lift * 0.32, 1.0 + lift * 0.26, 1.0 + lift * 0.12, opacity)
	var colors := PackedColorArray([color])
	var prior := PackedVector2Array()
	var prior_uv := PackedVector2Array()
	for i in range(PANELS + 1):
		var u := float(i) / PANELS
		var x := u * 2.0 - 1.0
		var middle := 1.0 - x * x
		# The back cord passes behind the ankles. The pink rim stays in front.
		# Both passes share the same boundary, including during the rebound.
		var seam := 0.36 + 0.26 * middle
		var v0 := 0.20 if back else seam
		var v1 := seam if back else 0.83
		var wave := sin(_clock * 3.1 - 2.9 * x) * 1.4
		var sag := middle * (wave + 20.0 * spring + 5.0 * lift)
		var hook := x * _lean * 0.07 - 6.0 * (1.0 - middle) * sin(opening * PI)
		var anchor := center + Vector2(x * width * 0.5, sag + hook)
		var column := PackedVector2Array([anchor + Vector2(0, (v0 - 0.53) * height),
			anchor + Vector2(0, (v1 - 0.53) * height)])
		var uv := PackedVector2Array([Vector2(u, v0), Vector2(u, v1)])
		if i > 0:
			canvas.draw_polygon(PackedVector2Array([prior[0], column[0], column[1], prior[1]]),
				colors, PackedVector2Array([prior_uv[0], uv[0], uv[1], prior_uv[1]]), NET)
		prior = column
		prior_uv = uv
	if back or lift < 0.005:
		return
	for side in [-1.0, 1.0]:
		var hook_at := center + Vector2(side * width * 0.45, -height * 0.23 + side * _lean * 0.07)
		var flash := lift * (1.0 - smoothstep(0.12, 0.49, _caught))
		Art.stamp(canvas, &"PowerGlint", hook_at, Vector2(62, 48), _caught * side * 2.0, flash)
		for i in range(3):
			var velocity := Vector2(side * (41 + i * 58), -163 + i * 21)
			var at := hook_at + velocity * _caught + Vector2(0, 320 * _caught * _caught)
			Art.stamp(canvas, &"WarmFragment", at, Vector2(12, 16), i + _caught * 6.0, lift)
