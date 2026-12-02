extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const INK := Color("#372944")
const PAPER := Color("#ffe6bb")
const ICE := Color("#9fe5e2")
const VIOLET := Color("#b49cde")
const ROSE := Color("#ed9eb0")


static func stack(canvas: Node2D, floor: Vector2, drops: Array[float], a: float) -> void:
	if drops.is_empty():
		return
	var base := floor + Vector2(86, -7)
	var shadow := PackedVector2Array()
	for i in range(33):
		shadow.append(base + Vector2.from_angle(TAU * i / 33.0) * Vector2(45, 12))
	canvas.draw_colored_polygon(shadow, Color(INK, a * 0.57))
	for i in range(drops.size()):
		var borne := drops[i]
		var x := base + Vector2(0, -14 * i - 19.0 * (1.0 - borne))
		var width := 42.0 - i * 3.4
		var tilt := 0.13 * (1.0 - borne)
		var upper := PackedVector2Array()
		var rim := PackedVector2Array()
		for j in range(35):
			var span := Vector2.from_angle(TAU * j / 35.0) * Vector2(width, 9 - i * 0.5)
			upper.append(x + span.rotated(tilt))
			if posmod(j, 35) < 18:
				rim.append(x + span.rotated(tilt) + Vector2(0, 7))
		canvas.draw_colored_polygon(upper, Color(ICE.lerp(VIOLET, i * 0.16).darkened(0.35), a * 0.90))
		canvas.draw_polyline(rim, Color(INK, a * 0.75), 5.0, true)
		upper.append(upper[0])
		canvas.draw_polyline(upper, Color(ICE.lightened(0.18 + i * 0.08), a * 0.91), 2.35, true)
		var center := x + Vector2(3, -2)
		canvas.draw_line(center - Vector2(10, 0), center + Vector2(11, 0), Color(PAPER, a * 0.72), 1.7, true)


static func pen_block(canvas: Node2D, tip: Vector2, direction: float, t: float, a: float) -> void:
	var outer := PackedVector2Array()
	for i in range(11):
		var turn := -1.30 + i * 2.35 / 10.0
		outer.append(tip + Vector2.from_angle(turn) * Vector2(13.0 + 17 * t, 17 + 34 * t))
	canvas.draw_polyline(outer, Color(ICE, a * 0.39), 8.9, true)
	canvas.draw_polyline(outer, Color(PAPER, a * 0.97), 2.9, true)
	for i in range(3):
		var angle := direction + (i - 1) * 0.41
		var at := tip + Vector2.from_angle(angle) * (10 + 27 * t)
		Pigment.tapered_line(canvas, at, at + Vector2.from_angle(angle) * (12 + 18 * t), 3.0, Color(PAPER, a * 0.87))


static func receipt(canvas: Node2D, hand: Vector2, t: float, a: float) -> void:
	var fold := smoothstep(0.04, 0.69, t)
	canvas.draw_set_transform(hand + Vector2(9 + 11 * t, -25 - 12 * t), -0.24 + 0.17 * fold)
	var stub := PackedVector2Array([Vector2(-11, -15), Vector2(11, -15), Vector2(13, -3),
		Vector2(10, 2), Vector2(13, 6), Vector2(11, 15), Vector2(-12, 12), Vector2(-12, 3),
		Vector2(-9, -2), Vector2(-13, -5)])
	canvas.draw_colored_polygon(stub, Color(PAPER, a * 0.98))
	stub.append(stub[0])
	canvas.draw_polyline(stub, Color(INK, a), 1.55, true)
	canvas.draw_line(Vector2(-7, -2), Vector2(8, -2), Color(ROSE, a), 2.8, true)
	for i in range(3):
		var score := Vector2(-6 + 6 * i, 6)
		canvas.draw_line(score, score + Vector2(0, -3 - 1.8 * i), Color(INK, a * 0.81), 1.6, true)
	canvas.draw_set_transform(Vector2.ZERO)


static func bookmark(canvas: Node2D, hand: Vector2, t: float, a: float) -> void:
	var emit := smoothstep(0.19, 0.73, t)
	var lead := hand + Vector2(7, -3)
	var trail := hand + Vector2(39 + 16 * emit, 11 - emit * 20)
	var curl := PackedVector2Array([lead + Vector2(-4, -4), hand + Vector2(28, -19), trail + Vector2(8, -6),
		trail + Vector2(2, 0), trail + Vector2(7, 7), hand + Vector2(29, -5), lead + Vector2(-4, 4)])
	canvas.draw_colored_polygon(curl, Color("#b34668", a * 0.94))
	curl.append(curl[0])
	canvas.draw_polyline(curl, Color(INK, a), 1.8, true)
	canvas.draw_line(curl[0], curl[1], Color(ROSE, a), 1.9, true)


static func strike_ring(canvas: Node2D, point: Vector2, t: float, a: float) -> void:
	var travel := smoothstep(0.0, 0.9, t)
	var radius := 8.0 + 52.0 * travel
	var rim := PackedVector2Array()
	for i in range(29):
		var angle := -2.67 + i * 2.8 / 28.0
		rim.append(point + Vector2.from_angle(angle) * Vector2(radius, radius * 0.82))
	canvas.draw_polyline(rim, Color(ICE, a * 0.37), 10.0 * (1 - 0.55 * t), true)
	canvas.draw_polyline(rim, Color(ICE.lerp(PAPER, 0.68), a), 3.35 * (1.0 - 0.58 * t), true)
	for i in range(4):
		var at := rim[4 + i * 7]
		Pigment.tapered_line(canvas, at, at + (at - point).normalized() * (7.0 + 11.0 * t), 2.4, Color(ICE, a * 0.84))


static func sprint(canvas: Node2D, floor: Vector2, t: float, a: float) -> void:
	var travel := smoothstep(0.0, 0.66, t)
	var at := floor + Vector2(-23 - 42 * travel, -38 - 18 * travel)
	for i in range(3):
		var lane := at + Vector2(-14 * i, -i * 48.0)
		Pigment.tapered_line(canvas, lane + Vector2(33 + 8 * i, -5), lane - Vector2(39 + 6 * i, -1),
			7.0 - i * 1.6, Color(VIOLET.lerp(PAPER, i * 0.28), a * (0.79 - 0.17 * i)))
	Pigment.stamp(canvas, Pigment.Brush.DUST, floor + Vector2(-32, -8), Vector2(132, 41),
		Color(VIOLET, a * 0.72), 0.07)


static func cold_drink(canvas: Node2D, held: Vector2, a: float) -> void:
	var x := held + Vector2(9, -14)
	var glass := PackedVector2Array([x + Vector2(-12, -17), x + Vector2(12, -17), x + Vector2(9, 16),
		x + Vector2(6, 20), x + Vector2(-7, 20), x + Vector2(-10, 14)])
	canvas.draw_colored_polygon(glass, Color("#d0f4e8", a * 0.83))
	glass.append(glass[0])
	canvas.draw_polyline(glass, Color(INK, a * 0.97), 1.75, true)
	var citrus := PackedVector2Array([x + Vector2(-10, -8), x + Vector2(10, -8), x + Vector2(8, 15),
		x + Vector2(4, 18), x + Vector2(-6, 17)])
	canvas.draw_colored_polygon(citrus, Color("#e6a56e", a * 0.98))
	canvas.draw_polyline(PackedVector2Array([x + Vector2(2, 2), x + Vector2(6, -25),
		x + Vector2(12, -30)]), Color(ROSE, 0.96 * a), 2.7, true)
	canvas.draw_line(x + Vector2(-6, -12), x + Vector2(-6, 13), Color(PAPER, a * 0.94), 1.6, true)
	canvas.draw_arc(x + Vector2(8, -11), 6.4, -2.69, 1.12, 13, Color(PAPER, a * 0.81), 1.9, true)


static func community(canvas: Node2D, hand: Vector2, reach: float, a: float) -> void:
	var at := hand + Vector2(22, -9)
	for i in range(2):
		var hue := ROSE if i == 0 else VIOLET
		var gather := 1.0 - reach
		var x := at + Vector2((-1.0 + 2.0 * i) * (3.0 + 21.0 * gather), -4.0 - 8 * i * gather)
		var petal := PackedVector2Array([x + Vector2(-8, 5), x + Vector2(-12, -5),
			x + Vector2(-4, -13), x + Vector2(5, -11), x + Vector2(10, -3), x + Vector2(5, 6)])
		canvas.draw_colored_polygon(petal, Color(hue, a * 0.86))
		canvas.draw_line(petal[2], petal[5], Color(PAPER, a * 0.92), 1.65, true)
