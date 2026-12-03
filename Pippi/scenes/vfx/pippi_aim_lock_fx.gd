extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const EDGE := Color("#7aa8f5")
const LOCKED := Color("#b7e9fc")
const AMBER := Color("#ffcb82")
const WHITE := Color("#fff6df")
const INK := Color("#252440")


static func acquire(canvas: Node2D, nib: Vector2, target: Vector2, age: float) -> void:
	var distance := nib.distance_to(target)
	if distance < 1.0:
		return
	var forward := (target - nib) / distance
	var cross := forward.orthogonal()
	var sweep := smoothstep(0.015, 0.28, age)
	var settle := smoothstep(0.17, 0.295, age)
	var strength := smoothstep(0.0, 0.065, age) * (1.0 - smoothstep(0.73, 0.97, age))
	var search := target - forward * (84.0 * (1.0 - sweep))
	search += cross * ((sin(sweep * PI * 1.3) * 88.0 - 46.0) * (1.0 - settle))
	var guide := nib.lerp(search, 0.50) - cross * minf(118.0, distance * 0.27)
	var cursor := Pigment.curve_point(nib, guide, search, sweep)
	Pigment.trail(canvas, nib, guide, search, sweep, lerpf(0.27, 0.46, sweep),
		lerpf(8.1, 5.5, settle), Color(EDGE.lerp(LOCKED, settle), strength * 0.91))
	# A second thin trace follows the pen stroke and disappears when the sight settles.
	Pigment.trail(canvas, nib, guide - cross * 21.0, search, maxf(0.0, sweep - 0.06),
		0.23, 2.0, Color(LOCKED, (1.0 - settle) * strength * 0.69))
	var radius := lerpf(65.0, 33.0, settle) + (1.0 - smoothstep(0.28, 0.47, age)) * 4.0 * sin(age * 63.0)
	var angle := lerpf(-0.78, -0.11, settle) + forward.angle() * 0.45
	_sight(canvas, cursor, radius, angle, strength, EDGE.lerp(AMBER, settle * 0.88))

	var light := (1.0 - smoothstep(0.029, 0.109, absf(age - 0.294))) * strength
	if light > 0.01:
		for sign: float in [-1.0, 1.0]:
			var tip := cursor + forward * sign * 11.0 + cross * sign * 1.5
			canvas.draw_line(tip, tip + forward * sign * (5.0 + 13.0 * light), Color(WHITE, light), 2.5, true)


static func impact(canvas: Node2D, nib: Vector2, at: Vector2, age: float) -> void:
	if age < 0.0 or age >= 0.46:
		return
	var aim := nib.direction_to(at)
	if aim.is_zero_approx():
		aim = Vector2.RIGHT
	var across := aim.orthogonal()
	var snap := 1.0 - smoothstep(0.026, 0.17, age)
	var fade := 1.0 - smoothstep(0.10, 0.46, age)
	var recoil := 1.0 - exp(-8.4 * age)
	var length := minf(nib.distance_to(at) * 0.79, 415.0)
	var inlet := at - aim * lerpf(length, 17.0, recoil)
	var exit := at + aim * lerpf(21.0, 72.0, recoil)
	Pigment.tapered_line(canvas, inlet, exit, 11.0 * snap, Color(INK, snap * 0.68))
	Pigment.tapered_line(canvas, inlet, exit, 6.4 * snap, Color(LOCKED, snap * 0.85))
	canvas.draw_line(inlet.lerp(at, 0.38), exit, Color(WHITE, snap), 2.3, true)

	for i in range(4):
		var heading := aim.angle() + 0.55 + float(i) * PI * 0.5
		var axis := Vector2.from_angle(heading + recoil * (0.45 if i % 2 == 0 else -0.36))
		var drift := axis * (22.0 + (55.0 + i * 6.0) * recoil)
		var landing := at + drift + Vector2(0, age * age * 89.0)
		_jaw(canvas, landing, axis, 17.0 * (1.0 - recoil * 0.51), AMBER.lerp(LOCKED, float(i % 2) * 0.55), fade)

	for sign: float in [-1.0, 1.0]:
		var from := at + aim * (12.0 + 72.0 * recoil) + across * (sign * (5.0 + 30.0 * recoil))
		var end := from + aim * ((32.0 + 20.0 * sign) * fade) + across * sign * 11.0
		Pigment.tapered_line(canvas, from, end, 2.4, Color(AMBER, 0.84 * fade))


static func _sight(canvas: Node2D, at: Vector2, radius: float, angle: float, alpha: float, hue: Color) -> void:
	for i in range(4):
		var turn := angle + PI * 0.5 * i + PI * 0.25
		var axis := Vector2.from_angle(turn)
		var outer := at + axis * radius
		_jaw(canvas, outer, axis, maxf(9.0, radius * 0.30), hue, alpha)
	if alpha > 0.03:
		canvas.draw_arc(at, radius * 0.78, angle - 1.19, angle + 0.46, 21, Color(hue, alpha * 0.57), 1.65, true)
		canvas.draw_arc(at, radius * 0.78, angle + 1.95, angle + 3.57, 21, Color(hue, alpha * 0.57), 1.65, true)


static func _jaw(canvas: Node2D, at: Vector2, radial: Vector2, size: float, hue: Color, alpha: float) -> void:
	var tangent := radial.orthogonal()
	var frame := PackedVector2Array([
		at + tangent * size - radial * size * 0.42,
		at + tangent * size * 0.77,
		at - tangent * size * 0.65,
		at - tangent * size - radial * size * 0.45,
	])
	canvas.draw_polyline(frame, Color(INK, alpha * 0.82), 6.1, true)
	canvas.draw_polyline(frame, Color(hue, alpha * 0.94), 2.8, true)
