extends Node2D

# The front and the back share the same curve, split exactly at zero depth.
# Both canvases live under the rig so movement, scaling and fades stay local.
const STEPS := 42
const SPEED := [2.28, -1.83, 2.28]
const PHASE := [0.64, 3.84, 0.18]
const RED := Color("#ff1739")
const EMBER := Color("#ff6842")
const DARK := Color("#990529")
const HOT := Color("#ffdbb3")

var _back := Node2D.new()
var _time := 0.0
var _strength := 0.0
var _enabled := false
var _tilt := 0.0
var _pulse := 0.0
var _circle := PackedVector2Array()
var _points := PackedVector2Array()
var _glow := PackedColorArray()
var _ink := PackedColorArray()
var _core := PackedColorArray()


func attach(rig: Node2D) -> void:
	name = &"WrathThreads"
	_back.name = &"WrathThreadsBehind"
	rig.add_child(_back)
	rig.move_child(_back, 0)
	rig.add_child(self)
	_back.draw.connect(_paint.bind(_back, false))
	draw.connect(_paint.bind(self, true))
	for i in STEPS + 1:
		_circle.append(Vector2.from_angle(PI * i / STEPS))
	_points.resize(STEPS + 1)
	_glow.resize(STEPS + 1)
	_ink.resize(STEPS + 1)
	_core.resize(STEPS + 1)
	hide()
	_back.hide()


func set_active(enabled: bool) -> void:
	if enabled and not _enabled:
		if _strength <= 0.0:
			_time = 0.0
		_pulse = 1.0
	_enabled = enabled


func resting() -> bool:
	return not _enabled and _strength <= 0.0


func follow(waist: Vector2, head: Vector2, dt: float, on_stage: bool) -> void:
	_strength = move_toward(_strength, 1.0 if _enabled else 0.0, dt * (2.6 if _enabled else 3.5))
	visible = on_stage and _strength > 0.0
	_back.visible = visible
	if not visible:
		return
	_pulse = move_toward(_pulse, 0.0, dt * 1.3)
	_time += dt * (1.0 + _pulse * 1.45)
	_tilt = lerpf(_tilt, clampf((head.x - waist.x) * 0.003, -0.18, 0.18), 1.0 - exp(-dt * 10.0))
	position = waist
	_back.position = waist
	queue_redraw()
	_back.queue_redraw()


func _paint(canvas: Node2D, front: bool) -> void:
	var fade := smoothstep(0.0, 1.0, _strength)
	var depth := 1.0 if front else -1.0
	var size := 0.5 + 0.5 * fade + 0.09 * sin(_pulse * PI)
	for strand in 3:
		# Two counter-rotating paths and a finer loose filament trailing the first.
		var lower := strand == 1
		var fine := strand == 2
		var phase: float = _time * SPEED[strand] + PHASE[strand]
		var radius := (102.0 if lower else 117.0) + 4.0 * sin(phase * 0.73)
		var slope := (0.39 if lower else -0.43) + 0.13 * sin(phase * 0.66) + _tilt
		var y := (24.0 if lower else -11.0) + 6.0 * sin(phase)
		var width := (1.25 if fine else (2.25 if lower else 2.75)) * (1.0 + 0.28 * _pulse)
		var opacity := fade * (1.0 if front else 0.73) * (0.70 if fine else 1.0)
		var peak := 0.0
		var hot_index := 0
		for i in STEPS + 1:
			var p := _circle[i] * depth
			var angle := PI * i / STEPS + (0.0 if front else PI)
			var wave := sin(2.0 * angle - phase - 0.4)
			var x := p.x * (radius + 7.0 * wave) * (1.0 + 0.085 * p.y)
			var h := y + x * slope + 27.0 * p.y + wave * 9.0 + 6.5 * sin(3.0 * angle - 1.4 * phase)
			if fine:
				x += 8.0 * p.x
				h += 9.0 * cos(angle + _time) - 3.0
			_points[i] = Vector2(x, h) * size
			# A travelling glint with a long crimson tail, leaving an open gap in each arc.
			var u := fposmod((phase - angle) * (-1.0 if lower else 1.0) / TAU, 1.0)
			var tail := smoothstep(0.0, 0.045, u) * (1.0 - smoothstep(0.16, 0.83, u))
			var heat := maxf(0.0, 1.0 - absf(u - 0.055) * 9.0)
			var a := opacity * tail
			_glow[i] = Color(RED, a * 0.23)
			_ink[i] = Color(DARK.lerp(RED, 0.78 + p.y * 0.22), a)
			_core[i] = Color(RED.lerp(EMBER, 0.32).lerp(HOT, heat), a * (0.69 + heat * 0.31))
			if heat > peak:
				peak = heat
				hot_index = i
		canvas.draw_polyline_colors(_points, _glow, width * 3.3, true)
		canvas.draw_polyline_colors(_points, _ink, width, true)
		if not fine:
			canvas.draw_polyline_colors(_points, _core, 1.06, true)
			if peak > 0.55:
				var at := _points[hot_index]
				canvas.draw_circle(at, 4.3, Color(RED, opacity * 0.38), true, -1.0, true)
				canvas.draw_circle(at, 1.8, Color(HOT, opacity * peak), true, -1.0, true)
