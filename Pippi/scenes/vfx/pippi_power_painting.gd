extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const P := preload("res://Pippi/scenes/creature_visuals/pippi_power_poses.gd").Power
const Brush := Pigment.Brush
const IVORY := Color("#ffefd6")
const BLUE := Color("#9fd2f7")
const ROSE := Color("#ef9eaf")
const EMBER := Color("#f4ad76")
const GREEN := Color("#bce4a6")
const VIOLET := Color("#ceb5f2")

enum Beat { TRIGGER = 1, SPENT, DRAW, ENERGY, REWARD, RESCUE, SELECT, INPUT }

static func opening(canvas: Node2D, kind: int, p: Vector2, floor: Vector2, t: float, a: float, tint: Color) -> void:
	var tip := p + Vector2(21, 5)
	var rise := smoothstep(0.05, 0.67, t)
	var flash := a * sin(rise * PI)
	match kind:
		P.BURST:
			for i in range(4):
				var hit := smoothstep(0.06 + i * 0.105, 0.41 + i * 0.107, t)
				var at := tip + Vector2(3 + 35 * i, 27 - 12 * i - 12 * hit)
				_stamp(canvas, Brush.STREAK, at, Vector2(96, 53) * (0.72 + 0.32 * hit), ROSE,
					a * sin(PI * hit), -0.96)
		P.BP_FIFTY:
			_stamp(canvas, Brush.SPLINTERS, tip + Vector2(15, 11 - rise * 32), Vector2(136, 119),
				EMBER, flash * 0.85, -0.51)
		P.SLASH_ALT:
			for i in range(2):
				var hit := smoothstep(0.08 + i * 0.2, 0.45 + i * 0.22, t)
				_stamp(canvas, Brush.CRESCENT, tip + Vector2(-3 + 32 * i, 15 - i * 8),
					Vector2(107, 131), ROSE, a * sin(hit * PI) * 0.95, -0.71 + i * 1.44, i == 1)
		P.KEY_SEQUENCE:
			for i in range(3):
				var press := smoothstep(0.07 + i * 0.15, 0.39 + i * 0.17, t)
				_stamp(canvas, Brush.STREAK, tip + Vector2(-18 + i * 31, -19 - 25 * press),
					Vector2(103, 37), VIOLET.lerp(ROSE, i * 0.28), a * sin(PI * press), -1.24)
		P.BACKHAND_FLICK:
			Pigment.trail(canvas, tip + Vector2(121, -40), tip + Vector2(93, -104), tip + Vector2(-23, 14),
				rise, 0.66, 14.0, Color(BLUE, a))
		P.SUPPORTER:
			_stamp(canvas, Brush.HALO, tip + Vector2(22, -6), Vector2(171, 115),
				ROSE, a * 0.86, 0.14 + rise * 0.64)
		P.AI_NO_SUKIMA:
			_schedule(canvas, tip + Vector2(20, 0), rise, a, tint)
		P.AUTOPILOT:
			var target := tip + Vector2(-4 + 99 * rise, -12 * rise)
			Pigment.trail(canvas, tip + Vector2(-28, 10), tip + Vector2(23, -31), target,
				rise, 0.65, 9.0, Color(BLUE, a * 0.86))
			_stamp(canvas, Brush.HALO, target, Vector2(99, 84) * (1.18 - 0.39 * rise),
				BLUE, flash * 0.68, rise * 1.9)
		P.COMPOSURE:
			_stamp(canvas, Brush.DUST, floor + Vector2(69, -6), Vector2(198, 54) * (0.60 + 0.51 * rise),
				EMBER, a * 0.87, -0.05)
		P.EASY:
			for i in range(2):
				var offset := Vector2((i - 0.5) * (72 + rise * 20), 10.0 * i - 12.0)
				_stamp(canvas, Brush.MICA, tip + offset, Vector2(65, 103), GREEN, a * (0.89 - i * 0.19),
					-0.18 + i * 0.36)
		P.MOD_FORM:
			for i in range(3):
				var tab := smoothstep(0.11 + i * 0.07, 0.45 + 0.1 * i, t)
				_stamp(canvas, Brush.STREAK, tip + Vector2(-12 + 28 * i, -21 - 16 * tab),
					Vector2(88, 38), VIOLET, a * sin(tab * PI) * 0.91, -PI / 2.0)
		P.NUMBER_ONE:
			_stamp(canvas, Brush.RIBBON, tip + Vector2(33, -14), Vector2(105, 176),
				ROSE, a * 0.85, 1.04 + 0.25 * sin(t * 7.0))
		P.PERFECT:
			_stamp(canvas, Brush.IMPACT, tip + Vector2(25, 13), Vector2(109, 112),
				IVORY, flash * 0.96, 0.72)
		P.PP_REWORK:
			_stamp(canvas, Brush.CRESCENT, tip + Vector2(7, 6), Vector2(125, 109), VIOLET,
				a * 0.90, -1.77 + t * 5.5)
		P.SEE_YOU_NEXT_TIME:
			_stamp(canvas, Brush.HALO, tip + Vector2(0, -9 - 14 * rise), Vector2(135, 146) * (1.1 - 0.37 * rise),
				ROSE, a * 0.87, 0.52 - 1.42 * rise)
		P.FREEDOM_DIVE:
			var fall := smoothstep(0.07, 0.51, t)
			var from := tip + Vector2(-47, -94)
			var to := tip + Vector2(42, 30)
			Pigment.trail(canvas, from, from.lerp(to, 0.46) + Vector2(26, 0), to,
				fall, 0.72, 21.0, Color(BLUE, a))
			_stamp(canvas, Brush.IMPACT, to + Vector2(1, 11), Vector2(127, 104),
				BLUE, a * rise * (1.0 - smoothstep(0.52, 0.83, t)), 0.24)
		P.BLUE_ZENITH:
			_stamp(canvas, Brush.CRESCENT, tip + Vector2(16, -3), Vector2(147, 158),
				BLUE, a * 0.88, -0.55 + t * 1.12)
		P.GALAXY_COLLAPSE:
			_stamp(canvas, Brush.INK, tip + Vector2(21, -12), Vector2(214, 138) * (0.62 + 0.45 * rise),
				VIOLET, a * 0.84, 0.63 - t * 1.27)
			_stamp(canvas, Brush.HALO, tip + Vector2(17, 4), Vector2(175, 106),
				BLUE, a * 0.68, -0.34 + t * 0.48)
		P.HARUMACHI:
			_stamp(canvas, Brush.CRESCENT, tip + Vector2(6, 18 - 34 * rise), Vector2(116, 138),
				GREEN, a * 0.86, -1.19 + rise * 1.05)
		P.VIBRO:
			for i in range(4):
				var u := fposmod(t * 3.5 - i * 0.22, 1.0)
				_stamp(canvas, Brush.STREAK, tip + Vector2(-21 + 112 * u, 19 - i * 13 - 21 * u),
					Vector2(101, 30), ROSE, a * sin(PI * u) * 0.93, -0.23)


static func pulse(canvas: Node2D, kind: int, beat: int, p: Vector2, floor: Vector2,
		t: float, tint: Color, size: float, target_hit: bool) -> void:
	var a := smoothstep(0, 0.11, t) * (1.0 - smoothstep(0.28, 1.0, t))
	var motion := ease(t, 0.63)
	if beat == Beat.REWARD:
		_stamp(canvas, Brush.SPLINTERS, p + Vector2(0, -7), Vector2(118, 76) * size * (0.57 + motion),
			EMBER, a * 0.86, -0.27)
		return
	if beat == Beat.DRAW or beat == Beat.ENERGY:
		var dim := Vector2(89, 57) if beat == Beat.DRAW else Vector2(75, 79)
		_stamp(canvas, Brush.CRESCENT, p + Vector2(0, -18 - 22 * motion), dim * (0.64 + 0.48 * motion),
			BLUE if beat == Beat.DRAW else EMBER, a * 0.87, -0.33)
		return
	match kind:
		P.BURST:
			_stamp(canvas, Brush.STREAK, p + Vector2(12, -6 - 23 * motion), Vector2(122, 59), ROSE,
				a * 0.94, -0.72)
		P.SLASH_ALT, P.FREEDOM_DIVE:
			_stamp(canvas, Brush.CRESCENT, p + Vector2(7, -9), Vector2(104, 83) * (0.65 + motion * 0.53),
				BLUE if kind == P.FREEDOM_DIVE else ROSE, a * 0.85, t * 1.18)
		P.BACKHAND_FLICK:
			_stamp(canvas, Brush.RIBBON, p + Vector2(-23, -6 - 34 * motion), Vector2(66, 131),
				BLUE, a * 0.81, -0.97)
		P.AI_NO_SUKIMA:
			_schedule(canvas, p, motion, a * 0.85, tint)
		P.EASY:
			_stamp(canvas, Brush.HALO, floor + Vector2(0, -133), Vector2(176, 177) * (0.57 + 0.60 * motion),
				GREEN, a * 0.92)
		P.NIGHTCORE:
			if target_hit:
				_stamp(canvas, Brush.IMPACT, p, Vector2(158, 139) * (0.62 + 0.52 * motion),
					VIOLET, a * 0.96, 0.31)
		P.PP_REWORK:
			_stamp(canvas, Brush.CRESCENT, p, Vector2(103, 88) * size,
				VIOLET, a * 0.89, -1.01 + 3.45 * motion)
		P.SEE_YOU_NEXT_TIME:
			_stamp(canvas, Brush.HALO, floor + Vector2(-1, -33 - 29 * motion), Vector2(142, 106),
				GREEN, a * 0.90, -0.28)
static func _schedule(canvas: Node2D, at: Vector2, time: float, a: float, tint: Color) -> void:
	var from := at + Vector2(-59, 31)
	var to := at + Vector2(55, -36)
	Pigment.trail(canvas, from, at + Vector2(6, 23), to, time, 0.69, 11.0, Color(tint.lightened(0.22), a))
	for i in range(3):
		var seat := from.lerp(to, (i + 1.0) * 0.25)
		var mark := smoothstep(i * 0.21, 0.48 + i * 0.21, time)
		Pigment.tapered_line(canvas, seat + Vector2(-9, 11), seat + Vector2(14, -15 - 9 * mark),
			4.7, Color(IVORY.lerp(tint, 1.0 - mark), a * (0.39 + 0.61 * mark)))


static func _stamp(canvas: Node2D, brush: int, p: Vector2, dims: Vector2,
		tint: Color, a: float, angle: float = 0.0, flip: bool = false) -> void:
	Pigment.stamp(canvas, brush, p, dims, Color(tint, a), angle, flip)
