extends Node2D

const DURATION := 0.27
const ROSE := Color("#ff619f")
const BLUSH := Color("#ffbcda")
const LILAC := Color("#d9c9ff")
const GOLD := Color("#ffe3a2")
const LIGHT := Color("#fff9e8")
const SPARK_ANGLES := [-2.78, -1.74, -0.69, 0.19, 1.12, 2.33]
const SPARK_REACH := [63.0, 47.0, 72.0, 63.0, 47.0, 56.0]

var _age := 0.0

func _process(delta: float) -> void:
    _age += delta
    if _age >= DURATION:
        queue_free()
        return
    queue_redraw()

func _draw() -> void:
    var t := _age / DURATION
    var reach := ease(t, 0.42)
    var fade := (1.0 - smoothstep(0.14, 1.0, t))
    var flash := 1.0 - smoothstep(0.01, 0.106, _age)

    # The approach ring snaps toward the impact point over the first few frames.
    if _age < 0.092:
        var close := smoothstep(0.0, 0.077, _age)
        var ring := lerpf(72.0, 27.0, close)
        var alpha := (1.0 - smoothstep(0.045, 0.092, _age)) * 0.82
        draw_arc(Vector2.ZERO, ring, 0.0, TAU, 64, Color(ROSE, alpha * 0.28), 10.0, true)
        draw_arc(Vector2.ZERO, ring, 0.0, TAU, 64, Color(BLUSH, alpha), 3.6, true)

    # A pink pulse and two lilac arcs follow the initial white-gold flash.
    var radius := 14.0 + 43.0 * reach
    draw_arc(Vector2.ZERO, radius, 0.0, TAU, 56, Color(ROSE, fade * 0.21), 11.0, true)
    draw_arc(Vector2.ZERO, radius, 0.0, TAU, 56, Color(ROSE, fade * 0.86), 3.7, true)
    var outer := radius + 8.0
    for arc in [-0.87, 2.28]:
        var start: float = arc + t * 0.27
        draw_arc(Vector2.ZERO, outer, start, start + PI * 0.48, 22,
            Color(LILAC, fade * 0.73), 2.2, true)

    draw_circle(Vector2.ZERO, 14.0 + 6.0 * flash, Color(ROSE, flash * 0.24), true, -1.0, true)
    if flash > 0.0:
        _star(Vector2.ZERO, 22.0 + 15.0 * flash, 0.84, -0.24, Color(GOLD, flash))
        _star(Vector2.ZERO, 16.0 + 10.0 * flash, 0.79, -0.24, Color(LIGHT, flash))

    for i in range(SPARK_ANGLES.size()):
        var direction := Vector2.from_angle(SPARK_ANGLES[i])
        var at := direction * (16.0 + float(SPARK_REACH[i]) * reach)
        var size := (4.0 + float(i % 3)) * (1.0 - t * 0.65)
        var tint := GOLD if i % 3 == 0 else (BLUSH if i % 3 == 1 else LILAC)
        _star(at, size, 0.72, SPARK_ANGLES[i] + 0.3, Color(tint, fade))
        draw_line(at - direction * (size + 8.0), at - direction * (size + 3.0),
            Color(tint, fade * 0.45), 2.0, true)

func _star(center: Vector2, size: float, shape: float, rotation: float, tint: Color) -> void:
    var points := PackedVector2Array()
    for i in range(8):
        var tip := i % 2 == 0
        var ray := Vector2.from_angle(float(i) * PI / 4.0)
        var profile := Vector2(1.0, shape)
        points.append(center + (ray * profile).rotated(rotation) * size * (1.0 if tip else 0.25))
    draw_colored_polygon(points, tint)
