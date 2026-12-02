extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const INK := Color("#332a40")
const PAPER := Color("#ffebbe")
const EMBER := Color("#ee9671")
const SKY := Color("#b8d3e6")
const WOOD := Color("#bc8666")
const STITCH := Color("#a65258")
const PRISM := [
	Color("#ea8d91"), Color("#e4aa7c"), Color("#edce83"),
	Color("#a9cd9b"), Color("#90bedc"), Color("#bbace1"),
]


static func bat(canvas: Node2D, hand: Vector2, rotation: float, a: float) -> void:
	canvas.draw_set_transform(hand, rotation)
	var wood := PackedVector2Array([Vector2(-8, -3), Vector2(17, -3), Vector2(46, -8),
		Vector2(60, -7), Vector2(64, -2), Vector2(61, 5), Vector2(46, 7),
		Vector2(15, 3), Vector2(-8, 3)])
	canvas.draw_colored_polygon(wood, Color(WOOD, a))
	wood.append(wood[0])
	canvas.draw_polyline(wood, Color(INK, a), 1.9, true)
	canvas.draw_line(Vector2(18, -1), Vector2(58, -5), Color(PAPER, a * 0.86), 2.1, true)
	for i in range(5):
		var x := -7.0 + i * 4.05
		canvas.draw_line(Vector2(x, -3), Vector2(x + 3, 3), Color(STITCH, a * 0.97), 1.65, true)
	canvas.draw_set_transform(Vector2.ZERO)


static func caught_ball(canvas: Node2D, from: Vector2, to: Vector2, t: float) -> void:
	var a := 1.0 - smoothstep(0.69, 1.0, t)
	var flight := smoothstep(0.03, 0.72, t)
	var same := from.distance_squared_to(to) < 2.0
	from += Vector2(-26, -25) if same else Vector2(0, -20)
	to += Vector2(23, -10) if same else Vector2(0, -9)
	var crown := from.lerp(to, 0.5) + Vector2(1, -112 if same else -90)
	Pigment.trail(canvas, from, crown, to, flight, 0.33, 7, Color(PAPER, 0.88 * a))
	var ball := Pigment.curve_point(from, crown, to, flight)
	canvas.draw_circle(ball, 7, Color(INK, a), true, -1.0, true)
	canvas.draw_circle(ball, 5.6, Color(PAPER, a), true, -1.0, true)
	var turn := t * TAU * 2.0
	for i in range(-1, 2):
		var stitch := ball + Vector2(0.9 * i * i - 1.0, i * 2.9).rotated(turn)
		var seam := Vector2(1.65, 0.52).rotated(turn)
		canvas.draw_line(stitch - seam, stitch + seam, Color(STITCH, a), 1.25, true)
	if t > 0.62:
		var strike := smoothstep(0.61, 0.74, t)
		for i in range(3):
			var point := to + Vector2(8 + 13 * strike, 0).rotated(-1.9 + 0.82 * i)
			canvas.draw_line(point, point + Vector2(3, -9).rotated(i * 0.55), Color(PAPER, a * 0.89), 2.25, true)


static func shelter(canvas: Node2D, floor: Vector2, progress: float, alpha: float, opened: bool) -> void:
	var growth := smoothstep(0.05, 0.85, progress)
	var a := alpha * (1.0 if opened else 0.42)
	var mist := Color(SKY, a * 0.32)
	for side: float in [-1.0, 1.0]:
		var origin := floor + Vector2((52.0 + side * 13.0) * side, -3)
		var top := origin + Vector2(side * (22.0 - 22.0 * growth), -111 * growth)
		if growth > 0.04:
			var middle := origin.lerp(top, 0.50) + Vector2(6, 0)
			var trunk := Color("#293b53", a * 0.81)
			Pigment.tapered_line(canvas, origin + Vector2(5, 0), middle, 22.0, trunk)
			Pigment.tapered_line(canvas, middle, top, 13.0, trunk)
			canvas.draw_polyline(PackedVector2Array([origin - Vector2(4, 0), middle - Vector2(4, 0), top]), mist, 1.85, true)
		for branch in range(3):
			var root := origin.lerp(top, 0.35 + branch * 0.19)
			var out := root + Vector2(side * (23 - branch * 10), -14 * growth)
			var tip := out + Vector2(side * (12.0 - 9 * branch), -15 * growth)
			canvas.draw_polyline(PackedVector2Array([root, out, tip]), Color(SKY, a * (0.34 + branch * 0.14)), 4.0 - branch, true)
		var rootward := origin + Vector2(30 * side * growth, 4)
		canvas.draw_line(origin, rootward, Color(INK.lerp(SKY, 0.37), a * 0.75), 3.5, true)
	Pigment.stamp(canvas, Pigment.Brush.DUST, floor + Vector2(0, -8), Vector2(164, 54),
		Color(SKY, a * 0.43), -0.06)


static func rainbow(canvas: Node2D, floor: Vector2, sweep: float, alpha: float, healed: bool) -> void:
	var center := floor + Vector2(13, -18)
	var rise := smoothstep(0.06, 0.51, sweep)
	for band in range(PRISM.size()):
		var path := PackedVector2Array()
		for i in range(31):
			var turn := -PI + 0.11 + (PI - 0.24) * i / 30.0
			path.append(center + Vector2.from_angle(turn) * Vector2(115 - band * 4.3, (220 - band * 4.2) * rise))
		if rise > 0.003:
			canvas.draw_polyline(path, Color(PRISM[band], alpha * (0.67 if healed else 0.20)), 3.9, true)
	for i in range(6):
		var spot := Vector2(-112 + 45 * i, -10 + 3 * sin(i * 2.2))
		var wide := 1.0 + 0.16 * sin(sweep * TAU + 2.1 * i)
		Pigment.stamp(canvas, Pigment.Brush.DUST, center + spot, Vector2(53, 24) * wide,
			Color(PRISM[i], alpha * (0.67 if healed else 0.24)))


static func eclipse(canvas: Node2D, center: Vector2, opening: float, a: float, release := false) -> void:
	var size := lerpf(15.0, 24.0, opening) if not release else 11 + 39 * opening
	var arc := -1.95 + 2.20 * opening
	var hue := EMBER.lerp(PAPER, 0.68)
	Pigment.stamp(canvas, Pigment.Brush.HALO, center, Vector2.ONE * (size * 5.0),
		Color(EMBER, a * (0.78 if not release else 0.58)), arc)
	canvas.draw_circle(center, size * 0.88, Color("#221625", a * 0.93), true, -1.0, true)
	canvas.draw_arc(center, size, -PI, PI, 47, Color(EMBER, a * 0.66), 2.2, true)
	canvas.draw_arc(center, size - 1.2, arc, arc + 1.23, 22, Color(hue, a * 0.98), 3.4, true)
	var brink := center + Vector2.from_angle(arc + 0.14) * size
	if release:
		Pigment.tapered_line(canvas, brink, brink + Vector2(54, -13) * opening, 8.0, Color(hue, a))
		Pigment.tapered_line(canvas, brink, brink + Vector2(-16, 34) * opening, 4.4, Color(EMBER, a))


static func love_guard(canvas: Node2D, hand: Vector2, pressed: int, energy: float, a: float) -> void:
	var expansion := 1.0 - exp(-float(pressed) * 0.17)
	var ribs := 4
	var origin := hand + Vector2(21, 4)
	var lip := origin + Vector2(51 + 40 * expansion + 6 * energy, -6)
	var casing := PackedVector2Array([origin + Vector2(-4, -10), origin + Vector2(18, -18),
		lip + Vector2(-8, -39 - 7 * expansion), lip + Vector2(4, -34 - 6 * expansion),
		lip + Vector2(12, -5), lip + Vector2(7, 25 + 7 * expansion), lip + Vector2(-4, 28 + 7 * expansion),
		origin + Vector2(11, 14), origin + Vector2(-4, 10)])
	canvas.draw_colored_polygon(casing, Color("#822e28", a * 0.90))
	casing.append(casing[0])
	canvas.draw_polyline(casing, Color(EMBER.lerp(PAPER, energy), a * 0.89), 2.25, true)
	for i in range(ribs):
		var body := origin.lerp(lip, 0.27 + 0.19 * i)
		var height := 10.5 + i * (5.9 + 0.93 * expansion)
		var rib := PackedVector2Array([body + Vector2(-6, -height), body + Vector2(2, -height * 0.56),
			body + Vector2(4.7, -1), body + Vector2(4.2, height * 0.52), body + Vector2(-1.4, height * 0.83)])
		var fire := (1.0 if posmod(pressed, ribs) == i else 0.3) * energy
		canvas.draw_polyline(rib, Color(INK, a * 0.83), 7.3, true)
		canvas.draw_polyline(rib, Color(EMBER.lerp(PAPER, 0.35 + fire * 0.59), a * (0.50 + fire * 0.47)), 2.15, true)


static func daylight(canvas: Node2D, floor: Vector2, side: float, t: float, a: float) -> void:
	var cloud := floor + Vector2(66 * side, -145) + Vector2(side * 27, -14) * t
	var hue := SKY if side < 0 else PAPER
	var spread := smoothstep(0.0, 0.65, t)
	for i in range(3):
		var start := cloud + Vector2(side * (10 - i * 3.5), 28.0 * (i - 1))
		var bend := start + Vector2(side * (37 + spread * 37), -25 - 5 * i)
		var finish := start + Vector2(side * (67 + spread * (29 - 7 * i)), -13 - 10 * i)
		Pigment.trail(canvas, start, bend, finish, 1.0, 0.90, 12.0 - i * 2.1, Color(hue, a * (0.81 - i * 0.09)))
		Pigment.stamp(canvas, Pigment.Brush.DUST, bend + Vector2(0, 8), Vector2(128, 53),
			Color(hue, a * 0.47), -0.14 * side)


static func sunrise(canvas: Node2D, floor: Vector2, t: float, a: float) -> void:
	var glow := smoothstep(0.0, 0.53, t)
	var light := floor + Vector2(18, -8 - glow * 17)
	Pigment.stamp(canvas, Pigment.Brush.HALO, light, Vector2(251, 87) * (0.48 + 0.53 * glow),
		Color(EMBER, a * 0.82))
	for i in range(5):
		var x := light + Vector2(-54 + i * 28, -2)
		Pigment.tapered_line(canvas, x, x + Vector2((i - 2) * 6.0, -51.0 * glow), 3.1, Color(PAPER, a * 0.56))
