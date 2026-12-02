extends RefCounted

const CINEMA := Color("#4d4978")
const INK := Color("#322b49")
const LILAC := Color("#c5aef1")
const LIME := Color("#c8eba5")
const PEACH := Color("#f7b487")
const AMBER := Color("#d99159")
const PAPER := Color("#ffebbc")


static func rewind_player(canvas: Node2D, p: Vector2, rewind: float, ready: float, a: float) -> void:
	var lid := _panel(canvas, p, Vector2(32, 14), CINEMA, LILAC, a)
	var phase := PI * rewind
	for i in range(2):
		var hub := p + Vector2(-17 + i * 33, -5 - i * 2)
		canvas.draw_circle(hub, 8.8, Color(INK, a), true, -1.0, true)
		canvas.draw_arc(hub, 7.8, 0, TAU, 24, Color(LILAC, a * 0.82), 1.15, true)
		for arm in range(3):
			var ray := Vector2.from_angle(float(arm) * TAU / 3.0 - phase * (1.0 + i * 0.38))
			canvas.draw_line(hub + ray * 2.0, hub + ray * 6.4, Color(PAPER, a * (0.64 + ready * 0.22)), 1.5, true)
	canvas.draw_line(lid[0] + Vector2(10, 6), lid[1] + Vector2(-11, 5), Color(LILAC, a * 0.70), 1.4, true)


static func easy_case(canvas: Node2D, p: Vector2, t: float, selection: float, a: float) -> void:
	_panel(canvas, p + Vector2(4, 6), Vector2(25, 10), Color("#66886e"), LIME, a)
	var tilt := smoothstep(0.12, 0.79, t) * (1.0 - 0.73 * selection)
	var glass := _panel(canvas, p + Vector2(2, -2 - 19 * tilt), Vector2(23, 8), Color("#385d51"), LIME, a)
	canvas.draw_line(glass[0] + Vector2(13, 6), glass[1] + Vector2(-9, 5), Color(PAPER, a * 0.58), 1.5, true)
	canvas.draw_circle(p + Vector2(18, 4), 2.2, Color(PAPER.lerp(LIME, 1.0 - selection), a), true, -1.0, true)


static func tab_folder(canvas: Node2D, p: Vector2, open: float, a: float) -> void:
	var spine := p + Vector2(3, 4)
	_panel(canvas, spine + Vector2(7, 9), Vector2(27, 18), Color("#5f684b"), PEACH, a)
	for layer in range(3):
		var page := spine + Vector2(6 + layer * 6.5, 3 - (layer + 1) * 4.0 * open)
		var color := PAPER.lerp(LIME, layer * 0.25)
		_panel(canvas, page, Vector2(19, 13), Color(INK).lerp(color, 0.68), color, a)
	_panel(canvas, spine + Vector2(9, 13), Vector2(27, 9), Color("#43444e"), LIME, a)
	canvas.draw_rect(Rect2(spine + Vector2(16, 6), Vector2(9, 8)), Color(LIME, a))


static func skip_reflection(canvas: Node2D, p: Vector2, t: float, a: float) -> void:
	var u := smoothstep(0.08, 0.79, t)
	var window := a * sin(PI * u)
	var past := p + Vector2(-26 + u * 74, 16 - 8 * u)
	for i in range(4):
		var edge := past + Vector2(i * 11, -i * 4.2)
		var width := 17.0 + u * 15.0 - i * 2
		canvas.draw_line(edge - Vector2(width * 0.7, 0), edge + Vector2(width, 0),
			Color(PEACH.lerp(LILAC, i * 0.20), window * (0.92 - 0.18 * i)), 1.75, true)
	var flare := past + Vector2(26, -26)
	var sparks := PackedVector2Array([flare + Vector2(-6, 0), flare, flare + Vector2(0, -6),
		flare, flare + Vector2(7, -1), flare, flare + Vector2(0, 7)])
	canvas.draw_polyline(sparks, Color(PAPER, window), 1.54, true)


static func fire(canvas: Node2D, p: Vector2, age: float, a: float) -> void:
	for log: float in [-1.0, 1.0]:
		canvas.draw_line(p + Vector2(-17, 4 * log), p + Vector2(18, -4 * log),
			Color(INK, a), 7.8, true)
		canvas.draw_line(p + Vector2(-15, 4 * log - 2), p + Vector2(17, -4 * log - 2),
			Color(AMBER.darkened(0.50), a), 2.7, true)
	var wind := sin(age * 12.3) * 4.5
	var rise := 26.0 + sin(age * 15.7) * 4.0
	var orange := PackedVector2Array([p + Vector2(-14, 0), p + Vector2(-17, -11), p + Vector2(-7, -22),
		p + Vector2(wind - 4, -rise), p + Vector2(10, -14), p + Vector2(15, -24),
		p + Vector2(17, -6), p + Vector2(10, 1)])
	canvas.draw_colored_polygon(orange, Color(AMBER, a * 0.93))
	var bright := PackedVector2Array([p + Vector2(-7, -2), p + Vector2(-9, -9), p + Vector2(wind * 0.54, -rise * 0.74),
		p + Vector2(8, -8), p + Vector2(6, -1)])
	canvas.draw_colored_polygon(bright, Color(PEACH.lerp(PAPER, 0.5), a * 0.89))
	for i in range(2):
		var drift := fposmod(age * 1.7 - i * 0.47, 1.0)
		var spot := p + Vector2(5 + 10 * drift + i * 3, -rise - 23 * drift)
		canvas.draw_circle(spot, 1.9 - drift, Color(PAPER, a * sin(PI * drift)), true, -1.0, true)


static func _panel(canvas: Node2D, p: Vector2, size: Vector2, face: Color, rim: Color, a: float) -> PackedVector2Array:
	var corners := PackedVector2Array([p + Vector2(-size.x, -size.y * 0.6), p + Vector2(size.x - 4.0, -size.y),
		p + Vector2(size.x + 4.0, -size.y * 0.15), p + Vector2(size.x - 2, size.y * 0.66),
		p + Vector2(-size.x + 4.0, size.y), p + Vector2(-size.x, -size.y * 0.6)])
	canvas.draw_colored_polygon(corners, Color(face, a))
	canvas.draw_polyline(corners, Color(rim, a * 0.91), 1.45, true)
	return corners
