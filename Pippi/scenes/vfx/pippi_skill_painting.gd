extends RefCounted

const Pigment := preload("res://Pippi/scenes/vfx/pippi_pigment.gd")
const Poses := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const Brush := Pigment.Brush
const Style := Poses.Style
const Cue := Poses.Cue
const PAPER := Color("#fbe1b9")
const SILVER := Color("#add3e7")
const SAGE := Color("#b6d69e")
const GOLD := Color("#efba8b")


static func opening(canvas: Node2D, style: int, floor: Vector2, t: float, alpha: float) -> void:
	var unfurl := smoothstep(0.03, 0.74, t)
	var pass_light := alpha * sin(PI * unfurl)
	match style:
		Style.SALVAGE:
			var pull := 1.0 - unfurl
			_stamp(canvas, Brush.SPLINTERS, floor + Vector2(62, -55), Vector2(150, 126) * (0.50 + 0.69 * pull),
				SILVER, alpha * (0.40 + 0.59 * pull), 2.64 - t * 0.42)
		Style.AUTO:
			_stamp(canvas, Brush.DUST, floor + Vector2(162, 3), Vector2(221, 53) * (0.53 + 0.52 * unfurl),
				GOLD, pass_light * 0.91)
		Style.CINEMA:
			for s: float in [-1.0, 1.0]:
				_lamp(canvas, floor + Vector2(s * 109.0, -256), floor + Vector2(s * 36.0, -33),
					36.0, GOLD, alpha * unfurl * 0.86)


static func cue(canvas: Node2D, style: int, event: int, at: Vector2, floor: Vector2, t: float) -> void:
	var a := smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.29, 1.0, t))
	var arrive := ease(t, 0.61)
	match event:
		Cue.GUARD:
			match style:
				Style.DEFEND, Style.HAND_SPEED, Style.FLOW, Style.SPEED_CHANGE, Style.LOW_AR, Style.DOUBLETAP, Style.COLLECTION, Style.SAVE_ME, Style.MY_LOVE, Style.STACK, Style.PEN_DEFENSE, Style.SALVAGE, Style.HIT_300:
					return
				Style.CINEMA:
					_stamp(canvas, Brush.DUST, floor + Vector2(55, -6), Vector2(208, 49) * (0.63 + 0.49 * arrive),
						GOLD, a * 0.88)
				Style.BREAK_SECTION:
					pass
		Cue.HEAL:
			if style in [Style.DISCO, Style.HIT_300]:
				return
			_stamp(canvas, Brush.HALO, at + Vector2(0, 10 - 21.0 * arrive),
				Vector2(161, 103) * (0.64 + 0.38 * arrive), SAGE, a * 0.83, -0.34)
		Cue.PAY:
			if style in [Style.BONUS_PP, Style.CAMP_OVERTIME]:
				return
			_stamp(canvas, Brush.STREAK, at + Vector2(36, -28 - 30.0 * arrive),
				Vector2(107, 39), GOLD, a * 0.80, -0.20)
		Cue.RESCUE:
			_stamp(canvas, Brush.HALO, at + Vector2(55, -13), Vector2(173, 162) * (0.54 + 0.53 * arrive),
				GOLD, a * 0.93, 0.28 * arrive)


static func _lamp(canvas: Node2D, origin: Vector2, at: Vector2, width: float, hue: Color, alpha: float) -> void:
	if alpha <= 0.003:
		return
	var line := at - origin
	var edge := line.normalized().orthogonal() * width
	canvas.draw_colored_polygon(PackedVector2Array([origin - edge * 0.10, origin + edge * 0.10, at + edge, at - edge]),
		Color(hue, alpha * 0.095))
	Pigment.tapered_line(canvas, origin, at + edge * 0.55, 7.0, Color(hue, alpha * 0.57))


static func _stamp(canvas: Node2D, brush: int, p: Vector2, size: Vector2,
		hue: Color, a: float, angle: float = 0.0, flip: bool = false) -> void:
	Pigment.stamp(canvas, brush, p, size, Color(hue, a), angle, flip)
