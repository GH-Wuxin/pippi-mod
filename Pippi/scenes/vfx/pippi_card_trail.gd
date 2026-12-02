extends Node2D

const LIFETIME := 0.11
const MAX_LENGTH := 108.0
const SHADOW := Color("#4f3450")
const INK := Color("#e99bb8")
const PAPER := Color("#ffecc6")
var _clock := 0.0
var _positions := PackedVector2Array()
var _births := PackedFloat32Array()


func _process(delta: float) -> void:
	_clock += delta
	var at := global_position
	if _positions.is_empty() or at.distance_squared_to(_positions[-1]) >= 2.0:
		if not _positions.is_empty() and at.distance_squared_to(_positions[-1]) > 260.0 * 260.0:
			_positions.clear()
			_births.clear()
		_positions.append(at)
		_births.append(_clock)
	while not _births.is_empty() and _clock - _births[0] > LIFETIME:
		_positions.remove_at(0)
		_births.remove_at(0)
	queue_redraw()


func _draw() -> void:
	if _positions.size() < 2:
		return
	var remaining := MAX_LENGTH
	for n in range(_positions.size() - 1, 0, -1):
		var end := to_local(_positions[n])
		var span := end - to_local(_positions[n - 1])
		var length := minf(span.length(), remaining)
		var direction := span.normalized()
		var start := end - direction * length
		remaining -= length
		var a := (1.0 - smoothstep(0.015, LIFETIME, _clock - _births[n - 1])) * smoothstep(0.0, 43.0, remaining + length)
		var side := direction.orthogonal()
		var width := 0.9 + a * 3.3
		draw_line(start, end, Color(SHADOW, a * 0.72), width + 3.2, true)
		draw_line(start, end, Color(INK, a * 0.86), width, true)
		draw_line(start + side * 1.8, end + side * 1.8, Color(PAPER, a * 0.65), 1.22, true)
		draw_circle(end, width * 0.48, Color(INK, a * 0.82), true, -1.0, true)
		if remaining <= 0.0:
			return
