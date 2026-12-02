extends RefCounted

const CABINET := Color("#593449")
const SHADOW := Color("#2b243d")
const PETAL := Color("#eb9b9c")
const BRASS := Color("#e8bc8c")
const PAPER := Color("#fff0cb")
const SLATE := Color("#414765")
const MINT := Color("#91d6c5")


static func warmup(canvas: Node2D, p: Vector2, press: float, a: float) -> void:
	# A spring-loaded practice key. The recorded fingertip lands on its upper plane.
	var raised := p + Vector2(0, 4.0 * press)
	_case(canvas, p + Vector2(-7, 8), 0.0, a, 0.77, CABINET, BRASS)
	_case(canvas, raised + Vector2(7, 1.0), 0.0, a, 0.53, PETAL, PAPER)
	canvas.draw_line(raised + Vector2(-3, -2), raised + Vector2(11, -4), Color(PAPER, a * 0.86), 1.6, true)
	canvas.draw_circle(p + Vector2(-30, 10), 2.9, Color(PAPER.lerp(BRASS, 1.0 - press), a), true, -1.0, true)


static func wheel(canvas: Node2D, p: Vector2, rotation: float, charged: float, a: float) -> void:
	_case(canvas, p + Vector2(0, 9), -0.16, a, 1.0, SLATE, BRASS)
	var shape := Vector2(31, 15)
	var rim := _ellipse(p, shape, -PI, PI, 48)
	canvas.draw_colored_polygon(rim, Color(SHADOW, a))
	canvas.draw_polyline(rim, Color(BRASS, a * 0.94), 2.0, true)
	canvas.draw_polyline(_ellipse(p + Vector2(1, -1), shape * 0.79, -PI, PI, 36), Color(PETAL, a * 0.68), 1.3, true)
	for i in range(12):
		var angle := rotation + TAU * i / 12.0
		var ray := Vector2.from_angle(angle) * shape
		var ink := PAPER if i == 0 else BRASS.lerp(MINT, float(i % 3) * 0.21)
		canvas.draw_line(p + ray * 0.69, p + ray * 0.92, Color(ink, a * (1.0 if i == 0 else 0.55)), 2.2, true)
	canvas.draw_circle(p, 4.0, Color(PAPER, a * 0.90), true, -1.0, true)
	for i in range(3):
		var x := p + Vector2(34 + i * 5, 9 - i * 2)
		canvas.draw_circle(x, 1.6, Color(SLATE.lerp(MINT, charged * (1.0 - i * 0.17)), a), true, -1.0, true)


static func dial_guard(canvas: Node2D, p: Vector2, t: float, a: float) -> void:
	var u := smoothstep(0.0, 0.63, t)
	var center := p + Vector2(18, -7)
	for i in range(3):
		var radius := Vector2(42 + 23 * u + i * 6, 28 + 38 * u + i * 5)
		var stop := lerpf(-0.8, 1.19, u) - 0.04 * i
		var path := _ellipse(center, radius, -1.0 - i * 0.13, stop, 28)
		canvas.draw_polyline(path, Color(SHADOW, a * 0.82), 5.4 - float(i) * 0.70, true)
		var ink := BRASS.lerp(MINT, float(i) * 0.40)
		canvas.draw_polyline(path, Color(ink, a * (0.96 - 0.18 * i)), 2.55 - float(i) * 0.28, true)
		canvas.draw_circle(path[-1], 2.0, Color(PAPER, a), true, -1.0, true)


static func album(canvas: Node2D, p: Vector2, turn: float, lit: float, a: float) -> void:
	var hinge := p + Vector2(14, -7)
	var open := smoothstep(0.03, 0.79, turn)
	for i in range(2, -1, -1):
		var layer := float(i)
		var skew := -0.10 - open * layer * 0.12
		var at := hinge + Vector2(layer * 11.0, -open * layer * 12.0)
		var face := CABINET.lerp(SLATE, i * 0.41)
		_case(canvas, at, skew, a, 0.82, face, PETAL)
		if i != 0:
			canvas.draw_line(at + Vector2(7, -8), at + Vector2(25, -11), Color(BRASS, a * 0.78), 2.9, true)
	canvas.draw_rect(Rect2(hinge + Vector2(-26, -9), Vector2(12, 14)), Color(PETAL, a * 0.68))
	canvas.draw_circle(hinge + Vector2(-20, -2), 3.3, Color(PAPER, a), true, -1.0, true)
	for j in range(12):
		var x := hinge + Vector2(-5 + j * 2.8, 1)
		var h := 2.0 + 5.0 * (0.5 + 0.5 * sin(j * 1.81)) * (0.44 + 0.56 * lit)
		var ink := BRASS.lerp(PAPER, lit) if j <= int(12.0 * lit) else PETAL
		canvas.draw_line(x - Vector2(0, h), x + Vector2(0, h), Color(ink, a * 0.86), 1.35, true)


static func _case(canvas: Node2D, p: Vector2, angle: float, a: float, size: float,
		face: Color, edge: Color) -> void:
	var sides := PackedVector2Array([Vector2(-38, 0), Vector2(-22, -15), Vector2(43, -14),
		Vector2(51, -6), Vector2(39, 11), Vector2(-32, 13)])
	for i in range(sides.size()):
		sides[i] = sides[i].rotated(angle) * size + p
	var base := sides.duplicate()
	for i in range(base.size()):
		base[i] += Vector2(0, 4 * size)
	canvas.draw_colored_polygon(base, Color(SHADOW, a))
	canvas.draw_colored_polygon(sides, Color(face, a))
	sides.append(sides[0])
	canvas.draw_polyline(sides, Color(edge, a * 0.91), 1.65, true)


static func _ellipse(at: Vector2, radius: Vector2, start: float, finish: float, steps: int) -> PackedVector2Array:
	var out := PackedVector2Array()
	for i in range(steps + 1):
		out.append(at + Vector2.from_angle(lerpf(start, finish, i / float(steps))) * radius)
	return out
